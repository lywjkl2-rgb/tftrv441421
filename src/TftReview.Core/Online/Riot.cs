using System.Net;
using System.Text.Json;

namespace TftReview.Core.Online;

/// <summary>Reads finished games only. The key stays on this computer.</summary>
public sealed class Riot(HttpClient http, string key)
{
    const string Host = "https://asia.api.riotgames.com";

    async Task<JsonDocument> Get(string path, CancellationToken stop)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Host + path);
        request.Headers.Add("X-Riot-Token", key.Trim());
        using var r = await http.SendAsync(request, stop);
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException(r.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "API 키가 만료되었거나 올바르지 않습니다. 개발용 키는 24시간마다 다시 발급받아야 합니다.",
                HttpStatusCode.NotFound => "Riot ID 또는 경기를 찾지 못했습니다.",
                HttpStatusCode.TooManyRequests => "요청이 너무 많습니다. 2분 뒤에 다시 시도하세요.",
                _ => $"Riot 서버 오류 ({(int)r.StatusCode})",
            });
        return JsonDocument.Parse(await r.Content.ReadAsStringAsync(stop));
    }

    /// <summary>Finds the game whose play time covers the given moment.</summary>
    public async Task<RiotResult?> Find(string riotId, DateTime played, CancellationToken stop)
    {
        var parts = riotId.Split('#', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || parts[0] == "" || parts[1] == "") throw new InvalidOperationException("Riot ID는 이름#태그 형식으로 입력하세요.");
        using var account = await Get($"/riot/account/v1/accounts/by-riot-id/{Uri.EscapeDataString(parts[0])}/{Uri.EscapeDataString(parts[1])}", stop);
        var puuid = account.RootElement.GetProperty("puuid").GetString()!;
        using var ids = await Get($"/tft/match/v1/matches/by-puuid/{puuid}/ids?count=20", stop);
        foreach (var id in ids.RootElement.EnumerateArray().Select(e => e.GetString()!))
        {
            using var match = await Get($"/tft/match/v1/matches/{id}", stop);
            var info = match.RootElement.GetProperty("info");
            // game_datetime marks the end of the game in some versions and the start in others, so allow a full game either way.
            var time = DateTimeOffset.FromUnixTimeMilliseconds(info.GetProperty("game_datetime").GetInt64()).LocalDateTime;
            var length = TimeSpan.FromSeconds(info.GetProperty("game_length").GetDouble());
            if (played >= time - length - TimeSpan.FromMinutes(8) && played <= time + TimeSpan.FromMinutes(8)) return Read(id, info, puuid);
            if (time < played - TimeSpan.FromHours(3)) break;
        }
        return null;
    }

    public static RiotResult Read(string id, JsonElement info, string puuid)
    {
        var me = info.GetProperty("participants").EnumerateArray().First(p => p.GetProperty("puuid").GetString() == puuid);
        static string Name(string? raw) => (raw ?? "").Split('_')[^1];
        static int Int(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.TryGetInt32(out int i) ? i : 0;
        var version = info.TryGetProperty("game_version", out var g) ? g.GetString() ?? "" : "";
        var patch = System.Text.RegularExpressions.Regex.Match(version, @"\d+\.\d+");
        return new RiotResult
        {
            MatchId = id, Placement = Int(me, "placement"), Level = Int(me, "level"), GoldLeft = Int(me, "gold_left"),
            Patch = patch.Value, Set = Int(info, "tft_set_number"),
            Units = me.GetProperty("units").EnumerateArray().Select(u =>
            {
                var items = u.TryGetProperty("itemNames", out var n) ? n.EnumerateArray().Select(i => Name(i.GetString())).ToList() : [];
                return $"{Name(u.GetProperty("character_id").GetString())} {Int(u, "tier")}성" + (items.Count > 0 ? $" ({string.Join(", ", items)})" : "");
            }).ToList(),
            Traits = me.GetProperty("traits").EnumerateArray().Where(t => Int(t, "tier_current") > 0).OrderByDescending(t => Int(t, "tier_current")).Select(t => $"{Name(t.GetProperty("name").GetString())} {Int(t, "num_units")}").ToList(),
        };
    }
}

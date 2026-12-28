using System.Text;
using System.Text.Json;

namespace TftReview.Core;

/// <summary>The files handed to the chat, and the answer that comes back.</summary>
public static class AiExchange
{
    public const string Request = """
        # 롤토체스 경기 복기 요청

        이 ZIP은 끝난 경기의 자료입니다. 아래 순서를 지켜 주세요.

        1. 먼저 `결과.txt`를 열지 말고 화면, `rounds.csv`, `기록.txt`만 보세요. 각 장면을 그 시점에 알 수 있던 정보로만 평가하세요.
        2. 이긴 판단도 나쁠 수 있고 진 판단도 좋을 수 있습니다. 전투 결과를 판단의 근거로 쓰지 마세요.
        3. 그다음 `결과.txt`를 열어 평가와 결과가 어긋난 지점을 따로 적으세요.
        4. 화면으로 확인할 수 없으면 추측하지 말고 "확인 불가"라고 쓰세요. rounds.csv는 자동 인식 값이므로 의심스러우면 화면과 대조하세요.
        5. 다음 경기 과제는 한 가지만 고르세요.

        답변 맨 끝에 아래 형식의 JSON 블록을 하나 넣어 주세요. 앱이 그대로 읽어 들입니다.
        `mistake`는 다음 중 하나이고, 잘한 판단이면 빈 문자열입니다: %MISTAKES%

        ```json
        {
          "tft_review": 1,
          "goal": "다음 경기 과제 한 가지",
          "scenes": [
            {"stage": "3-2", "time": "11:00", "state": "당시 상황", "choice": "실제 선택과 추정 이유", "alternative": "대안과 근거", "mistake": "레벨업"}
          ]
        }
        ```
        """;

    public static string RequestText => Request.Replace("%MISTAKES%", string.Join(", ", Mistakes.All));

    /// <summary>The player's own notes, without anything that gives away how the match ended.</summary>
    public static string NotesText(Match m)
    {
        var b = new StringBuilder();
        b.AppendLine($"덱: {m.Deck}").AppendLine($"운영: {m.Style}").AppendLine($"날짜: {m.Played:yyyy-MM-dd}").AppendLine();
        b.AppendLine("장면 (단계 | 시간 | 당시 상황 | 선택과 이유 | 대안 | 실수 유형)");
        foreach (var s in m.Scenes.Where(s => !s.IsBlank && !s.FromAi)) b.AppendLine($"{s.Stage} | {s.Time} | {s.State} | {s.Choice} | {s.Alternative} | {s.Mistake}");
        return b.ToString();
    }

    public static string ResultText(Match m)
    {
        var b = new StringBuilder().AppendLine($"최종 등수: {(m.Rank is { } r ? r + "위" : "미입력")}");
        if (m.Riot is { } x)
        {
            b.AppendLine($"최종 레벨: {x.Level}, 남은 골드: {x.GoldLeft}, 패치: {x.Patch}");
            b.AppendLine("최종 기물: " + string.Join(", ", x.Units)).AppendLine("시너지: " + string.Join(", ", x.Traits));
        }
        if (m.Notes.Trim() != "") b.AppendLine().AppendLine("경기 후 노트").AppendLine(m.Notes);
        return b.ToString();
    }

    public static string RoundsCsv(IEnumerable<Round> rounds)
    {
        var b = new StringBuilder("round,start,end,level,level_end,gold,gold_end,gold_spent,xp_percent_end,health,health_end,won\r\n");
        foreach (var r in rounds)
            b.Append($"{r.Stage},{Timeline.Clock(r.Start)},{Timeline.Clock(r.End)},{r.Level},{r.LevelEnd},{r.Gold},{r.GoldEnd},{r.Spent},{r.XpEnd},{r.Health},{r.HealthEnd},{(r.Won is { } w ? w ? "win" : "loss" : "")}\r\n");
        return b.ToString();
    }

    public sealed record Answer(string Text, string Goal, List<Scene> Scenes);

    /// <summary>Accepts any answer. Scenes are filled in only when a valid JSON block is present.</summary>
    public static Answer Read(string text)
    {
        var scenes = new List<Scene>();
        string goal = "", body = text.Trim();
        for (int end = text.LastIndexOf('}'), at = text.LastIndexOf("\"tft_review\"", StringComparison.Ordinal); at >= 0 && end > at;)
        {
            int start = text.LastIndexOf('{', at);
            if (start < 0) break;
            try
            {
                using var doc = JsonDocument.Parse(text[start..(end + 1)]);
                var root = doc.RootElement;
                string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) ? v.ValueKind == JsonValueKind.String ? v.GetString()!.Trim() : v.ValueKind == JsonValueKind.Null ? "" : v.ToString() : "";
                goal = S(root, "goal");
                if (root.TryGetProperty("scenes", out var list) && list.ValueKind == JsonValueKind.Array)
                    foreach (var s in list.EnumerateArray().Where(s => s.ValueKind == JsonValueKind.Object))
                        scenes.Add(new Scene { Stage = S(s, "stage"), Time = S(s, "time"), State = S(s, "state"), Choice = S(s, "choice"), Alternative = S(s, "alternative"), Mistake = Mistakes.Normalize(S(s, "mistake")), FromAi = true });
                scenes.RemoveAll(s => s.IsBlank);
                var before = text[..start].TrimEnd();
                foreach (var fence in new[] { "```json", "```" }) if (before.EndsWith(fence)) before = before[..^fence.Length].TrimEnd();
                if (before != "") body = before;
            }
            catch (JsonException) { }
            break;
        }
        return new Answer(body, goal, scenes);
    }

    public static void Apply(Match m, Answer a)
    {
        m.Reviews.Insert(0, new AiReview { Text = a.Text });
        if (a.Scenes.Count > 0)
        {
            m.Scenes.RemoveAll(s => s.FromAi);
            m.Scenes.AddRange(a.Scenes);
            m.Scenes = m.Scenes.OrderBy(s => Timeline.Order(s.Stage)).ToList();
        }
        if (a.Goal != "") m.Goal = a.Goal;
    }
}

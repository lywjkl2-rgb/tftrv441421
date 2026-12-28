using Avalonia.Data.Converters;
using Avalonia.Media;

namespace TftReview.App.Views;

public static class Text
{
    static readonly IBrush Good = new SolidColorBrush(Color.Parse("#C9B8FF")), Plain = new SolidColorBrush(Color.Parse("#A3A0B5"));
    public static readonly FuncValueConverter<bool, string> RecordButton = new(on => on ? "녹화 중 · 보기" : "경기 녹화");
    public static readonly FuncValueConverter<bool, IBrush> RankColor = new(top => top ? Good : Plain);
}

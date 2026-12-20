using System;
using System.Globalization;

namespace WritingTools.Models;

public class HistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public AppMode Mode { get; set; }
    public TonePreset? Tone { get; set; }
    public string OriginalText { get; set; } = string.Empty;
    public string? ContextText { get; set; }
    public string ResultText { get; set; } = string.Empty;
    public string StatsText { get; set; } = string.Empty;
    public string ModelId { get; set; } = string.Empty;

    public string PreviewOriginal => Truncate(OriginalText, 55);
    public string PreviewResult => Truncate(ResultText, 55);

    public string FormattedTime
    {
        get
        {
            var today = DateTime.Today;
            if (Timestamp.Date == today)
                return $"Today {Timestamp:HH:mm}";
            if (Timestamp.Date == today.AddDays(-1))
                return $"Yesterday {Timestamp:HH:mm}";
            return Timestamp.ToString("MMM dd, HH:mm", CultureInfo.InvariantCulture);
        }
    }

    public bool MatchesSearch(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var q = query.Trim();
        return (OriginalText?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
               (ResultText?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
               (ContextText?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
               (ModelId?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
               Mode.ToString().Contains(q, StringComparison.OrdinalIgnoreCase) ||
               (Tone?.ToString().Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private static string Truncate(string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var clean = text.Replace("\r", " ").Replace("\n", " ").Trim();
        return clean.Length <= max ? clean : clean.Substring(0, max) + "...";
    }
}

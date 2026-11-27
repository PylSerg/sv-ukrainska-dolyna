using System;
using System.Collections.Generic;
using System.Text;
namespace UkrainianValley.Hyphenation;

// Only reports observed in the same completed frame may be selected.
public sealed class InspectionFrame
{
    public string? Letter, Dialogue, Ui;
    public object? Menu;
    public string Report(object? activeMenu, string menuName)
    {
        if (!ReferenceEquals(Menu, activeMenu)) return "Active context=" + menuName + "; menu changed since last completed frame; no current measurement.";
        if (Letter is not null) return "Active context=LetterViewerMenu\n" + Letter;
        if (Dialogue is not null) return "Active context=DialogueBox\n" + Dialogue;
        if (Ui is not null) return "Active context=" + menuName + "; last eligible UI measurement in this frame (not necessarily hovered item).\n" + Ui;
        return "Active context=" + menuName + "; no eligible text measured in this frame.";
    }
}
public static class PageInspection
{
    // Greedy whole-word reconstruction, not an assertion about native draw coordinates.
    public static string Lines(string text, float width, Func<string,float> measure)
    {
        var lines = new List<string>();
        foreach (string p in text.Split('^'))
        {
            string line = "";
            bool first = true;
            foreach (string word in p.Split(' '))
            {
                string next = first ? word : line + " " + word;
                if (!first && line.Length > 0 && measure(next) > width) { lines.Add(line); line = word; }
                else line = next;
                first = false;
            }
            lines.Add(line);
        }
        return string.Join("\n", lines.ConvertAll(l => $"[{measure(l):0.##}/{width:0.##} px] {l}"));
    }
    public static string Describe(string text, string? candidate, float nativeWidth, float usable, Func<string,float> measure, bool bind, int fragment, bool consecutive)
    {
        if (text.Length > 2048) return "Detailed page diagnostics skipped: length exceeds 2048.";
        var result = new StringBuilder();
        if (!SpriteSpacing.SafePage(text)) result.AppendLine("Page filter: unsupported character or game marker; whole page may be rejected.");
        result.AppendLine("Original page (^ = authored break): " + text);
        result.AppendLine("Whole-word baseline (reconstructed with font metrics, not actual rendered coordinates):");
        result.AppendLine(Lines(text, nativeWidth, measure));
        result.AppendLine("Candidate (reconstructed with font metrics):");
        result.AppendLine(candidate is null ? "none" : Lines(candidate, nativeWidth, measure));
        int i = 0;
        foreach (string p in text.Split('^'))
        {
            i++;
            if (p.Length == 0) { result.AppendLine($"Paragraph {i}: empty."); continue; }
            string? reason = Hyphenator.IneligibleReason(p);
            if (reason is not null) { result.AppendLine($"Paragraph {i}: {reason}. Text: {p}"); continue; }
            string? wrapped = Hyphenator.TryWrap(p, usable, measure, bind, fragment, consecutive);
            result.AppendLine($"Paragraph {i}: {(wrapped is null ? "no improving eligible wrap" : "candidate exists")}. Text: {p}");
            result.AppendLine("Local overflow points: " + Hyphenator.DescribeOverflow(p, usable, measure, fragment));
        }
        return result.ToString().TrimEnd();
    }
}

// Bounded, distinct historical diagnostics, independent of ephemeral frame state.
public sealed class RecentInspection
{
    private readonly int capacity;
    private readonly List<(string Message, DateTime Time)> records = new();
    public RecentInspection(int capacity) => this.capacity = Math.Max(1, capacity);
    public void Add(string message)
    {
        if (message.Length > 4096) message = message[..4096];
        lock (records)
        {
            records.RemoveAll(r => r.Message == message);
            records.Add((message, DateTime.UtcNow));
            if (records.Count > capacity) records.RemoveAt(0);
        }
    }
    public void Clear() { lock (records) records.Clear(); }
    public string Report()
    {
        lock (records) return records.Count == 0 ? "No catalogue calls recorded yet." : string.Join("\n", records.ConvertAll(r => $"[{r.Time:HH:mm:ss} UTC] {r.Message}"));
    }
}

// Bounded per-session logging; retain keys after returning to title.
public sealed class DiagnosticDedup
{
    private readonly int limit;
    private readonly HashSet<string> seen = new(StringComparer.Ordinal);
    public DiagnosticDedup(int limit) => this.limit = Math.Max(1, limit);
    public bool TryAdd(string message)
    {
        lock (seen) return seen.Count < limit && seen.Add(message);
    }
}

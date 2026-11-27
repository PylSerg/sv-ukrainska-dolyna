using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace UkrainianValley.Hyphenation;

// Original, deliberately conservative discretionary line breaking. Unknown words are never split.
public static class Hyphenator
{
    private static readonly Dictionary<string, int[]> Breaks = CreateBreaks();
    public static int DictionarySize => Breaks.Count;
    private static readonly Regex Plain = new(@"\A[А-Яа-яҐґЄєІіЇїA-Za-z0-9 .,!?;:()«»'’\-–—…]+\z", RegexOptions.CultureInvariant);
    private static readonly Regex Word = new(@"\A(?<lead>[«(]*)(?<word>[А-Яа-яҐґЄєІіЇї]+)(?<tail>[.,!?;:»)…]*)\z", RegexOptions.CultureInvariant);

    private static Dictionary<string, int[]> CreateBreaks()
    {
        var result = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(Hyphenator).Assembly.GetManifestResourceStream("UkrainianValley.Dictionary.tsv")
            ?? throw new InvalidOperationException("Dictionary resource missing.");
        using var reader = new System.IO.StreamReader(stream, System.Text.Encoding.UTF8);
        string? row;
        while ((row = reader.ReadLine()) is not null)
        {
            string[] fields = row.Split('\t');
            if (fields.Length != 2) continue;
            int[] offsets = Array.ConvertAll(fields[1].Split(','), int.Parse);
            result.Add(fields[0], offsets);
        }
        return result;
    }

    // Only standalone, paired, single-word Ukrainian stage directions are allowed.
    // The original token is preserved; Word does not match it, so it stays atomic.
    private static readonly Regex Remark = new(@"(?<!\S)\*[А-Яа-яҐґЄєІіЇї]+\*(?!\S)", RegexOptions.CultureInvariant);
    public static string? IneligibleReason(string? text)
    {
        if (text is null || text.Length < 12 || text.Length > 2048) return "text length outside 12..2048";
        if (string.IsNullOrWhiteSpace(text)) return "whitespace-only text";
        if (Plain.IsMatch(text)) return null;
        if (text.Contains('*') && Plain.IsMatch(Remark.Replace(text, "x"))) return null;
        return "unsupported character or game marker (including unmatched or non-standalone asterisks)";
    }
    public static bool Eligible(string? text) => IneligibleReason(text) is null;

    // Keep short prepositions with the following word. Never insert an NBSP glyph.
    private static readonly HashSet<string> Bound = new(StringComparer.OrdinalIgnoreCase)
        { "у", "в", "з", "із", "зі", "зо", "до", "на", "за", "по", "від", "під", "над", "при", "про", "без", "для", "між" };
    private static bool IsBound(string token) => Bound.Contains(token.TrimStart('«', '('));
    // Prefer fewer lines, then the fullest earliest non-final line. No final-line penalty.
    private sealed record Choice(string Line, float Width, Choice? Next, int Count, bool Hyphen, bool Inserted);
    private static bool Better(Choice a, Choice b)
    {
        if (a.Count != b.Count) return a.Count < b.Count;
        Choice? x = a, y = b;
        while (x is not null && y is not null && x.Next is not null)
        {
            if (Math.Abs(x.Width - y.Width) > .01f) return x.Width > y.Width;
            if (x.Hyphen != y.Hyphen) return !x.Hyphen;
            x = x.Next; y = y.Next;
        }
        return false;
    }
    public static string? TryWrap(string text, float width, Func<string, float> measure, bool keepPrepositionsTogether = false, int minimumFragmentLength = 2, bool allowConsecutiveHyphens = true)
    {
        if (!Eligible(text) || !float.IsFinite(width) || width <= 0) return null;
        minimumFragmentLength = Math.Clamp(minimumFragmentLength, 2, 3);
        var matches = Regex.Matches(text, @"[^ ]+");
        if (matches.Count == 0 || matches.Count > 256) return null;
        var tokens = new string[matches.Count];
        var gaps = new string[matches.Count];
        int end = 0;
        for (int i=0; i<matches.Count; i++)
        {
            var m = matches[i];
            gaps[i] = text.Substring(end, m.Index-end);
            tokens[i] = m.Value;
            end = m.Index + m.Length;
        }
        string trailing = text[end..];
        string Prefix(int i, int start, int offset) => i != start ? gaps[i] : offset != 0 ? "" : i == 0 ? gaps[i] : gaps[i][1..];
        var memo = new Dictionary<(int, int, bool), Choice?>();
        var widths = new Dictionary<string, float>(StringComparer.Ordinal);
        bool budgetExceeded = false;
        float Measure(string s)
        {
            if (!widths.TryGetValue(s, out float v))
            {
                if (widths.Count >= 4096) { budgetExceeded = true; return float.PositiveInfinity; }
                widths[s] = v = measure(s);
            }
            return float.IsFinite(v) && v >= 0 ? v : float.PositiveInfinity;
        }
        if (Measure(text) <= width) return null;
        Choice? Solve(int start, int offset, bool previousHyphen)
        {
            if (budgetExceeded) return null;
            var key = (start, offset, !allowConsecutiveHyphens && previousHyphen);
            if (memo.TryGetValue(key, out var cached)) return cached;
            Choice? best = null;
            void Consider(string line, int next, int nextOffset, bool hyphen)
            {
                float w = Measure(line);
                if (w > width) return;
                bool last = next == tokens.Length;
                Choice? rest = last ? null : Solve(next, nextOffset, hyphen);
                if (!last && rest is null) return;
                var c = new Choice(line, w, rest, 1 + (rest?.Count ?? 0), hyphen, hyphen || (rest?.Inserted ?? false));
                if (best is null || Better(c, best)) best = c;
            }
            string line = "";
            for (int i = start; i < tokens.Length; i++)
            {
                string token = i == start ? tokens[i][offset..] : tokens[i];
                string prefix = Prefix(i, start, offset);
                string full = line + prefix + token + (i == tokens.Length - 1 ? trailing : "");
                if (Measure(full) <= width)
                {
                    line = full;
                    // A suffix of a split word is not a standalone preposition.
                    if (i == tokens.Length - 1 || (i == start && offset != 0) || !keepPrepositionsTogether || !IsBound(token))
                        Consider(line, i + 1, 0, false);
                    continue;
                }
                if ((allowConsecutiveHyphens || !previousHyphen) && !(i == start && offset != 0))
                {
                    Match match = Word.Match(token);
                    if (match.Success && match.Groups["word"].Length >= 2 * minimumFragmentLength && Breaks.TryGetValue(match.Groups["word"].Value, out int[]? offsets))
                    {
                        string word = match.Groups["word"].Value;
                        string lead = match.Groups["lead"].Value;
                        string tail = match.Groups["tail"].Value;
                        foreach (int p in offsets)
                        {
                            if (p < minimumFragmentLength || word.Length - p < minimumFragmentLength) continue;
                            string after = word[p..] + tail;
                            if (Measure(after + (i == tokens.Length - 1 ? trailing : "")) > width) continue;
                            Consider(line + prefix + lead + word[..p] + "-", i, lead.Length + p, true);
                        }
                    }
                }
                break;
            }
            memo[key] = best;
            return best;
        }
        // Without a hyphen, only replace native wrapping when a short preposition
        // would otherwise be stranded. A native height guard still applies.
        bool stranded = false;
        string baseline = "";
        for (int i=0; i<tokens.Length; i++)
        {
            string t = tokens[i];
            string next = baseline + gaps[i] + t + (i == tokens.Length-1 ? trailing : "");
            if (Measure(next) <= width) baseline = next;
            else
            {
                if (keepPrepositionsTogether && i > 0 && IsBound(tokens[i-1])) stranded = true;
                baseline = (i == 0 ? gaps[i] : gaps[i][1..]) + t + (i == tokens.Length-1 ? trailing : "");
            }
        }
        Choice? result = Solve(0, 0, false);
        if (budgetExceeded || result is null || (!result.Inserted && !stranded)) return null;
        var lines = new List<string>();
        for (Choice? c = result; c is not null; c = c.Next) lines.Add(c.Line);
        string wrapped = string.Join("\n", lines);
        return BuildRevealMap(text, wrapped) is not null ? wrapped : null;
    }

    // A bounded diagnostic of overflow points in greedy whole-word wrapping.
    // Local fit does not imply selection by the global line-count optimizer.
    public static string DescribeOverflow(string text, float width, Func<string,float> measure, int minimumFragmentLength)
    {
        if (!Eligible(text)) return "ineligible text";
        var reports = new List<string>();
        string line = "";
        int end = 0;
        foreach (Match tokenMatch in Regex.Matches(text, @"[^ ]+"))
        {
            string token = tokenMatch.Value;
            string gap = text.Substring(end, tokenMatch.Index-end);
            end = tokenMatch.Index + tokenMatch.Length;
            string suffix = end == text.TrimEnd(' ').Length ? text[end..] : "";
            string full = line + gap + token + suffix;
            if (measure(full) <= width) { line = full; continue; }
            if (reports.Count >= 12) { reports.Add("... (truncated)"); break; }
            Match m = Word.Match(token);
            string report = $"[{measure(line)}] {line} + {token} [{measure(full)}]: ";
            if (!m.Success || !Breaks.TryGetValue(m.Groups["word"].Value, out var points)) report += "no dictionary points";
            else
            {
                string word=m.Groups["word"].Value, lead=m.Groups["lead"].Value, tail=m.Groups["tail"].Value;
                var details=new List<string>();
                foreach(int point in points)
                {
                    string prefix=lead+word[..point]+"-";
                    float w=measure(line+gap+prefix);
                    string reason=point<minimumFragmentLength || word.Length-point<minimumFragmentLength ? "fragment limit" : w>width ? "too wide" : measure(word[point..]+tail+suffix)>width ? "suffix too wide" : "local fit";
                    details.Add($"{word[..point]}-{word[point..]} [{w}: {reason}]");
                }
                report += string.Join(", ",details);
            }
            reports.Add(report); line=(gap.Length > 0 ? gap[1..] : gap)+token+suffix;
        }
        return reports.Count==0 ? "no whole-word overflow" : string.Join(" | ",reports);
    }

    // Letter pages are already divided by the game. Keep authored paragraph breaks,
    // never join paragraphs or change pagination. Only plain paragraphs are eligible.
    public static string? TryWrapPage(string text, float width, Func<string, float> measure, bool keepPrepositionsTogether = false, int minimumFragmentLength = 2, bool allowConsecutiveHyphens = true)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 2048 || text.Contains('\r') || text.Contains('\n')) return null;
        string[] paragraphs = text.Split('^');
        bool changed = false;
        for (int i = 0; i < paragraphs.Length; i++)
        {
            string p = paragraphs[i];
            if (p.Length == 0) continue;
            if (!Plain.IsMatch(p)) return null;
            string? candidate = TryWrap(p, width, measure, keepPrepositionsTogether, minimumFragmentLength, allowConsecutiveHyphens);
            if (candidate is null) continue;
            if (BuildRevealMap(p, candidate) is null) return null;
            paragraphs[i] = candidate.Replace('\n', '^');
            changed = true;
        }
        return changed ? string.Join("^", paragraphs) : null;
    }

    // Collection previews use real line breaks, not SpriteText caret separators.
    // Native paragraph layout is the fallback; blank lines are preserved literally.
    public static string? TryWrapMultiline(string text, string native, float width, Func<string,float> measure,
        Func<string,string> nativeWrap, bool keepPrepositionsTogether = false, int minimumFragmentLength = 2, bool allowConsecutiveHyphens = true)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 2048 || !float.IsFinite(width) || width <= 0) return null;
        string normalized = text.Replace("\r\n", "\n");
        if (!normalized.Contains('\n') || normalized.Contains('\r') || !SamePlainText(text,native)) return null;
        string[] paragraphs = normalized.Split('\n');
        bool changed = false;
        for (int i = 0; i < paragraphs.Length; i++)
        {
            string original = paragraphs[i];
            if (original.Length == 0) continue;
            // Preserve literal whitespace-only lines. Unsupported markup still fails closed.
            if (original.Trim(' ').Length == 0) continue;
            if (!Plain.IsMatch(original) && !Eligible(original)) return null;
            string baseline = nativeWrap(original).Replace("\r\n", "\n").TrimEnd(' ', '\n');
            if (baseline.Contains('\r') || !SamePlainText(original, baseline)) return null;
            string? candidate = TryWrap(original, width, measure, keepPrepositionsTogether, minimumFragmentLength, allowConsecutiveHyphens);
            if (candidate is not null && LineCount(candidate) <= LineCount(baseline) && BuildRevealMap(original,candidate) is not null)
            {
                paragraphs[i] = candidate;
                changed = true;
            }
            else
            {
                // Native wrapping may add/remove spaces. For authored nonstandard
                // spacing only accept a fallback that maps to the original exactly.
                bool special = original != original.Trim(' ') || original.Contains("  ");
                if (special)
                {
                    string trailingSpaces = original[original.TrimEnd(' ').Length..];
                    baseline += trailingSpaces;
                    if (BuildRevealMap(original,baseline) is null) return null;
                }
                paragraphs[i] = baseline;
            }
            if (!Array.TrueForAll(paragraphs[i].Split('\n'), line => measure(line) <= width)) return null;
        }
        string result = string.Join("\n", paragraphs);
        if (!changed || LineCount(result) > LineCount(native.Replace("\r\n", "\n"))) return null;
        // Match the platform's native line delimiter for the game's 15-line preview truncation.
        return native.Contains("\r\n") ? result.Replace("\n", "\r\n") : result;
    }

    // Map the vanilla typewriter position to the formatted copy, without mutating the dialogue.
    // A line break replacing a space consumes one original character. A discretionary
    // hyphen + newline consumes no original character and is revealed with the preceding letter.
    public static int[]? BuildRevealMap(string original, string wrapped)
    {
        int i = 0, j = 0;
        var map = new int[original.Length + 1];
        while (j < wrapped.Length)
        {
            if (i < original.Length && (original[i] == wrapped[j] || (original[i] == ' ' && wrapped[j] == '\n')))
            { i++; j++; map[i] = j; }
            else if (i > 0 && j + 1 < wrapped.Length && wrapped[j] == '-' && wrapped[j + 1] == '\n')
            { j += 2; map[i] = j; }
            else return null;
        }
        return i == original.Length ? map : null;
    }

    public static bool SamePlainText(string input, string output)
        => string.Join(" ", input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
           == string.Join(" ", output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static int LineCount(string text) => text.Split('\n').Length;
}

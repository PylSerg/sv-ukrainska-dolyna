using System;
using System.Text.RegularExpressions;

namespace UkrainianValley.Hyphenation;

// ASCII space and individually verified Ukrainian і, І, ї, Ї have independent policies.
// Vanilla adds this offset on both edges of an internal space.
[Flags]
public enum GlyphMask { None = 0, I = 1, Yi = 2, UpperYi = 4, UpperI = 8, All = I | Yi | UpperYi | UpperI }

public static class SpriteSpacing
{
    public static int Offset(char c, int native, bool active)
        => active && c == ' ' && native == 0 ? -2 : native;

    // One native pixel on each edge; leave existing nonzero metrics alone.
    public static int GlyphOffset(char c, int native, bool active)
        => active && MaskFor(c) != GlyphMask.None && native == 0 ? -1 : native;

    public static GlyphMask MaskFor(char c) => c switch
    {
        'і' => GlyphMask.I, 'ї' => GlyphMask.Yi, 'Ї' => GlyphMask.UpperYi, 'І' => GlyphMask.UpperI,
        _ => GlyphMask.None
    };
    public static bool HasCompactGlyph(string text)
        => text.IndexOf('і') >= 0 || text.IndexOf('ї') >= 0 || text.IndexOf('Ї') >= 0 || text.IndexOf('І') >= 0;
    public static int GlyphOffset(char c, int native, GlyphMask mask)
        => GlyphOffset(c, native, (mask & MaskFor(c)) != GlyphMask.None);

    // Verify both single and repeated glyph advances independently. Keep at least
    // the measured Latin i advance and a positive interior advance.
    public static bool VerifiedDiaeresis(int normal, int compact, int pairNormal, int pairCompact,
        int latin, int carrier, float zoom)
        => VerifiedGlyph(normal, compact, latin, zoom)
            && compact - carrier >= 2 * zoom
            && pairCompact > compact
            && Math.Abs(pairNormal - pairCompact - 4 * zoom) <= 1
            && Math.Abs((pairCompact - compact) - (compact - carrier)) <= 1;

    // Measure an internal і in the same Cyrillic carrier as Latin i.
    // Fail closed if there is no excess width, or the font path ignores the hook.
    public static bool VerifiedGlyph(int normal, int compact, int latin, float zoom)
        => float.IsFinite(zoom) && zoom > 0 && latin > 0 && compact > 0
            && normal > compact && normal - latin >= 2 * zoom - 1
            && compact >= latin - 1
            && Math.Abs(normal - compact - 2 * zoom) <= 1;

    // Each internal glyph contributes twice, but a final glyph only once to the native width.
    // The leading, trailing, repeated and punctuation probes must agree independently.
    public static bool VerifiedEdges(int leading, int trailing, int pair, int punctuation, float zoom)
        => float.IsFinite(zoom) && zoom > 0
            && Math.Abs(leading - 2 * zoom) <= 1
            && Math.Abs(trailing - zoom) <= 1
            && Math.Abs(pair - 3 * zoom) <= 1
            && Math.Abs(punctuation - 2 * zoom) <= 1;

    public static GlyphMask GlobalMask(bool enabled, bool ukrainian, bool installed, GlyphMask verified)
        => enabled && ukrainian && installed ? verified : GlyphMask.None;

    public static bool Verified(int normal, int compact, float zoom)
        => float.IsFinite(zoom) && zoom > 0 && compact > 0 && normal > compact
            && Math.Abs(normal - 8 * zoom) <= 1
            && Math.Abs(compact - 4 * zoom) <= 1;

    // Only a single interior ASCII word separator; retain alignment and control padding.
    private static bool WordEdge(char c) => char.IsLetterOrDigit(c) || ".,!?;:()«»’'–—…-".IndexOf(c) >= 0;
    public static bool InteriorSpace(string text, int index)
        => index > 0 && index + 1 < text.Length && text[index] == ' '
            && WordEdge(text[index - 1]) && WordEdge(text[index + 1]);

    // Apply one extra pixel on the left edge of punctuation only, not both edges.
    // Leave the distance from punctuation to the following word unchanged.
    public static int ContextOffset(string text, int index, int native, bool left, bool space, GlyphMask punctuation)
    {
        if (index < 0 || index >= text.Length) return native;
        char c = text[index];
        if (space && native == 0 && InteriorSpace(text, index)) return -2;
        if (left && index > 0 && (c == ',' || c == '.') && native == -2
            && (MaskFor(text[index - 1]) & punctuation) != GlyphMask.None) return native - 1;
        return native;
    }

    public static bool VerifiedPair(int normal, int compact, float zoom)
        => float.IsFinite(zoom) && zoom > 0 && compact > 0
            && Math.Abs(normal - compact - zoom) <= 1;

    private static readonly Regex PortraitName = new(
        @"\A[А-Яа-яҐґЄєІіЇїA-Za-z .’'\-]+\z", RegexOptions.CultureInvariant);
    public static bool SafePortraitName(string text, int limit, int width, int height, bool junimo, int maxWidth)
        => !junimo && limit == 999999 && width == -1 && height == 999999 && maxWidth == 99999
            && !string.IsNullOrEmpty(text) && text.Length <= 64 && HasCompactGlyph(text) && PortraitName.IsMatch(text);

    // Pages may have explicit caret line breaks and signature indentation.
    // Never compact pages with unsupported control codes.
    private static readonly Regex PageText = new(
        @"\A[А-Яа-яҐґЄєІіЇїA-Za-z0-9 .,!?;:()«»'’\-–—…^]+\z",
        RegexOptions.CultureInvariant);
    public static bool SafePage(string text)
        => !string.IsNullOrEmpty(text) && text.Length <= 2048 && PageText.IsMatch(text);
}

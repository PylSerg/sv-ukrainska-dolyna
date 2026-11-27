using System;
using System.Text.RegularExpressions;

namespace UkrainianValley.Hyphenation;

// Only the normal ASCII space in the sprite-sheet font is adjusted.
// Vanilla adds this offset on both edges of an internal space.
public static class SpriteSpacing
{
    public static int Offset(char c, int native, bool active)
        => active && c == ' ' && native == 0 ? -2 : native;

    public static bool Verified(int normal, int compact, float zoom)
        => float.IsFinite(zoom) && zoom > 0 && compact > 0 && normal > compact
            && Math.Abs(normal - 8 * zoom) <= 1
            && Math.Abs(compact - 4 * zoom) <= 1;

    // Pages may have explicit caret line breaks and signature indentation.
    // Never compact pages with unsupported control codes.
    private static readonly Regex PageText = new(
        @"\A[А-Яа-яҐґЄєІіЇїA-Za-z0-9 .,!?;:()«»'’\-–—…^]+\z",
        RegexOptions.CultureInvariant);
    public static bool SafePage(string text)
        => !string.IsNullOrEmpty(text) && text.Length <= 2048 && PageText.IsMatch(text);
}

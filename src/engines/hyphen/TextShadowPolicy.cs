using System;
namespace UkrainianValley.Hyphenation;
public static class TextShadowPolicy
{
    public static bool ShouldSuppress(bool enabled, bool disableShadows, string? locale) =>
        enabled && disableShadows && string.Equals(locale, "uk", StringComparison.OrdinalIgnoreCase);
}

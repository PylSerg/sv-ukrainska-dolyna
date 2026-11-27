using System;
namespace UkrainianValley.Hyphenation;

// Pure routing policy, independent of the game runtime.
public static class UiContext
{
    public static bool CanParse(bool active, bool blocked, string? scope, bool expanded)
        => active && !blocked && scope is not null && (scope == "item" || expanded);
    public static bool CanDialogue(bool active, bool blocked, bool question, bool exactText, bool exactGeometry, bool expanded, bool portrait)
        => active && !blocked && exactText && exactGeometry && (expanded || (portrait && !question));
    public static bool CanPage(bool active, bool blocked, bool mail, bool expanded, bool exactPage)
        => active && !blocked && exactPage && (mail || expanded);
    // Item tooltips on both platforms: use scaled glyph metrics, and prefer native layout
    // unless discretionary wrapping actually saves a line. Fail closed.
    public static float ScaledWidth(float width, float scale)
        => float.IsFinite(width) && width >= 0 && float.IsFinite(scale) && scale > 0
            ? width * scale : float.PositiveInfinity;
    // Desktop 1.6.15 and Android 1.6.15.3 melee tooltips allocate the maximum of the six
    // localized stat labels (with 9999) plus 92px for icon/spacing.
    // Keep 48px of that outer width unused by description text.
    public static int InventoryWeaponDescriptionWidth(int nativeWidth, float maxStatLabelWidth)
    {
        if (nativeWidth <= 16 || nativeWidth > 4096 || !float.IsFinite(maxStatLabelWidth) || maxStatLabelWidth <= 0 || maxStatLabelWidth > 4096) return nativeWidth;
        int outer = (int)Math.Floor(maxStatLabelWidth + 92f);
        int usable = Math.Min(512, outer - 48);
        return Math.Max(nativeWidth, usable);
    }
    public static bool StrictItemScope(string? scope) => scope == "item";
    public static bool AcceptLineCount(int candidate, int native, bool strictItem)
        => candidate > 0 && native > 0 && (strictItem ? candidate < native : candidate <= native);
    public static bool IsNativeSingleLine(string original, string native)
        => !native.Contains('\n') && !native.Contains('\r') && Hyphenator.SamePlainText(original, native);
    // Board signatures are authored as a separate paragraph. Wrap the body natively
    // and keep the entire short signature atomic; never collapse the blank line.
    public static string? PreserveBoardSignature(string text, float width, Func<string,float> measure, Func<string,string> nativeWrap)
    {
        if (string.IsNullOrEmpty(text) || !float.IsFinite(width) || width <= 0) return null;
        string normalized = text.Replace("\r\n", "\n");
        int split = normalized.LastIndexOf("\n\n", StringComparison.Ordinal);
        if (split <= 0) return null;
        string signature = normalized[(split+2)..];
        if (!signature.StartsWith("– ", StringComparison.Ordinal) || signature.Contains('\n') || signature.Contains('\r') || signature.Length > 48 || measure(signature) > width) return null;
        string body = normalized[..split];
        string wrapped = nativeWrap(body).Replace("\r\n", "\n").TrimEnd(' ', '\n');
        if (!Hyphenator.SamePlainText(body, wrapped) || !Array.TrueForAll(wrapped.Split('\n'), line => measure(line) <= width)) return null;
        return wrapped + "\n\n" + signature;
    }
    public static string? CatalogueDescriptionKey(string? id) => id switch
    {
        "(F)1308" => @"Strings\Objects:CatalogueDescription",
        "(F)1226" => @"Strings\Objects:FurnitureCatalogueDescription",
        _ => null
    };
    public static bool IsExcludedMenu(string? name) => name is "ShopMenu" or "PurchaseAnimalsMenu" or "ChooseFromListMenu" or "ChooseFromIconsMenu" or "ConfirmationDialog" or "CharacterCustomization" or "OptionsPage" or "OptionsElement" or "OptionsButton" or "OptionsInputListener" or "DigitEntryMenu";
}

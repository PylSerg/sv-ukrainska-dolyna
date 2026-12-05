using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace UkrainianValley.Hyphenation;

public sealed partial class ModEntry
{
    private static ModEntry? Instance;
    private Settings Config = new();
    private bool reportedFailure, spriteInstalled, letterInstalled;
    private bool spacingInstalled, spacingVerified;
    private float spacingProbeZoom = float.NaN;
    private string spacingDiagnostic = "Sprite spacing not measured yet.";
    [ThreadStatic] private static bool compactSpriteScope;
    [ThreadStatic] private static bool probingGlyphs;
    [ThreadStatic] private static GlyphMask probeGlyphMask;
    private GlyphMask glyphSpacingVerified;
    private float glyphProbeZoom = float.NaN;
    private string glyphDiagnostic = "Ukrainian glyph spacing not measured yet.";
    private int uiHooks, uiSkipped, uiApplied;
    private string lastUiDiagnostic = "No eligible UI text measured yet.";
    [ThreadStatic] private static string? parseScope;
    [ThreadStatic] private static int blockedDepth;
    [ThreadStatic] private static bool measuringNativeParagraph;
    private static readonly Dictionary<MethodBase, string> scopes = new();
    private static MethodInfo? catalogueWidth;
    private static FieldInfo? dialogueX, dialogueY, dialogueWidth, dialogueHeight, questionHeight, mobileLetterWidth;

    #if ANDROID
    [ThreadStatic] private static string? diagnosticItem;
    private readonly DiagnosticDedup automaticLog = new(512);
    private readonly DiagnosticDedup metricKeys = new(512);
    private void LogItem(string message)
    {
        if (Config.AutomaticAndroidDiagnostics && automaticLog.TryAdd(message)) Monitor.Log("[UV20] " + message, LogLevel.Info);
    }
    private static string LineMetrics(string text, SpriteFont font, float scale)
    {
        if (text.Length > 4096) return "text too long";
        return string.Join(" | ", Array.ConvertAll(text.Replace("\r\n", "\n").Split('\n'), line => $"[{font.MeasureString(line.TrimEnd(' ')).X * scale:0.##} px] {line.TrimEnd(' ')}"));
    }
    // Harmony stores __state by patch declaring type. Keep diagnostics separate from BeforeScope's tuple state.
    private static class DiagnosticPatches
    {
        public static void BeforeTooltip(MethodBase __originalMethod, object[] __args, out string? __state) => BeforeDiagnosticTooltip(__originalMethod, __args, out __state);
        public static void BeforeDescription(Item __instance, out string? __state) => BeforeDiagnosticDescription(__instance, out __state);
        public static Exception? AfterTooltip(Exception? __exception, string? __state) => AfterDiagnosticTooltip(__exception, __state);
    }
    public static void BeforeDiagnosticTooltip(MethodBase __originalMethod, object[] __args, out string? __state)
    {
        __state = diagnosticItem;
        var mod = Instance;
        if (mod is null || !mod.Active || !mod.Config.AutomaticAndroidDiagnostics) return;
        try
        {
            var parameters = __originalMethod.GetParameters();
            Item? item = null; SpriteFont? font = null; string? text = null, title = null;
            var geometry = new System.Text.StringBuilder();
            for (int i=0; i<parameters.Length && i<__args.Length; i++)
            {
                string? name = parameters[i].Name;
                if (name == "hoveredItem" && __args[i] is Item found) item = found;
                else if (name is "text" or "hoverText") text = __args[i]?.ToString();
                else if (name is "boldTitleText" or "hoverTitle") title = __args[i]?.ToString();
                else if (__args[i] is SpriteFont sf) font = sf;
                else if (name is "width" or "height" or "boxWidthOverride" or "boxHeightOverride" or "boxScale" or "drawSmall") geometry.Append($" {name}={__args[i]}");
            }
            if (item is not null) diagnosticItem = item.QualifiedItemId;
            if (diagnosticItem is null || string.IsNullOrEmpty(text)) return;
            var f = font ?? Game1.smallFont;
            if (!mod.metricKeys.TryAdd($"DRAW {diagnosticItem} {title} {__originalMethod.Name} {geometry} {text}")) return;
            mod.LogItem($"DRAW {diagnosticItem} title={title}; {__originalMethod.Name};{geometry}; input={text.Replace("\n", " | ")}; font metrics at scale 1: {(f is null ? "unavailable" : LineMetrics(text, f, 1f))}");
        }
        catch (Exception e) { mod.Failure(e); }
    }
    public static void BeforeDiagnosticDescription(Item __instance, out string? __state)
    {
        __state = diagnosticItem;
        try { if (Instance?.Active == true && Instance.Config.AutomaticAndroidDiagnostics) diagnosticItem = __instance.QualifiedItemId; }
        catch (Exception e) { Instance?.Failure(e); }
    }
    public static Exception? AfterDiagnosticTooltip(Exception? __exception, string? __state)
    {
        diagnosticItem = __state;
        return __exception;
    }
    public static void ObserveDiagnosticBox(MethodBase __originalMethod, object[] __args)
    {
        var mod = Instance;
        if (mod is null || diagnosticItem is null || !mod.Active || !mod.Config.AutomaticAndroidDiagnostics) return;
        try
        {
            var parameters = __originalMethod.GetParameters();
            var geometry = new System.Text.StringBuilder();
            for (int i=0; i<parameters.Length && i<__args.Length; i++)
                if (parameters[i].Name is "width" or "height" or "scale" or "drawShadow" or "sourceRect") geometry.Append($" {parameters[i].Name}={__args[i]}");
            if (geometry.Length > 0) mod.LogItem($"BOX {diagnosticItem}; {__originalMethod.Name}; actual draw arguments (outer rectangle):{geometry}");
        }
        catch (Exception e) { mod.Failure(e); }
    }
#endif
    private SpriteFont? weaponWidthFont;
    private float weaponMaxStatLabelWidth;
    public static void AfterInventoryWeaponDescriptionWidth(Item __instance, ref int __result)
    {
        var mod = Instance;
        // Only the inventory menu and the weapon class whose
        // draw, height calculation and getDescription all call this method.
        if (mod is null || !mod.Active || Excluded() || Game1.activeClickableMenu is not GameMenu || __instance is not StardewValley.Tools.MeleeWeapon || Game1.smallFont is null) return;
        try
        {
            var font = Game1.smallFont;
            if (!ReferenceEquals(mod.weaponWidthFont, font))
            {
                float max = font.MeasureString(Game1.content.LoadString(@"Strings\UI:ItemHover_Damage", 9999, 9999)).X;
                foreach (string key in new[] { "Speed", "DefenseBonus", "CritChanceBonus", "CritPowerBonus", "Weight" })
                    max = Math.Max(max, font.MeasureString(Game1.content.LoadString(@"Strings\UI:ItemHover_" + key, 9999)).X);
                mod.weaponMaxStatLabelWidth = max;
                mod.weaponWidthFont = font;
            }
            int before = __result;
            __result = UiContext.InventoryWeaponDescriptionWidth(before, mod.weaponMaxStatLabelWidth);
            if (__result != before)
            {
#if ANDROID
                if (mod.Config.AutomaticAndroidDiagnostics) mod.LogItem($"WIDTH {__instance.QualifiedItemId}; native={before}; predicted outer stat width={(int)(mod.weaponMaxStatLabelWidth + 92)}; description={__result}; reserved padding=48");
#else
                mod.itemTrace.Add($"WIDTH {__instance.QualifiedItemId}; native={before}; predicted outer stat width={(int)(mod.weaponMaxStatLabelWidth + 92)}; description={__result}; reserved padding=48");
#endif
            }
        }
        catch (Exception e) { mod.Failure(e); }
    }
    private readonly RecentInspection catalogueTrace = new(12);
    private readonly RecentInspection itemTrace = new(48);
    private readonly Dictionary<string, string> catalogueRaw = new(StringComparer.Ordinal);
    private string? MatchCatalogue(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 512) return null;
        foreach (var pair in catalogueRaw)
            if (text.StartsWith(pair.Value[..Math.Min(6, pair.Value.Length)], StringComparison.Ordinal) && Hyphenator.SamePlainText(pair.Value, text)) return pair.Key;
        return null;
    }
    private InspectionFrame currentFrame = new(), completedFrame = new();
    private bool inFrame;
    private string lastLetterDiagnostic = "No eligible letter page measured yet.";
    private string lastDialogueDiagnostic = "No eligible dialogue measured yet.";
    private int applied, spriteApplied, letterApplied, cacheHits;
    private bool lastDialogueCacheHit, lastLetterCacheHit;
    private string? observedDialogue;
    private const int CacheLimit = 512;
    private const int SpriteCacheLimit = 384;
    private readonly Dictionary<(string Text, SpriteFont Font, int Width, float Scale, bool MobileItem), string?> parseCache = new();
    private readonly Dictionary<(string Text, int Width, int Height, float Zoom, bool Compact, GlyphMask Glyphs, GlyphMask Punctuation), (Layout? Layout, string Diagnostic)> spriteCache = new();
    private readonly Dictionary<(string Text, int Width, int Height, float Zoom, int Page, int Count, bool Mail, bool Compact, GlyphMask Glyphs, GlyphMask Punctuation), (string? Text, string Diagnostic)> letterCache = new();
    private const int LetterCacheLimit = 128;
    private sealed record Layout(string Text, int[] Reveal);
    [ThreadStatic] private static DialogueBox? drawingDialogue;
    private static FieldInfo? questionField, mailPagesField, mailPageField, isMailField;
    [ThreadStatic] private static LetterViewerMenu? drawingLetter;

    private IModHelper Helper = null!;
    private IMonitor Monitor = null!;
    public void Entry(IModHelper helper, IMonitor monitor)
    {
        Helper = helper; Monitor = monitor;
        Instance = this;
        Config = helper.ReadConfig<Settings>();
        Config.MinimumFragmentLength = Math.Clamp(Config.MinimumFragmentLength, 2, 3);
        helper.ConsoleCommands.Add("uv_hyphen", "status | on | off | dialogue-on | dialogue-off | letter-on | letter-off | ui-on | ui-off | spacing-on | spacing-off | glyphs-on | glyphs-off | punctuation-on | punctuation-off | shadows-on | shadows-off | prepositions-on | prepositions-off | fragments-2 | fragments-3 | consecutive-on | consecutive-off | diagnostics-on | diagnostics-off | clear | inspect", Command);
        helper.ConsoleCommands.Add("uvhi", "Alias for uv_hyphen inspect", (_, _) => Command("uv_hyphen", new[] { "inspect" }));
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => ClearCaches();
        helper.Events.Display.Rendering += (_, _) => { currentFrame = new InspectionFrame(); inFrame = true; };
        helper.Events.Display.Rendered += (_, _) => { currentFrame.Menu = Game1.activeClickableMenu; completedFrame = currentFrame; inFrame = false; };
        var harmony = new Harmony("UkrainianValley.Hyphenation");
        try
        {
            #if ANDROID
            MethodInfo? target = AccessTools.Method(typeof(Game1), "parseText", new[] { typeof(string), typeof(SpriteFont), typeof(int), typeof(float) });
#else
            MethodInfo? target = AccessTools.Method(typeof(Game1), "parseText", new[] { typeof(string), typeof(SpriteFont), typeof(int) });
#endif
            if (target is null || !target.IsStatic || target.ReturnType != typeof(string))
                Monitor.Log("Compatible Game1.parseText overload not found.", LogLevel.Warn);
            else
            {
                harmony.Patch(target, postfix: new HarmonyMethod(typeof(ModEntry), nameof(AfterParseText)));
                Monitor.Log("parseText hook installed: " + target.GetParameters().Length + " parameters.", LogLevel.Info);
            }
        }
        catch (Exception e) { Monitor.Log("parseText hook skipped: " + e.Message, LogLevel.Warn); }
        InstallUiScopes(harmony);
        try
        {
            var furniture = typeof(StardewValley.Objects.Furniture);
            catalogueWidth = AccessTools.Method(furniture, "getDescriptionWidth", Type.EmptyTypes);
            var load = AccessTools.Method(furniture, "loadDescription", Type.EmptyTypes);
            var get = AccessTools.Method(furniture, "getDescription", Type.EmptyTypes);
            if (load is null || get is null || load.ReturnType != typeof(string) || get.ReturnType != typeof(string)) throw new MissingMethodException("Catalogue description methods not found.");
            harmony.Patch(load, prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeCatalogueLoad)));
            harmony.Patch(get, prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeCatalogueDescription)));
            foreach (var method in typeof(IClickableMenu).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
                if ((method.Name == "drawHoverText" || method.Name == "drawToolTip" || method.Name == "drawToolTipOverridePosition" || method.Name == "drawMobileTextPanel" || method.Name == "drawMobileFloatingToolTip") && method.GetMethodBody() is not null)
                    harmony.Patch(method, prefix: new HarmonyMethod(typeof(ModEntry), nameof(ObserveItemTooltip)));
            Monitor.Log("Universal catalogue single-wrap and persistent item trace installed.", LogLevel.Info);
        }
        catch (Exception e) { Monitor.Log("Catalogue hook skipped: " + e.Message, LogLevel.Warn); }
#if ANDROID
        int diagnosticHooks = 0;
        foreach (var method in typeof(IClickableMenu).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
        {
            try
            {
                if (method.GetMethodBody() is null) continue;
                if (method.Name is "drawHoverText" or "drawToolTip" or "drawToolTipOverridePosition" or "drawMobileTextPanel" or "drawMobileFloatingToolTip" or "drawMobileToolTip")
                {
                    harmony.Patch(method, prefix: new HarmonyMethod(typeof(DiagnosticPatches), nameof(DiagnosticPatches.BeforeTooltip)), finalizer: new HarmonyMethod(typeof(DiagnosticPatches), nameof(DiagnosticPatches.AfterTooltip)));
                    diagnosticHooks++;
                }
                else if (method.Name == "drawTextureBox")
                {
                    harmony.Patch(method, prefix: new HarmonyMethod(typeof(ModEntry), nameof(ObserveDiagnosticBox)));
                    diagnosticHooks++;
                }
            }
            catch (Exception e) { Monitor.Log("[UV20] diagnostic hook skipped " + method.Name + ": " + e.Message, LogLevel.Warn); }
        }
        foreach (var entry in scopes)
        {
            if (entry.Value != "item" || entry.Key.Name != "getDescription" || entry.Key.DeclaringType is null || !typeof(Item).IsAssignableFrom(entry.Key.DeclaringType)) continue;
            try
            {
                var prefix = new HarmonyMethod(typeof(DiagnosticPatches), nameof(DiagnosticPatches.BeforeDescription)) { priority = Priority.First };
                harmony.Patch(entry.Key, prefix: prefix, finalizer: new HarmonyMethod(typeof(DiagnosticPatches), nameof(DiagnosticPatches.AfterTooltip)));
                diagnosticHooks++;
            }
            catch (Exception e) { Monitor.Log("[UV20] description diagnostic hook skipped: " + e.Message, LogLevel.Warn); }
        }
        Monitor.Log($"[UV20] Automatic Android item diagnostics enabled={Config.AutomaticAndroidDiagnostics}; hooks={diagnosticHooks}; limit=512 unique records per session.", LogLevel.Info);
#endif
        try
        {
            var widthMethod = AccessTools.Method(typeof(Item), "getDescriptionWidth", Type.EmptyTypes);
            if (widthMethod is null || widthMethod.ReturnType != typeof(int)) throw new InvalidOperationException("Expected Item.getDescriptionWidth not found");
            harmony.Patch(widthMethod, postfix: new HarmonyMethod(typeof(ModEntry), nameof(AfterInventoryWeaponDescriptionWidth)));
            Monitor.Log("[UV22] Universal melee inventory width alignment installed.", LogLevel.Info);
        }
        catch (Exception e) { Monitor.Log("[UV22] melee inventory width hook skipped: " + e.Message, LogLevel.Warn); }
        // Exact body render calls only, never response text or game data.
        try
        {
            questionField = AccessTools.Field(typeof(DialogueBox), "isQuestion");
            dialogueX = AccessTools.Field(typeof(DialogueBox), "x");
            dialogueY = AccessTools.Field(typeof(DialogueBox), "y");
            dialogueWidth = AccessTools.Field(typeof(DialogueBox), "width");
            dialogueHeight = AccessTools.Field(typeof(DialogueBox), "height");
            questionHeight = AccessTools.Field(typeof(DialogueBox), "heightForQuestions");
            MethodInfo? draw = AccessTools.Method(typeof(DialogueBox), "draw", new[] { typeof(SpriteBatch) });
            MethodInfo? sprite = AccessTools.Method(typeof(SpriteText), "drawString", new[] { typeof(SpriteBatch), typeof(string), typeof(int), typeof(int), typeof(int), typeof(int), typeof(int), typeof(float), typeof(float), typeof(bool), typeof(int), typeof(string), typeof(Microsoft.Xna.Framework.Color?), typeof(SpriteText.ScrollTextAlignment) });
            if (questionField?.FieldType != typeof(bool) || draw is null || sprite is null) throw new MissingMethodException("Expected dialogue signature not found.");
            harmony.Patch(draw, prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeDialogue)), finalizer: new HarmonyMethod(typeof(ModEntry), nameof(AfterDialogue)));
            harmony.Patch(sprite, prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeSpriteText)), finalizer: new HarmonyMethod(typeof(ModEntry), nameof(AfterSpriteText)));
            spriteInstalled = true;
        }
        catch (Exception e) { Monitor.Log("SpriteText dialogue hook skipped: " + e.Message, LogLevel.Warn); }
        // The sprite-sheet renderer applies each internal character offset twice
        // (current/neighbor) in both the width calculator and the draw loop.
        // Ukrainian glyph offsets are global; pair/space metrics use indexed call sites.
        try
        {
            MethodInfo? offset = AccessTools.Method(typeof(SpriteText), "getWidthOffsetForChar", new[] { typeof(char) });
            if (offset is null || !offset.IsStatic || offset.ReturnType != typeof(int))
                throw new MissingMethodException("Expected sprite-sheet character offset signature not found.");
            harmony.Patch(offset, postfix: new HarmonyMethod(typeof(ModEntry), nameof(AfterWidthOffset)));
            spacingInstalled = true;
            InstallIndexedSpacing(harmony, offset);
        }
        catch (Exception e) { Monitor.Log("Compact sprite spacing hook skipped: " + e.Message, LogLevel.Warn); }
        // The desktop game's LetterViewerMenu.draw passes mailMessage[page] directly
        // to SpriteText.drawString. Only replace this exact render argument; never mutate pages.
        try
        {
            if (!spriteInstalled) throw new InvalidOperationException("SpriteText hook unavailable.");
            mailPagesField = AccessTools.Field(typeof(LetterViewerMenu), "mailMessage");
            mailPageField = AccessTools.Field(typeof(LetterViewerMenu), "page");
            isMailField = AccessTools.Field(typeof(LetterViewerMenu), "isMail");
#if ANDROID
            mobileLetterWidth = AccessTools.Field(typeof(LetterViewerMenu), "letterWidth");
            if (mobileLetterWidth?.FieldType != typeof(int)) throw new MissingFieldException("Mobile letterWidth not found.");
#endif
            MethodInfo? draw = AccessTools.Method(typeof(LetterViewerMenu), "draw", new[] { typeof(SpriteBatch) });
            if (mailPagesField?.FieldType != typeof(List<string>) || mailPageField?.FieldType != typeof(int) || isMailField?.FieldType != typeof(bool) || draw is null)
                throw new MissingMethodException("Expected letter render fields not found.");
            harmony.Patch(draw, prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeLetter)), finalizer: new HarmonyMethod(typeof(ModEntry), nameof(AfterLetter)));
            letterInstalled = true;
        }
        catch (Exception e) { Monitor.Log("Letter hook skipped: " + e.Message, LogLevel.Warn); }
        try { InstallTextShadows(harmony); } catch (Exception e) { Monitor.Log("[UV29] Text shadow initialization incomplete: " + e.Message, LogLevel.Warn); }
        Monitor.Log($"Experimental wrapping; enabled={Config.Enabled}; dictionary={Hyphenator.DictionarySize}; dialogue hook={spriteInstalled}; dialogue enabled={Config.DialogueEnabled}; letter hook={letterInstalled}; letter enabled={Config.LetterEnabled}; bind prepositions={Config.KeepPrepositionsTogether}; min fragment={Config.MinimumFragmentLength}; consecutive hyphens={Config.AllowConsecutiveHyphens}; UI enabled={Config.UiEnabled}; UI hooks={uiHooks}; UI skipped={uiSkipped}; spacing hook={spacingInstalled}; compact spacing={Config.CompactSpriteSpacing}.", LogLevel.Info);
    }

    // The only methods granted parseText access are presentation/description
    // methods observed in the desktop 1.6.15 assembly. Never grant Game1._draw.
    private void InstallUiScopes(Harmony harmony)
    {
        var game = typeof(Game1).Assembly;
        void Add(string type, string method, string scope)
        {
            try
            {
                Type? t = game.GetType(type);
                if (t is null) { uiSkipped++; return; }
                bool found = false;
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != method || m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() is null) continue;
                    if (scopes.ContainsKey(m)) continue;
                    harmony.Patch(m, prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeScope)), finalizer: new HarmonyMethod(typeof(ModEntry), nameof(AfterScope)));
                    scopes[m] = scope; uiHooks++; found = true;
                }
                if (!found) uiSkipped++;
            }
            catch (Exception e) { uiSkipped++; Monitor.Log($"UI hook skipped {type}.{method}: {e.Message}", LogLevel.Trace); }
        }
        const string menus = "StardewValley.Menus.";
        foreach (string t in new[] { "QuestLog", "LevelUpMenu", "CarpenterMenu", "AnimalQueryMenu", "Billboard", "AboutMenu", "SkillsPage", "CollectionsPage", "PowersTab", "InventoryPage", "CraftingPage", "ItemGrabMenu", "StorageContainer", "ForgeMenu", "GeodeMenu", "TailoringMenu", "DyeMenu", "MuseumMenu", "AnimalPage", "MapPage", "BuffsDisplay", "Toolbar", "JunimoNoteMenu" })
            Add(menus + t, "draw", t is "InventoryPage" or "ItemGrabMenu" or "Toolbar" ? "item" : t);
        foreach (string t in new[] { "CollectionsPage", "PowersTab", "AdvancedGameOptions", "JojaCDMenu" }) Add(menus + t, "performHoverAction", t);
        Add(menus + "CollectionsPage", "createDescription", "CollectionsPage");
        Add(menus + "SpecialOrdersBoard", "DrawQuestDetails", "SpecialOrdersBoard");
        Add(menus + "PondQueryMenu", "getDisplayedText", "PondQueryMenu");
        Add(menus + "MapPage", "drawTooltip", "MapPage");
        Add(menus + "IClickableMenu", "drawHoverText", "item");
        Add(menus + "IClickableMenu", "drawToolTip", "item");
        foreach (string t in new[] { "StardewValley.Object", "StardewValley.Tool", "StardewValley.Tools.MeleeWeapon", "StardewValley.Tools.WateringCan", "StardewValley.Objects.Boots", "StardewValley.Objects.Clothing", "StardewValley.Objects.Furniture", "StardewValley.Objects.Hat", "StardewValley.Objects.Mannequin", "StardewValley.Objects.Ring", "StardewValley.Objects.Trinkets.Trinket" })
            Add(t, "getDescription", "item");
        Add("StardewValley.CraftingRecipe", "getDescriptionHeight", "item");
        Add("StardewValley.CraftingRecipe", "drawRecipeDescription", "item");
        Add("StardewValley.HUDMessage", "ForCornerTextbox", "HUD message");
        // Exclusions override nested scopes, including item tooltips in shops.
        foreach (string t in new[] { "ShopMenu", "PurchaseAnimalsMenu", "ChooseFromListMenu", "ChooseFromIconsMenu", "ConfirmationDialog", "CharacterCustomization", "OptionsPage", "OptionsElement", "OptionsButton", "OptionsInputListener", "DigitEntryMenu" }) Add(menus + t, "draw", "blocked");
        Monitor.Log($"Context hooks: {uiHooks}; unavailable: {uiSkipped}.", LogLevel.Info);
    }
    public static bool BeforeCatalogueLoad(StardewValley.Objects.Furniture __instance, ref string __result)
    {
        var mod = Instance;
        if (mod is null || !mod.Active || Excluded()) return true;
        string? key = UiContext.CatalogueDescriptionKey(__instance.QualifiedItemId);
        if (key is null) return true;
        try
        {
            string raw = Game1.content.LoadString(key);
            if (string.IsNullOrWhiteSpace(raw)) return true;
            mod.catalogueRaw[__instance.QualifiedItemId] = raw;
            __result = raw;
            mod.catalogueTrace.Add($"loadDescription {__instance.QualifiedItemId}: raw={raw}");
            return false;
        }
        catch (Exception e) { mod.Failure(e); return true; }
    }
    public static bool BeforeCatalogueDescription(StardewValley.Objects.Furniture __instance, ref string __result)
    {
        var mod = Instance;
        if (mod is null || !mod.Active || Excluded() || measuringNativeParagraph) return true;
        string? key = UiContext.CatalogueDescriptionKey(__instance.QualifiedItemId);
        if (key is null) return true;
        try
        {
            string raw = Game1.content.LoadString(key);
            int width = catalogueWidth?.Invoke(__instance, null) is int w ? w : 0;
            if (string.IsNullOrWhiteSpace(raw) || width <= 16 || width > 4096 || Game1.smallFont is null) return true;
            mod.catalogueRaw[__instance.QualifiedItemId] = raw;
            string wrapped;
            bool prior = measuringNativeParagraph;
            try {
                measuringNativeParagraph = true;
#if ANDROID
                wrapped = Game1.parseText(raw, Game1.smallFont, width, 1f);
#else
                wrapped = Game1.parseText(raw, Game1.smallFont, width);
#endif
            }
            finally { measuringNativeParagraph = prior; }
            if (!Hyphenator.SamePlainText(raw, wrapped)) return true;
            __result = wrapped;
            mod.catalogueTrace.Add($"getDescription {__instance.QualifiedItemId}; width={width}; native single pass; raw={raw}; output={wrapped.Replace("\n", " | ")}");
#if ANDROID
            if (mod.Config.AutomaticAndroidDiagnostics && mod.metricKeys.TryAdd($"CATALOGUE {__instance.QualifiedItemId} {width} {raw} {wrapped}")) mod.LogItem($"CATALOGUE {__instance.QualifiedItemId}; width={width}; scale=1; raw={raw}; native/final={LineMetrics(wrapped, Game1.smallFont, 1f)}");
#endif
            return false;
        }
        catch (Exception e) { mod.Failure(e); return true; }
    }
    public static void ObserveItemTooltip(MethodBase __originalMethod, object[] __args)
    {
        var mod = Instance;
        if (mod is null || !mod.Active) return;
        try
        {
            var parameters = __originalMethod.GetParameters();
            string? id = null, text = null;
            for (int i = 0; i < parameters.Length && i < __args.Length; i++)
            {
                string? name = parameters[i].Name;
                if (name == "hoveredItem" && __args[i] is Item item) id = item.QualifiedItemId;
                else if (name is "text" or "hoverText") text = __args[i]?.ToString();
            }
            id ??= mod.MatchCatalogue(text);
            if (id is null || string.IsNullOrEmpty(text)) return;
            var geometry = new System.Text.StringBuilder();
            for (int i = 0; i < parameters.Length && i < __args.Length; i++)
                if (parameters[i].Name is "width" or "height" or "boxWidthOverride" or "boxHeightOverride" or "boxScale") geometry.Append($" {parameters[i].Name}={__args[i]}");
            string entry = $"{__originalMethod.Name} {id};{geometry}; input={text?.Replace("\n", " | ")}";
            mod.itemTrace.Add(entry);
            if (UiContext.CatalogueDescriptionKey(id) is not null) mod.catalogueTrace.Add(entry);
        }
        catch (Exception e) { mod.Failure(e); }
    }
    public static void BeforeScope(MethodBase __originalMethod, out (string? Scope, int Blocked) __state)
    {
        __state = (parseScope, blockedDepth);
        if (!scopes.TryGetValue(__originalMethod, out string? scope)) return;
        if (scope == "blocked") blockedDepth++;
        else if (parseScope is null || parseScope == "item") parseScope = scope;
    }
    public static Exception? AfterScope(Exception? __exception, (string? Scope, int Blocked) __state)
    {
        parseScope = __state.Scope; blockedDepth = __state.Blocked;
        return __exception;
    }
    private static bool Excluded()
    {
        if (blockedDepth > 0) return true;
        // The type chain also protects subclasses of vanilla shop/selection menus.
        for (Type? t = Game1.activeClickableMenu?.GetType(); t is not null; t = t.BaseType)
            if (UiContext.IsExcludedMenu(t.Name)) return true;
        return false;
    }
    private static bool DialogueGeometry(DialogueBox box, int x, int y, int width, bool portrait, bool question)
    {
        if (dialogueX?.GetValue(box) is not int bx || dialogueY?.GetValue(box) is not int by || dialogueWidth?.GetValue(box) is not int bw) return false;
        if (question)
            return dialogueHeight?.GetValue(box) is int h && questionHeight?.GetValue(box) is int qh && x == bx + 8 && y == by + 12 - (qh - h) && width == bw - 16;
        #if ANDROID
        return x == bx + 8 && y == by + 12 && width == (portrait ? bw - 484 : bw - 12);
#else
        return x == bx + 8 && y == by + 8 && width == (portrait ? bw - 484 : bw);
#endif
    }
    private bool Active => Config.Enabled && string.Equals(Helper.GameContent.CurrentLocale, "uk", StringComparison.OrdinalIgnoreCase);
    private void ClearCaches()
    {
        parseCache.Clear(); spriteCache.Clear(); letterCache.Clear(); catalogueTrace.Clear(); itemTrace.Clear();
        catalogueRaw.Clear();
        weaponWidthFont = null; weaponMaxStatLabelWidth = 0;
        currentFrame = new(); completedFrame = new(); inFrame = false;
        observedDialogue = null;
        lastDialogueDiagnostic = "No eligible dialogue measured yet.";
        lastLetterDiagnostic = "No eligible letter page measured yet.";
        lastDialogueCacheHit = lastLetterCacheHit = false;
        lastUiDiagnostic = "No eligible UI text measured yet.";
        ResetIndexedSpacing();
        spacingProbeZoom = float.NaN;
        spacingVerified = false;
        spacingDiagnostic = "Sprite spacing not measured yet.";
        glyphProbeZoom = float.NaN;
        glyphSpacingVerified = GlyphMask.None;
        glyphDiagnostic = "Ukrainian glyph spacing not measured yet.";
    }
    private void Command(string command, string[] args)
    {
        switch (args.Length == 1 ? args[0].ToLowerInvariant() : "status")
        {
            case "on": Config.Enabled = true; break;
            case "off": Config.Enabled = false; break;
            case "dialogue-on": Config.DialogueEnabled = true; break;
            case "dialogue-off": Config.DialogueEnabled = false; break;
            case "letter-on": Config.LetterEnabled = true; break;
            case "letter-off": Config.LetterEnabled = false; break;
            case "ui-on": Config.UiEnabled = true; break;
            case "ui-off": Config.UiEnabled = false; break;
            case "spacing-on": Config.CompactSpriteSpacing = true; break;
            case "spacing-off": Config.CompactSpriteSpacing = false; break;
            case "glyphs-on": Config.CompactUkrainianGlyphs = true; break;
            case "glyphs-off": Config.CompactUkrainianGlyphs = false; break;
            case "punctuation-on": Config.CompactPunctuationPairs = true; break;
            case "punctuation-off": Config.CompactPunctuationPairs = false; break;
            case "shadows-on": Config.DisableTextShadows = false; break;
            case "shadows-off": Config.DisableTextShadows = true; break;
            case "prepositions-on": Config.KeepPrepositionsTogether = true; break;
            case "prepositions-off": Config.KeepPrepositionsTogether = false; break;
            case "fragments-2": Config.MinimumFragmentLength = 2; break;
            case "fragments-3": Config.MinimumFragmentLength = 3; break;
            case "consecutive-on": Config.AllowConsecutiveHyphens = true; break;
            case "consecutive-off": Config.AllowConsecutiveHyphens = false; break;
            case "diagnostics-on": Config.AutomaticAndroidDiagnostics = true; break;
            case "diagnostics-off": Config.AutomaticAndroidDiagnostics = false; break;
            case "clear": ClearCaches(); break;
            case "status": break;
            case "inspect":
                string activeReport = completedFrame.Report(Game1.activeClickableMenu, Game1.activeClickableMenu?.GetType().Name ?? "world/no menu");
                Monitor.Log(activeReport, LogLevel.Info);
                string historyReport = "Last eligible UI measurement (historical, may be from a previous screen):\n" + lastUiDiagnostic + "\nRecent catalogue calls (historical):\n" + catalogueTrace.Report() + "\nRecent item tooltip/parse calls (historical):\n" + itemTrace.Report();
                Monitor.Log(historyReport, LogLevel.Info);
                GlyphMask activeGlyphs = GlobalGlyphs();
                string spacingReport = $"Compact sprite spacing: enabled={Config.CompactSpriteSpacing}; hook={spacingInstalled}. {spacingDiagnostic}\nCompact Ukrainian glyphs: enabled={Config.CompactUkrainianGlyphs}. {glyphDiagnostic}";
                spacingReport += $"\nGlobal SpriteText glyphs: mask={activeGlyphs}; indexed spacing: {IndexedReport()}.";
                spacingReport += $"\nText shadows: {TextShadowReport()}.";
                Monitor.Log(spacingReport, LogLevel.Info);
                try
                {
                    string path = System.IO.Path.Combine(Helper.DirectoryPath, "hyphen-inspect.txt");
                    System.IO.File.WriteAllText(path, activeReport + "\n" + historyReport + "\n" + spacingReport, new System.Text.UTF8Encoding(false));
                    Monitor.Log("UTF-8 diagnostics: " + path, LogLevel.Info);
                }
                catch (Exception e) { Monitor.Log("Could not write diagnostics: " + e.Message, LogLevel.Warn); }
                return;
            default: Monitor.Log("Usage: uv_hyphen status | on | off | dialogue-on | dialogue-off | letter-on | letter-off | ui-on | ui-off | spacing-on | spacing-off | glyphs-on | glyphs-off | punctuation-on | punctuation-off | shadows-on | shadows-off | prepositions-on | prepositions-off | fragments-2 | fragments-3 | consecutive-on | consecutive-off | diagnostics-on | diagnostics-off | clear | inspect", LogLevel.Info); return;
        }
        if (args.Length == 1 && args[0].ToLowerInvariant() is "on" or "off" or "dialogue-on" or "dialogue-off" or "letter-on" or "letter-off" or "ui-on" or "ui-off" or "spacing-on" or "spacing-off" or "glyphs-on" or "glyphs-off" or "punctuation-on" or "punctuation-off" or "shadows-on" or "shadows-off" or "prepositions-on" or "prepositions-off" or "fragments-2" or "fragments-3" or "consecutive-on" or "consecutive-off" or "diagnostics-on" or "diagnostics-off") { ClearCaches(); Helper.WriteConfig(Config); }
        Monitor.Log($"enabled={Config.Enabled}; locale={Helper.GameContent.CurrentLocale}; changed calls={applied}; dialogue draws={spriteApplied}; dialogue hook={spriteInstalled}; dialogue enabled={Config.DialogueEnabled}; cache hits={cacheHits}; letter draws={letterApplied}; letter hook={letterInstalled}; letter enabled={Config.LetterEnabled}; bind prepositions={Config.KeepPrepositionsTogether}; min fragment={Config.MinimumFragmentLength}; consecutive hyphens={Config.AllowConsecutiveHyphens}; cache entries={parseCache.Count + spriteCache.Count + letterCache.Count}; UI enabled={Config.UiEnabled}; UI hooks={uiHooks}; UI applied={uiApplied}; compact spacing={Config.CompactSpriteSpacing}; compact glyphs={Config.CompactUkrainianGlyphs}; spacing hook={spacingInstalled}; automatic Android diagnostics={Config.AutomaticAndroidDiagnostics}; text shadows: {TextShadowReport()}; reopen menu.", LogLevel.Info);
    }
    private void Failure(Exception e)
    {
        if (reportedFailure) return;
        reportedFailure = true;
        Monitor.Log("Experimental wrapping skipped: " + e.Message, LogLevel.Warn);
    }
    public static void AfterParseText(string __0, SpriteFont __1, int __2,
#if ANDROID
        float __3,
#endif
        ref string __result)
    {
        ModEntry? mod = Instance;
        if (mod is null || __1 is null || string.IsNullOrEmpty(__0) || string.IsNullOrEmpty(__result) || measuringNativeParagraph) return;
#if ANDROID
        string nativeDiagnostic = __result;
        bool logDiagnostic = mod.Config.AutomaticAndroidDiagnostics && mod.Active && !Excluded() && (parseScope == "item" || diagnosticItem is not null);
#endif
        try
        {
#if ANDROID
            float traceScale = __3;
#else
            float traceScale = 1f;
#endif
            if (mod.Active && !Excluded() && parseScope == "item")
                mod.itemTrace.Add($"parseText item; width={__2}; scale={traceScale}; input={__0.Replace("\n", " | ")}; native={__result.Replace("\n", " | ")}");
            if (mod.Active && !Excluded() && mod.MatchCatalogue(__0) is string catalogueId)
            {
                mod.catalogueTrace.Add($"parseText {catalogueId}; scope={parseScope ?? "none"}; width={__2}; scale={traceScale}; native only; input={__0.Replace("\n", " | ")}; output={__result.Replace("\n", " | ")}");
                return;
            }
            if (!UiContext.CanParse(mod.Active, Excluded() || (drawingDialogue is not null && questionField?.GetValue(drawingDialogue) is not false), parseScope, mod.Config.UiEnabled)
                || !Hyphenator.SamePlainText(__0, __result)) return;
            if (parseScope == "SpecialOrdersBoard" && __0.Contains("\n\n"))
            {
                try
                {
                    measuringNativeParagraph = true;
#if ANDROID
                    float scale = __3;
                    if (!float.IsFinite(scale) || scale <= 0) return;
                    string? signed = UiContext.PreserveBoardSignature(__0, __2, line => UiContext.ScaledWidth(__1.MeasureString(line).X, scale), body => Game1.parseText(body, __1, __2, scale));
#else
                    string? signed = UiContext.PreserveBoardSignature(__0, __2, line => __1.MeasureString(line).X, body => Game1.parseText(body, __1, __2));
#endif
                    if (signed is not null) __result = signed;
                }
                finally { measuringNativeParagraph = false; }
                return;
            }
            bool multiline = parseScope == "CollectionsPage" && mod.Config.UiEnabled && __0.Contains('\n');
            if (!multiline && !Hyphenator.Eligible(__0)) return;
            if (__2 <= 16 || __2 > 4096 || !__0.Contains(' ') || Hyphenator.LineCount(__result) < 2) return;
            #if ANDROID
            if (!float.IsFinite(__3) || __3 <= 0) return;
            bool strictItem = UiContext.StrictItemScope(parseScope);
            float measureScale = strictItem ? __3 : 1f;
            var key = (__0, __1, __2, __3, strictItem);
#else
            bool strictItem = UiContext.StrictItemScope(parseScope);
            float measureScale = 1f;
            var key = (__0, __1, __2, 1f, strictItem);
#endif
            float Measure(string line) => UiContext.ScaledWidth(__1.MeasureString(line).X, measureScale);
            bool hit = mod.parseCache.TryGetValue(key, out string? candidate);
            if (!hit)
            {
                if (multiline)
                {
                    try
                    {
                        measuringNativeParagraph = true;
                        candidate = Hyphenator.TryWrapMultiline(__0, __result, __2, Measure,
                            #if ANDROID
                            s => Game1.parseText(s, __1, __2, __3), mod.Config.KeepPrepositionsTogether
#else
                            s => Game1.parseText(s, __1, __2), mod.Config.KeepPrepositionsTogether
 #endif
                            , mod.Config.MinimumFragmentLength, mod.Config.AllowConsecutiveHyphens);
                    }
                    finally { measuringNativeParagraph = false; }
                }
                else candidate = Hyphenator.TryWrap(__0, __2, Measure, mod.Config.KeepPrepositionsTogether, mod.Config.MinimumFragmentLength, mod.Config.AllowConsecutiveHyphens);
                // Check the native parser against each proposed physical line on both platforms.
                // Never feed a generated paragraph back through the custom postfix.
                if (strictItem && candidate is not null)
                {
                    try
                    {
                        measuringNativeParagraph = true;
                        if (!Array.TrueForAll(candidate.Replace("\r\n", "\n").Split('\n'), line =>
                        {
#if ANDROID
                            string nativeLine = Game1.parseText(line, __1, __2, __3).TrimEnd(' ');
#else
                            string nativeLine = Game1.parseText(line, __1, __2).TrimEnd(' ');
#endif
                            return UiContext.IsNativeSingleLine(line, nativeLine);
                        })) candidate = null;
                    }
                    finally { measuringNativeParagraph = false; }
                }
                if (mod.parseCache.Count >= CacheLimit) mod.parseCache.Clear();
                mod.parseCache[key] = candidate;
            }
            else mod.cacheHits++;
            bool accepted = candidate is not null && UiContext.AcceptLineCount(Hyphenator.LineCount(candidate), Hyphenator.LineCount(__result), strictItem)
                && Array.TrueForAll(candidate.Replace("\r\n", "\n").Split('\n'), line => Measure(line) <= __2);
            mod.lastUiDiagnostic = $"UI context={parseScope}; multiline={multiline}; cache hit={hit}; width={__2}; measurement scale={measureScale}; strict item={strictItem}; native lines={Hyphenator.LineCount(__result)}; candidate lines={(candidate is null ? 0 : Hyphenator.LineCount(candidate))}; {(accepted ? "accepted" : "unchanged")}. Text: {__0}";
            if (strictItem) mod.itemTrace.Add($"decision width={__2}; {(accepted ? "accepted" : "native retained")}; input={__0}; native={__result.Replace("\n", " | ")}; candidate={candidate?.Replace("\n", " | ")}");
            if (mod.inFrame) mod.currentFrame.Ui = mod.lastUiDiagnostic;
            if (!accepted) return;
            __result = candidate!; mod.applied++; mod.uiApplied++;
        }
        catch (Exception e) { mod.Failure(e); }
#if ANDROID
        finally
        {
            if (logDiagnostic)
            {
                try
                {
                    string metricKey = $"PARSE {diagnosticItem} {parseScope} {__2} {__3} {__0} {nativeDiagnostic} {__result}";
                    if (mod.metricKeys.TryAdd(metricKey)) mod.LogItem($"PARSE {diagnosticItem ?? "id not available at parse stage"}; scope={parseScope ?? "none"}; width={__2}; scale={__3}; raw={__0.Replace("\n", " | ")}; native={LineMetrics(nativeDiagnostic, __1, __3)}; final={LineMetrics(__result, __1, __3)}; modified={nativeDiagnostic != __result}");
                }
                catch (Exception e) { mod.Failure(e); }
            }
        }
#endif
    }
    public static void BeforeDialogue(DialogueBox __instance, out DialogueBox? __state)
    {
        __state = drawingDialogue;
        drawingDialogue = __instance;
        var mod = Instance;
        if (mod is null) return;
        try
        {
            string current = __instance.getCurrentString();
            if (mod.inFrame) mod.currentFrame.Dialogue = $"Dialogue observed; no exact eligible SpriteText call yet. Text: {current}";
            if (current != mod.observedDialogue)
            {
                mod.observedDialogue = current;
                mod.lastDialogueCacheHit = false;
                mod.lastDialogueDiagnostic = $"Dialogue observed; no exact eligible SpriteText call yet. Text: {current}";
            }
        }
        catch (Exception e) { mod.Failure(e); }
    }
    public static Exception? AfterDialogue(Exception? __exception, DialogueBox? __state)
    {
        drawingDialogue = __state;
        return __exception;
    }
    public static void BeforeLetter(LetterViewerMenu __instance, out LetterViewerMenu? __state)
    {
        __state = drawingLetter;
        drawingLetter = __instance;
        if (Instance is ModEntry mod && mod.inFrame) mod.currentFrame.Letter = "Letter/note observed; no exact eligible body draw measured in this frame (disabled, excluded, unsupported geometry or render mode).";
    }
    public static Exception? AfterLetter(Exception? __exception, LetterViewerMenu? __state)
    {
        drawingLetter = __state;
        return __exception;
    }
    private static bool LetterGeometry(LetterViewerMenu box, int x, int y, int width)
    {
#if ANDROID
        return mobileLetterWidth?.GetValue(box) is int w && x == box.xPositionOnScreen + 32 && y == box.yPositionOnScreen + 80 && width == w * 4 - 64;
#else
        return x == box.xPositionOnScreen + 32 && y == box.yPositionOnScreen + 32 && width == box.width - 64;
#endif
    }
    private void WrapLetter(LetterViewerMenu box, ref string text, int x, int y, int characterLimit, int width, int height)
    {
        if (!letterInstalled || !Config.LetterEnabled || characterLimit != 999999 || height != 999999 ||
            !LetterGeometry(box, x, y, width) ||
            isMailField?.GetValue(box) is not bool mail || !UiContext.CanPage(Active, Excluded(), mail, Config.UiEnabled, true) || mailPagesField?.GetValue(box) is not List<string> pages ||
            mailPageField?.GetValue(box) is not int page || page < 0 || page >= pages.Count || pages[page] != text) return;
        var key = (text, width, height, SpriteText.FontPixelZoom, page, pages.Count, mail, compactSpriteScope || GlobalSpaces(), GlobalGlyphs(), GlobalPunctuation());
        if (!letterCache.TryGetValue(key, out var entry))
        {
            int available = width - 8;
            float Measure(string s) => SpriteText.getWidthOfString(s, 100000);
            int originalHeight = SpriteText.getHeightOfString(text, width);
            string? candidate = Hyphenator.TryWrapPage(text, available, Measure, Config.KeepPrepositionsTogether, Config.MinimumFragmentLength, Config.AllowConsecutiveHyphens);
            int newHeight = candidate is null ? 0 : SpriteText.getHeightOfString(candidate, width);
            string? formatted = candidate is not null && newHeight > 0 && originalHeight > 0 && newHeight <= originalHeight ? candidate : null;
            string reason = candidate is null ? "unchanged: no page candidate (see paragraph diagnostics)" : originalHeight <= 0 || newHeight <= 0 ? "unchanged: invalid height" : newHeight > originalHeight ? "unchanged: candidate exceeds original page height" : "accepted";
            string diagnostic = $"{(mail ? "Letter" : "Note/book")} page={page + 1}/{pages.Count}; width={width}; usable={available}; compact spacing={compactSpriteScope}; compact glyphs={GlobalGlyphs()}; old height={originalHeight}; new height={(candidate is null ? "n/a" : newHeight.ToString())}; {reason}.\n" +
                PageInspection.Describe(text, candidate, width, available, Measure, Config.KeepPrepositionsTogether, Config.MinimumFragmentLength, Config.AllowConsecutiveHyphens);
            if (letterCache.Count >= LetterCacheLimit) letterCache.Clear();
            entry = (formatted, diagnostic);
            letterCache[key] = entry;
            lastLetterCacheHit = false;
        }
        else { cacheHits++; lastLetterCacheHit = true; }
        lastLetterDiagnostic = entry.Diagnostic;
        if (inFrame) currentFrame.Letter = $"Letter cache hit: {lastLetterCacheHit}. {entry.Diagnostic}";
        if (entry.Text is not null) { text = entry.Text; letterApplied++; }
    }
    // Global only for verified Ukrainian glyphs; native measurements and draws use the same offset.
    private static GlyphMask GlobalGlyphs()
    {
        if (probingGlyphs) return probeGlyphMask;
        var mod = Instance;
        if (mod is null || !mod.spacingInstalled || !mod.Config.CompactUkrainianGlyphs) return GlyphMask.None;
        try
        {
            if (!mod.Active) return GlyphMask.None;
            return SpriteSpacing.GlobalMask(true, true, true, mod.VerifyGlyphSpacing());
        }
        catch (Exception e) { mod.Failure(e); return GlyphMask.None; }
    }
    public static void AfterWidthOffset(char __0, ref int __result)
    {
        if (!(Instance?.indexedSpacingInstalled ?? false) && compactSpriteScope && __0 == ' ')
            __result = SpriteSpacing.Offset(__0, __result, true);
        else if (SpriteSpacing.MaskFor(__0) != GlyphMask.None && __result == 0)
            __result = SpriteSpacing.GlyphOffset(__0, __result, GlobalGlyphs());
    }

    private bool SpacingBody(string text, int x, int y, int limit, int width, int height, bool junimo, int scroll)
    {
        if (!spacingInstalled || !Active || Excluded() ||
            junimo || scroll != -1 || width <= 16 || width > 4096 ||
            !Config.CompactSpriteSpacing || !text.Contains(' ')) return false;
        if (drawingLetter is LetterViewerMenu letter)
        {
            return letterInstalled && Config.LetterEnabled && limit == 999999 && height == 999999 &&
                LetterGeometry(letter, x, y, width) &&
                isMailField?.GetValue(letter) is bool mail &&
                UiContext.CanPage(true, false, mail, Config.UiEnabled, true) &&
                mailPagesField?.GetValue(letter) is List<string> pages &&
                mailPageField?.GetValue(letter) is int page && page >= 0 && page < pages.Count &&
                pages[page] == text && SpriteSpacing.SafePage(text);
        }
        if (drawingDialogue is not DialogueBox box || !Config.DialogueEnabled ||
            text != box.getCurrentString() || questionField?.GetValue(box) is not bool question)
            return false;
        bool portrait = box.isPortraitBox();
        return UiContext.CanDialogue(true, false, question, true,
            DialogueGeometry(box, x, y, width, portrait, question), Config.UiEnabled, portrait)
            && Hyphenator.Eligible(text);
    }

    private bool VerifySpacing()
    {
        float zoom = SpriteText.FontPixelZoom;
        if (spacingProbeZoom == zoom) return spacingVerified;
        spacingProbeZoom = zoom;
        spacingVerified = false;
        // Verify actual measurement rather than assuming the patched method was used.
        // A different font path or an inlined method fails closed.
        try
        {
            compactSpriteScope = false;
            int normal = SpriteText.getWidthOfString("а а", 100000) - SpriteText.getWidthOfString("аа", 100000);
            compactSpriteScope = true;
            int reduced = SpriteText.getWidthOfString("а а", 100000) - SpriteText.getWidthOfString("аа", 100000);
            spacingVerified = SpriteSpacing.Verified(normal, reduced, zoom);
            spacingDiagnostic = $"Probe: zoom={zoom}; native internal space={normal}px; compact={reduced}px; verified={spacingVerified}.";
            return spacingVerified;
        }
        catch (Exception e)
        {
            spacingDiagnostic = "Spacing probe skipped: " + e.Message;
            return false;
        }
        finally { compactSpriteScope = false; }
    }

    private GlyphMask VerifyGlyphSpacing()
    {
        float zoom = SpriteText.FontPixelZoom;
        if (!float.IsFinite(zoom) || zoom <= 0) return GlyphMask.None;
        if (glyphProbeZoom == zoom) return glyphSpacingVerified;
        glyphProbeZoom = zoom;
        glyphSpacingVerified = GlyphMask.None;
        bool previousSpace = compactSpriteScope;
        bool previousProbe = probingGlyphs;
        GlyphMask previousMask = probeGlyphMask;
        try
        {
            compactSpriteScope = false;
            probingGlyphs = true;
            probeGlyphMask = GlyphMask.None;
            int Measure(string s) => SpriteText.getWidthOfString(s, 100000);
            int latin = Measure("аiа"), carrier = Measure("аа");
            var report = new List<string>();
            foreach (char c in new[] { 'і', 'ї', 'Ї', 'І' })
            {
                probeGlyphMask = GlyphMask.None;
                string single = "а" + c + "а", pair = "а" + c + c + "а";
                string leading = c + "а", trailing = "а" + c, repeated = new string(c, 2), punct = c + ".";
                int native = Measure(single), beforePair = Measure(pair);
                int l = Measure(leading), t = Measure(trailing), r = Measure(repeated), p = Measure(punct);
                probeGlyphMask = SpriteSpacing.MaskFor(c);
                int compact = Measure(single), afterPair = Measure(pair);
                int dl = l - Measure(leading), dt = t - Measure(trailing),
                    dr = r - Measure(repeated), dp = p - Measure(punct);
                bool verified = SpriteSpacing.VerifiedDiaeresis(native, compact, beforePair, afterPair, latin, carrier, zoom)
                    && SpriteSpacing.VerifiedEdges(dl, dt, dr, dp, zoom);
                if (verified) glyphSpacingVerified |= SpriteSpacing.MaskFor(c);
                report.Add($"{single}={native}->{compact}px; {pair}={beforePair}->{afterPair}px; edge deltas {leading}={dl}, {trailing}={dt}, {repeated}={dr}, {punct}={dp}; verified={verified}");
            }
            var mixed = new List<string>();
            foreach (string sample in new[] { "ії", "їі", "і а", "ї а", "і ", "ї ", "ї,", "аї" })
            {
                probeGlyphMask = GlyphMask.None;
                int native = Measure(sample);
                probeGlyphMask = glyphSpacingVerified;
                int compact = Measure(sample);
                mixed.Add($"{sample.Replace(" ", "·")}={native}->{compact}px");
            }
            glyphDiagnostic = $"Glyph probe: zoom={zoom}; аiа={latin}px; аа={carrier}px; "
                + string.Join(" | ", report) + $"; active mask={glyphSpacingVerified}; mixed/space: " + string.Join(", ", mixed) + ".";
            return glyphSpacingVerified;
        }
        catch (Exception e)
        {
            glyphSpacingVerified = GlyphMask.None;
            glyphDiagnostic = "Glyph probe skipped: " + e.Message;
            return GlyphMask.None;
        }
        finally { compactSpriteScope = previousSpace; probeGlyphMask = previousMask; probingGlyphs = previousProbe; }
    }

    public static void BeforeSpriteText(ref string __1, int __2, int __3, ref int __4, int __5, int __6, bool __9, int __10, out bool __state)
    {
        __state = compactSpriteScope;
        compactSpriteScope = false;
        ModEntry? mod = Instance;
        try
        {
            if (mod is not null && !mod.indexedSpacingInstalled && mod.SpacingBody(__1, __2, __3, __4, __5, __6, __9, __10))
                compactSpriteScope = mod.VerifySpacing();
        }
        catch (Exception e) { mod?.Failure(e); compactSpriteScope = false; }
        WrapSpriteText(ref __1, __2, __3, ref __4, __5, __6, __9, __10);
    }

    public static Exception? AfterSpriteText(Exception? __exception, bool __state)
    {
        compactSpriteScope = __state;
        return __exception;
    }

    private static void WrapSpriteText(ref string __1, int __2, int __3, ref int __4, int __5, int __6, bool __9, int __10)
    {
        ModEntry? mod = Instance;
        DialogueBox? box = drawingDialogue;
        if (mod is null || !mod.spriteInstalled) return;
        try
        {
            if (drawingLetter is LetterViewerMenu letter)
            {
                if (mod.Active && !Excluded() && !__9 && __10 == -1 && __5 > 16 && __5 <= 4096)
                    mod.WrapLetter(letter, ref __1, __2, __3, __4, __5, __6);
                return;
            }
            if (box is null || __1 != box.getCurrentString()) return;
            bool portrait = box.isPortraitBox();
            bool? question = questionField?.GetValue(box) as bool?;
            string? rejection = !mod.Active ? "disabled or non-Ukrainian locale"
                : !mod.Config.DialogueEnabled ? "dialogue disabled"
                : Excluded() ? "excluded menu"
                : question is null ? "unknown question state"
                : !UiContext.CanDialogue(true, false, question.Value, true, DialogueGeometry(box, __2, __3, __5, portrait, question.Value), mod.Config.UiEnabled, portrait) ? "excluded dialogue geometry or mode"
                : __9 || __10 != -1 ? "special SpriteText render mode"
                : __5 <= 16 || __5 > 4096 ? "width outside safe bounds"
                : Hyphenator.IneligibleReason(__1);
            if (rejection is not null)
            {
                mod.lastDialogueCacheHit = false;
                mod.lastDialogueDiagnostic = $"Dialogue rejected: {rejection}. Text: {__1}";
                if (mod.inFrame) mod.currentFrame.Dialogue = mod.lastDialogueDiagnostic;
                return;
            }
            var key = (__1, __5, __6, SpriteText.FontPixelZoom, compactSpriteScope || GlobalSpaces(), GlobalGlyphs(), GlobalPunctuation());
            if (!mod.spriteCache.TryGetValue(key, out var entry))
            {
                Layout? layout = null;
                int oldHeight = SpriteText.getHeightOfString(__1, __5);
                // Keep the previously successful 8px margin; measure each candidate line
                // using the native SpriteText font instead of estimating glyph widths.
                int available = __5 - (!portrait && question is false ? 24 : 8);
                float Measure(string s) => SpriteText.getWidthOfString(s, 100000);
                string? candidate = Hyphenator.TryWrap(__1, available, Measure, mod.Config.KeepPrepositionsTogether, mod.Config.MinimumFragmentLength, mod.Config.AllowConsecutiveHyphens);
                string reason = "no improving eligible wrap";
                if (candidate is not null)
                {
                    int[]? reveal = Hyphenator.BuildRevealMap(__1, candidate);
                    string formatted = candidate.Replace('\n', '^');
                    int newHeight = SpriteText.getHeightOfString(formatted, __5);
                    if (reveal is not null && oldHeight > 0 && newHeight > 0 && newHeight <= oldHeight && (__6 <= 0 || newHeight <= __6))
                        {
                        if (Array.TrueForAll(candidate.Split('\n'), line => Measure(line) <= available))
                            layout = new Layout(formatted, reveal);
                    }
                    reason = layout is null ? $"rejected: height={newHeight}, original height={oldHeight}, limit={__6}" : "accepted";
                }
                string widths = candidate is null ? "none" : string.Join("; ", Array.ConvertAll(candidate.Split('\n'), line => $"[{Measure(line)}] {line}"));
                string alex = __1.Contains("зміцнів", StringComparison.OrdinalIgnoreCase)
                    ? $"; Alex prefix + split width={Measure("Гей, ти, мабуть, добряче зміц-")}" : "";
                string diagnostic = $"Last measured eligible dialogue: width={__5}; usable={available}; zoom={SpriteText.FontPixelZoom}; compact spacing={compactSpriteScope}; compact glyphs={GlobalGlyphs()}; original height={oldHeight}{alex}; {reason}. Text: {__1}. Candidate: {widths}\nWhole-word baseline (local fit only): {Hyphenator.DescribeOverflow(__1, available, Measure, mod.Config.MinimumFragmentLength)}";
                if (mod.spriteCache.Count >= SpriteCacheLimit) mod.spriteCache.Clear();
                entry = (layout, diagnostic);
                mod.spriteCache[key] = entry;
                mod.lastDialogueCacheHit = false;
            }
            else { mod.cacheHits++; mod.lastDialogueCacheHit = true; }
            mod.lastDialogueDiagnostic = entry.Diagnostic;
            if (mod.inFrame) mod.currentFrame.Dialogue = $"Dialogue cache hit: {mod.lastDialogueCacheHit}. {entry.Diagnostic}";
            var selected = entry.Layout;
            if (selected is null) return;
            // Preserve the vanilla reveal progress; never mutate dialogue text/state.
            if (__4 >= 0) __4 = __4 >= __1.Length ? selected.Text.Length : selected.Reveal[__4];
            __1 = selected.Text; mod.spriteApplied++;
        }
        catch (Exception e) { mod.Failure(e); }
    }
}
public sealed class Settings
{
    public bool AutomaticAndroidDiagnostics { get; set; } = false;
    public bool Enabled { get; set; } = true;
    public bool DialogueEnabled { get; set; } = true;
    public bool LetterEnabled { get; set; } = true;
    public bool UiEnabled { get; set; } = true;
    public bool CompactSpriteSpacing { get; set; } = true;
    public bool CompactUkrainianGlyphs { get; set; } = true;
    public bool CompactPunctuationPairs { get; set; } = true;
    public bool DisableTextShadows { get; set; } = true;
    public bool KeepPrepositionsTogether { get; set; } = false;
    public int MinimumFragmentLength { get; set; } = 2;
    public bool AllowConsecutiveHyphens { get; set; } = true;
}

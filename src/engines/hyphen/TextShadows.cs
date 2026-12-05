using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace UkrainianValley.Hyphenation;

public sealed partial class ModEntry
{
    private int textShadowHooks, textShadowSkipped;
    private readonly Dictionary<MethodBase,int> textShadowSites = new();
    private const BindingFlags ShadowMethods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    private static bool RemoveTextShadow()
    {
        var mod = Instance;
        if (mod is null || !mod.Config.Enabled || !mod.Config.DisableTextShadows) return false;
        try { return TextShadowPolicy.ShouldSuppress(mod.Config.Enabled, mod.Config.DisableTextShadows, mod.Helper.GameContent.CurrentLocale); }
        catch { return false; } // locale not initialized: retain vanilla
    }

    // Do not alter foreground color, font, position, scale, depth, or layout.
    public static void BeforeTextShadowIntensity(ref float shadowIntensity)
    {
        if (RemoveTextShadow()) shadowIntensity = 0f;
    }
    public static void BeforeColoredTextShadow(ref Color shadowColor)
    {
        if (RemoveTextShadow()) shadowColor = default;
    }
    public static void BeforeNullableColoredTextShadow(ref Color? shadowColor)
    {
        if (RemoveTextShadow()) shadowColor = default(Color);
    }
    public static void BeforeTooltipShadow(ref Color? textShadowColor)
    {
        if (RemoveTextShadow()) textShadowColor = default(Color); // non-null transparent, not default fallback
    }
    public static void BeforeTooltipShadowValue(ref Color textShadowColor)
    {
        if (RemoveTextShadow()) textShadowColor = default;
    }
    public static Color FilterTextShadowColor(Color original) => RemoveTextShadow() ? default : original;
    public static float FilterTextShadowAlpha(float original) => RemoveTextShadow() ? 0f : original;

    private static bool IsTextShadowColor(FieldInfo field) =>
        field.IsStatic && field.FieldType == typeof(Color) && field.DeclaringType == typeof(Game1)
        && (field.Name == "textShadowColor" || field.Name == "textShadowDarkerColor");

    private static bool IsSpriteShadowAlpha(FieldInfo field) =>
        field.IsStatic && field.FieldType == typeof(float) && field.DeclaringType == typeof(SpriteText)
        && field.Name == "shadowAlpha";

    // Only accept a short, straight-line path to the known text rendering call.
    // A new game version with a changed layout remains vanilla rather than guessing.
    private static bool LeadsToTextDraw(List<CodeInstruction> list, int start, bool sprite)
    {
        for (int i=start+1; i<list.Count && i<=start+40; i++)
        {
            var x=list[i];
            if (x.opcode.FlowControl is FlowControl.Branch or FlowControl.Cond_Branch or FlowControl.Return or FlowControl.Throw)
                return false;
            if (x.opcode == OpCodes.Stsfld || x.opcode == OpCodes.Stfld || x.opcode == OpCodes.Pop)
                return false;
            if (x.operand is MethodBase m &&
                (x.opcode == OpCodes.Call || x.opcode == OpCodes.Callvirt || x.opcode == OpCodes.Newobj))
            {
                if (m.DeclaringType == typeof(SpriteBatch))
                    return m.Name == (sprite ? "Draw" : "DrawString");
                if (m.DeclaringType == typeof(Color) || m.DeclaringType == typeof(Vector2))
                    continue;
                if (sprite && m.DeclaringType == typeof(SpriteText) && m.Name == "get_FontPixelZoom")
                    continue;
                return false;
            }
        }
        return false;
    }

    public static IEnumerable<CodeInstruction> TextShadowTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var input = new List<CodeInstruction>(instructions);
        var result = new List<CodeInstruction>(input.Count+8);
        int sites=0;
        bool sprite = __originalMethod.DeclaringType == typeof(SpriteText) && __originalMethod.Name == "drawString";
        for (int i=0;i<input.Count;i++)
        {
            var ins=input[i];
            result.Add(ins);
            if (ins.opcode != OpCodes.Ldsfld || ins.operand is not FieldInfo f) continue;
            bool color = !sprite && IsTextShadowColor(f);
            bool alpha = sprite && IsSpriteShadowAlpha(f);
            if ((!color && !alpha) || ins.blocks.Count != 0 || !LeadsToTextDraw(input,i,sprite)) continue;
            // Preserve original field load and all existing labels/exception regions.
            // Replace only the value on the evaluation stack; no shared state writes.
            var filter = AccessTools.Method(typeof(ModEntry),
                color ? nameof(FilterTextShadowColor) : nameof(FilterTextShadowAlpha));
            if (filter is null) throw new MissingMethodException("Text shadow value filter");
            result.Add(new CodeInstruction(OpCodes.Call, filter));
            sites++;
        }
        if (Instance is ModEntry mod) mod.textShadowSites[__originalMethod]=sites;
        return result;
    }

    private void InstallTextShadows(Harmony harmony)
    {
        var seen = new HashSet<MethodBase>();
        bool Has(MethodInfo m, string name, Type type) => m.GetParameters().Any(p => p.Name == name && p.ParameterType == type);
        bool Eligible(MethodInfo m) => !m.IsAbstract && !m.ContainsGenericParameters && m.GetMethodBody() is not null;
        void Patch(MethodInfo m, string? prefix, bool transpiler=false)
        {
            if (!seen.Add(m)) return;
            try
            {
                var pre = prefix is null ? null : new HarmonyMethod(typeof(ModEntry),prefix);
                var trans = !transpiler ? null : new HarmonyMethod(typeof(ModEntry),nameof(TextShadowTranspiler));
                harmony.Patch(m,prefix:pre,transpiler:trans);
                if (prefix is not null || textShadowSites.TryGetValue(m,out int n) && n>0)
                {
                    textShadowHooks++;
                    Monitor.Log($"[UV29] Text shadow hook {m.DeclaringType?.Name}.{m.Name}; prefix={prefix ?? "none"}; field sites={textShadowSites.GetValueOrDefault(m)}",LogLevel.Trace);
                }
                else
                {
                    // An unrecognized renderer is left untouched; remove the empty transpiler.
                    harmony.Unpatch(m,AccessTools.Method(typeof(ModEntry),nameof(TextShadowTranspiler)));
                    textShadowSkipped++;
                }
            }
            catch(Exception e)
            {
                textShadowSkipped++;
                Monitor.Log($"[UV29] Text shadow hook skipped {m.DeclaringType?.Name}.{m.Name}: {e.Message}",LogLevel.Warn);
            }
        }
        foreach (var m in typeof(Utility).GetMethods(ShadowMethods))
        {
            if (!Eligible(m)) continue;
            if (m.Name=="drawTextWithShadow" && Has(m,"shadowIntensity",typeof(float)))
                Patch(m,nameof(BeforeTextShadowIntensity));
            else if (m.Name=="drawTextWithColoredShadow" && Has(m,"shadowColor",typeof(Color)))
                Patch(m,nameof(BeforeColoredTextShadow));
            else if (m.Name=="drawTextWithColoredShadow" && Has(m,"shadowColor",typeof(Color?)))
                Patch(m,nameof(BeforeNullableColoredTextShadow));
            else if (m.Name=="drawTextWithShadow")
                Patch(m,null,true);
        }
        foreach (var m in typeof(IClickableMenu).GetMethods(ShadowMethods))
        {
            if (m.Name!="drawHoverText" || !Eligible(m)) continue;
            if (Has(m,"textShadowColor",typeof(Color?))) Patch(m,nameof(BeforeTooltipShadow),true);
            else if (Has(m,"textShadowColor",typeof(Color))) Patch(m,nameof(BeforeTooltipShadowValue),true);
            else Patch(m,null,true);
        }

        // Direct shadow draws observed in the original Android 1.6.15.3 assembly.
        // Also scan game draw methods for these exact text-only field loads; useful
        // for desktop differences. No other assemblies, textures or shadow helpers.
        var fields = new List<FieldInfo>();
        foreach (var name in new[]{"textShadowColor","textShadowDarkerColor"})
        {
            var field=AccessTools.Field(typeof(Game1),name);
            if (field is not null && IsTextShadowColor(field)) fields.Add(field);
        }
        var sf=AccessTools.Field(typeof(SpriteText),"shadowAlpha");
        if (sf is not null && IsSpriteShadowAlpha(sf)) fields.Add(sf);
        Type[] types;
        try { types=typeof(Game1).Assembly.GetTypes(); }
        catch(ReflectionTypeLoadException e) { types=e.Types.OfType<Type>().ToArray(); }
        foreach(var t in types)
        {
            if(t.ContainsGenericParameters) continue;
            MethodInfo[] methods;
            try { methods=t.GetMethods(ShadowMethods); }
            catch { continue; }
            foreach(var m in methods)
            {
                if(seen.Contains(m) || m.Name.IndexOf("draw",StringComparison.OrdinalIgnoreCase)<0) continue;
                try
                {
                    if(!Eligible(m)) continue;
                    var il=m.GetMethodBody()!.GetILAsByteArray();
                    if(il is null || !HasCandidateLoad(m,il,fields)) continue;
                    Patch(m,null,true);
                }
                catch(Exception e) { Monitor.Log($"[UV29] Shadow scan skipped {t.Name}.{m.Name}: {e.Message}",LogLevel.Trace); }
            }
        }
        Monitor.Log($"[UV29] Text shadows: disable={Config.DisableTextShadows}; hooks={textShadowHooks}; skipped={textShadowSkipped}; direct field sites={textShadowSites.Values.Sum()}. Only locale uk.",LogLevel.Info);
    }

    // Byte scan is only a cheap candidate filter, not the patch decision.
    // Harmony's parsed IL and the actual FieldInfo are checked by the transpiler.
    private static bool HasCandidateLoad(MethodInfo method,byte[] il,List<FieldInfo> fields)
    {
        if (method.Module != typeof(Game1).Module) return false;
        for(int i=0;i+4<il.Length;i++)
        {
            if(il[i]!=0x7e) continue; // ldsfld
            int token=il[i+1] | il[i+2]<<8 | il[i+3]<<16 | il[i+4]<<24;
            foreach(var field in fields)
                if(field.Module==method.Module && token==field.MetadataToken) return true;
        }
        return false;
    }

    private string TextShadowReport() => $"disable={Config.DisableTextShadows}; active={RemoveTextShadow()}; hooks={textShadowHooks}; skipped={textShadowSkipped}; field sites={textShadowSites.Values.Sum()}";
}

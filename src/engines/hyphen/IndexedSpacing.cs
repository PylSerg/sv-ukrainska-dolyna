using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley.BellsAndWhistles;

namespace UkrainianValley.Hyphenation;

public sealed partial class ModEntry
{
    private bool indexedSpacingInstalled, indexedSpacesVerified;
    private GlyphMask indexedPunctuationVerified;
    private float indexedProbeZoom = float.NaN;
    private string indexedDiagnostic = "Indexed spacing not measured yet.";
    private static Func<char,int>? nativeWidthOffset;
    [ThreadStatic] private static bool probingIndexed, probeSpaces;
    [ThreadStatic] private static GlyphMask probePunctuation;
    private static readonly (string Name,int Args)[] IndexedTargets = {
        ("getWidthOfString",2), ("getHeightOfString",2), ("getSubstringBeyondHeight",3),
        ("getIndexOfSubstringBeyondHeight",3), ("drawString",14), ("positionOfNextSpace",4)
    };

    // Only replace exact string[index] -> native offset sequences.
    // The original stack already contains string and index; no local assumptions.
    public static IEnumerable<CodeInstruction> IndexedOffsetTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var list = new List<CodeInstruction>(instructions);
        var offset = AccessTools.Method(typeof(SpriteText),"getWidthOffsetForChar",new[]{typeof(char)});
        var chars = AccessTools.PropertyGetter(typeof(string),"Chars");
        var sites = new List<int>();
        for(int i=0;i<list.Count;i++)
            if(list[i].Calls(offset)) sites.Add(i);
        if(sites.Count!=2) throw new InvalidOperationException("Expected two offsets in "+__originalMethod.Name);
        foreach(int i in sites)
            if(i==0 || !list[i-1].Calls(chars) || list[i].labels.Count!=0 ||
                list[i].blocks.Count!=0 || list[i-1].blocks.Count!=0)
                throw new InvalidOperationException("Unexpected offset call pattern in "+__originalMethod.Name);
        // First call is the entering edge (current for measure, next for draw);
        // second call is the exiting edge (previous for measure, current for draw).
        for(int n=0;n<sites.Count;n++)
        {
            int i=sites[n];
            list[i-1].opcode=OpCodes.Nop; list[i-1].operand=null;
            list[i].opcode=OpCodes.Call;
            list[i].operand=AccessTools.Method(typeof(ModEntry),n==0?nameof(IndexedLeftOffset):nameof(IndexedRightOffset));
        }
        return list;
    }

    private void InstallIndexedSpacing(Harmony harmony, MethodInfo offset)
    {
        try
        {
            nativeWidthOffset=(Func<char,int>)offset.CreateDelegate(typeof(Func<char,int>));
            var targets=new List<MethodInfo>();
            foreach(var t in IndexedTargets)
            {
                var matches=typeof(SpriteText).GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
                    .Where(x=>x.Name==t.Name&&x.GetParameters().Length==t.Args).ToArray();
                if(matches.Length!=1) throw new MissingMethodException(t.Name);
                targets.Add(matches[0]);
            }
            // Until all six patches succeed the wrappers retain alpha.27 behavior.
            foreach(var target in targets)
                harmony.Patch(target,transpiler:new HarmonyMethod(typeof(ModEntry),nameof(IndexedOffsetTranspiler)));
            indexedSpacingInstalled=true;
            Monitor.Log("Indexed SpriteText spacing: 6/6 hooks; single interior spaces and comma/period pairs.",LogLevel.Info);
        }
        catch(Exception e)
        {
            indexedSpacingInstalled=false;
            Monitor.Log("Indexed spacing unavailable; alpha.27 fallback: "+e.Message,LogLevel.Warn);
        }
    }

    public static int IndexedLeftOffset(string text,int index)=>IndexedOffset(text,index,true);
    public static int IndexedRightOffset(string text,int index)=>IndexedOffset(text,index,false);
    private static int IndexedOffset(string text,int index,bool left)
    {
        char c=text[index]; // preserve native bounds behavior
        int native=nativeWidthOffset!(c);
        if(SpriteSpacing.MaskFor(c)!=GlyphMask.None && native==0)
            native=SpriteSpacing.GlyphOffset(c,native,GlobalGlyphs());
        var mod=Instance;
        if(mod is null || !mod.indexedSpacingInstalled)
            return compactSpriteScope?SpriteSpacing.Offset(c,native,true):native;
        if(probingGlyphs) return native;
        // Fast paths: do not probe on every letter.
        if(c==' ' && SpriteSpacing.InteriorSpace(text,index))
            return SpriteSpacing.ContextOffset(text,index,native,left,GlobalSpaces(),GlyphMask.None);
        if(left && index>0 && (c==','||c=='.') && SpriteSpacing.MaskFor(text[index-1])!=GlyphMask.None)
            return SpriteSpacing.ContextOffset(text,index,native,true,false,GlobalPunctuation());
        return native;
    }

    private static bool GlobalSpaces()
    {
        if(probingGlyphs) return false;
        if(probingIndexed) return probeSpaces;
        var mod=Instance;
        if(mod is null||!mod.indexedSpacingInstalled||!mod.Config.CompactSpriteSpacing) return false;
        try { if(!mod.Active) return false; mod.VerifyIndexedSpacing(); return mod.indexedSpacesVerified; }
        catch(Exception e){mod.Failure(e);return false;}
    }

    private static GlyphMask GlobalPunctuation()
    {
        if(probingGlyphs) return GlyphMask.None;
        if(probingIndexed) return probePunctuation;
        var mod=Instance;
        if(mod is null||!mod.indexedSpacingInstalled||!mod.Config.CompactPunctuationPairs||!mod.Config.CompactUkrainianGlyphs) return GlyphMask.None;
        try { if(!mod.Active) return GlyphMask.None; mod.VerifyIndexedSpacing(); return mod.indexedPunctuationVerified & GlobalGlyphs(); }
        catch(Exception e){mod.Failure(e);return GlyphMask.None;}
    }

    private void ResetIndexedSpacing()
    {
        indexedProbeZoom=float.NaN;
        indexedSpacesVerified=false;
        indexedPunctuationVerified=GlyphMask.None;
        indexedDiagnostic="Indexed spacing not measured yet.";
    }

    private void VerifyIndexedSpacing()
    {
        float zoom=SpriteText.FontPixelZoom;
        if(!float.IsFinite(zoom)||zoom<=0||indexedProbeZoom==zoom) return;
        indexedProbeZoom=zoom;
        indexedSpacesVerified=false; indexedPunctuationVerified=GlyphMask.None;
        // Verify glyph mask separately before enabling contextual probes.
        GlyphMask glyphs=GlobalGlyphs();
        bool oldProbe=probingIndexed, oldSpace=probeSpaces;
        GlyphMask oldPunctuation=probePunctuation;
        try
        {
            probingIndexed=true; probeSpaces=false; probePunctuation=GlyphMask.None;
            int Measure(string text)=>SpriteText.getWidthOfString(text,100000);
            int baseWidth=Measure("аа"), normal=Measure("а а")-baseWidth;
            int leading=Measure(" аа"), trailing=Measure("аа "), repeated=Measure("а  а"), indented=Measure("аа^  аа");
            probeSpaces=true;
            int compact=Measure("а а")-baseWidth;
            indexedSpacesVerified=SpriteSpacing.Verified(normal,compact,zoom)
                && Measure(" аа")==leading && Measure("аа ")==trailing
                && Measure("а  а")==repeated && Measure("аа^  аа")==indented;
            probeSpaces=false;
            var report=new List<string>();
            foreach(char c in new[]{'і','І','ї','Ї'})
            {
                GlyphMask mask=SpriteSpacing.MaskFor(c);
                if((glyphs&mask)==GlyphMask.None) continue;
                probePunctuation=GlyphMask.None;
                string comma="а"+c+",а", dot="а"+c+".а", end="а"+c+",";
                int n1=Measure(comma),n2=Measure(dot),n3=Measure(end);
                int unrelated=Measure("ба,а"), spaced=Measure("а"+c+" ,а");
                probePunctuation=mask;
                int v1=Measure(comma),v2=Measure(dot),v3=Measure(end);
                bool ok=SpriteSpacing.VerifiedPair(n1,v1,zoom)&&SpriteSpacing.VerifiedPair(n2,v2,zoom)
                    &&SpriteSpacing.VerifiedPair(n3,v3,zoom)&&Measure("ба,а")==unrelated
                    &&Measure("а"+c+" ,а")==spaced;
                if(ok) indexedPunctuationVerified|=mask;
                report.Add($"{c}: comma={n1}->{v1}, dot={n2}->{v2}, terminal={n3}->{v3}, verified={ok}");
            }
            indexedDiagnostic=$"zoom={zoom}; space={normal}->{compact}px verified={indexedSpacesVerified}; punctuation: "+string.Join(" | ",report);
        }
        catch(Exception e)
        {
            indexedSpacesVerified=false; indexedPunctuationVerified=GlyphMask.None;
            indexedDiagnostic="Indexed spacing probe failed: "+e.Message;
        }
        finally { probingIndexed=oldProbe;probeSpaces=oldSpace;probePunctuation=oldPunctuation; }
    }

    private static string IndexedReport()
    {
        var mod=Instance;
        if(mod is null) return "unavailable";
        bool spaces=GlobalSpaces(); GlyphMask punctuation=GlobalPunctuation();
        return $"installed={mod.indexedSpacingInstalled}; spaces={spaces}; punctuation={punctuation}; {mod.indexedDiagnostic}";
    }
}

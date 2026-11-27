using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;
using StardewValley.Menus;

namespace UkrainianValley.LanguageBridge;

// Independent mobile adapter. Content Patcher owns the language and its assets.
public sealed class ModEntry
{
    private const string LanguageId = "UkrainianValley.Localization_Ukrainian";
    private const string RowName = "UkrainianValley.LanguageBridge.uk";
    private static ModEntry? Instance;
    private readonly ConditionalWeakTable<LanguageSelectionMenu, RowState> rows = new();
    private FieldInfo? languages, mainBox, scrollArea, scrollBar, currentIndex;
    private MethodInfo? setMax, getMax, updateSlots, highlight;
    private FieldInfo? scrolled;
    private ConstructorInfo? scrollCtor, barCtor;
    private bool installed, warned;
    private LanguagePreference preference = new();
    private bool restorePending, persistenceWarned, missingReported;
    private FieldInfo? startupPreferences, preferencesLoaded, preferencesBusy, ticksUntilLanguageLoad;
    [ThreadStatic] private static int nativeInputDepth;
    private string last = "menu not opened";
    private sealed class RowState
    {
        public readonly ClickableComponent Row;
        public readonly Texture2D Texture;
        public RowState(ClickableComponent row, Texture2D texture) { Row = row; Texture = texture; }
    }
    private sealed class Detached
    {
        public readonly List<ClickableComponent> List;
        public readonly RowState State;
        public Detached(List<ClickableComponent> list, RowState state) { List=list; State=state; }
        public void Restore() { if (!List.Contains(State.Row)) List.Add(State.Row); }
    }
    private IModHelper Helper = null!;
    private IMonitor Monitor = null!;
    public void Entry(IModHelper helper, IMonitor monitor)
    {
        Helper = helper; Monitor = monitor;
        Instance = this;
        helper.ConsoleCommands.Add("uvlang", "uvlang: report registration and saved choice; uvlang uk: select on title screen; uvlang forget: disable auto-restore.", Command);
        try
        {
            // The desktop menu already understands Data/AdditionalLanguages; do not patch it.
            var t = typeof(LanguageSelectionMenu);
            languages = AccessTools.Field(t,"languages");
            mainBox = AccessTools.Field(t,"mainBox");
            scrollArea = AccessTools.Field(t,"scrollArea");
            scrollBar = AccessTools.Field(t,"newScrollbar");
            currentIndex = AccessTools.Field(t,"currentItemIndex");
            if (mainBox is null || scrollArea is null) { Monitor.Log("Native desktop language menu; no mobile patches installed.", LogLevel.Info); return; }
            if (languages?.FieldType != typeof(List<ClickableComponent>) || mainBox.FieldType != typeof(Rectangle) || scrollBar is null || currentIndex is null)
                throw new InvalidOperationException("Unsupported mobile language menu fields.");
            var sb = scrollArea.FieldType; var bar = scrollBar.FieldType;
            setMax = AccessTools.Method(sb,"setMaxYOffset",new[]{typeof(int)});
            getMax = AccessTools.Method(sb,"getMaxYOffset",Type.EmptyTypes);
            scrolled = AccessTools.Field(sb,"havePanelScrolled");
            updateSlots = AccessTools.Method(t,"updateSlots",Type.EmptyTypes);
            highlight = AccessTools.Method(t,"highlightLanguage",new[]{typeof(int)});
            scrollCtor = sb.GetConstructor(new[]{typeof(int),typeof(int),typeof(int),typeof(int),typeof(int),typeof(Rectangle),bar});
            barCtor = bar.GetConstructor(new[]{typeof(int),typeof(int),typeof(int),typeof(int),typeof(int),typeof(int),typeof(bool)});
            var setup = AccessTools.Method(t,"SetupButtons",Type.EmptyTypes);
            var draw = AccessTools.Method(t,"draw",new[]{typeof(SpriteBatch)});
            var release = AccessTools.Method(t,"releaseLeftClick",new[]{typeof(int),typeof(int)});
            var gamepad = AccessTools.Method(t,"receiveGamePadButton",new[]{typeof(Buttons)});
            var languageSetter = AccessTools.PropertySetter(typeof(LocalizedContentManager), "CurrentLanguageCode");
            if (setMax is null || getMax is null || scrolled is null || updateSlots is null || highlight is null || scrollCtor is null || barCtor is null || setup is null || draw is null || release is null || gamepad is null)
                throw new InvalidOperationException("Unsupported mobile language menu methods.");
            var h = new Harmony("UkrainianValley.LanguageBridge");
            HarmonyMethod P(string n) => new HarmonyMethod(typeof(ModEntry),n);
            try
            {
                h.Patch(setup,postfix:P(nameof(AfterSetup)));
                h.Patch(draw,prefix:P(nameof(BeforeDraw)),postfix:P(nameof(AfterDraw)),finalizer:P(nameof(Restore)));
                h.Patch(release,prefix:P(nameof(BeforeRelease)),finalizer:P(nameof(AfterRelease)));
                h.Patch(gamepad,prefix:P(nameof(BeforeGamepad)),finalizer:P(nameof(AfterGamepad)));
                if(languageSetter is null) throw new MissingMethodException("CurrentLanguageCode setter");
                h.Patch(languageSetter,postfix:P(nameof(AfterLanguageSet)));
                installed = true;
            }
            catch { h.UnpatchAll("UkrainianValley.LanguageBridge"); throw; }
            Monitor.Log("Independent Android language menu bridge installed. No typography patches.",LogLevel.Info);
            SetupPersistence();
        }
        catch(Exception e){ Failure(e); }
    }
    private void SetupPersistence()
    {
        try
        {
            preference = Helper.ReadConfig<LanguagePreference>();
            startupPreferences = AccessTools.Field(typeof(TitleMenu), "startupPreferences");
            preferencesLoaded = AccessTools.Field(typeof(StartupPreferences), "isLoaded");
            preferencesBusy = AccessTools.Field(typeof(StartupPreferences), "_isBusy");
            ticksUntilLanguageLoad = AccessTools.Field(typeof(TitleMenu), "ticksUntilLanguageLoad");
            restorePending = preference.RememberUkrainian;
            if(startupPreferences is null || preferencesLoaded is null || preferencesBusy is null || ticksUntilLanguageLoad is null)
            {
                restorePending=false;
                Monitor.Log("Language auto-restore disabled: unsupported startup preference fields.", LogLevel.Warn);
                return;
            }
            Helper.Events.GameLoop.UpdateTicked += RestoreOnTitle;
            Monitor.Log($"Language preference: remember Ukrainian={preference.RememberUkrainian}; restore pending={restorePending}.",LogLevel.Info);
        }
        catch(Exception e){ PersistenceFailure(e); }
    }
    private void PersistenceFailure(Exception e)
    {
        if(persistenceWarned)return;
        persistenceWarned=true;
        Monitor.Log("Language preference error: "+e.GetBaseException().Message,LogLevel.Warn);
    }
    private void Remember(bool remember)
    {
        restorePending=false;
        if(preference.RememberUkrainian==remember)return;
        preference.RememberUkrainian=remember;
        try
        {
            Helper.WriteConfig(preference);
            Monitor.Log("Language preference saved: remember Ukrainian="+remember+".",LogLevel.Info);
        }
        catch(Exception e){PersistenceFailure(e);}
    }
    private void RestoreOnTitle(object? sender,UpdateTickedEventArgs e)
    {
        if(!restorePending || !e.IsMultipleOf(15))return;
        try
        {
            if(Context.IsWorldReady || Game1.activeClickableMenu is not TitleMenu title || TitleMenu.subMenu is not null)return;
            var prefs=startupPreferences?.GetValue(title);
            if(prefs is null || preferencesLoaded?.GetValue(prefs) is not true || preferencesBusy?.GetValue(prefs) is not false || ticksUntilLanguageLoad?.GetValue(null) is not int ticks || ticks>=0)return;
            var language=LocalizedContentManager.CurrentLanguageCode;
            string? current=LocalizedContentManager.CurrentModLanguage?.Id;
            var decision=LanguageRestorePolicy.Decide(restorePending,true,language==LocalizedContentManager.LanguageCode.mod,current==LanguageId);
            if(decision==RestoreDecision.AlreadySelected){restorePending=false;Monitor.Log("Language preference restored by game: uk.",LogLevel.Info);return;}
            if(decision==RestoreDecision.OtherCustom){restorePending=false;Monitor.Log("Language restore skipped: another custom language is active.",LogLevel.Info);return;}
            if(decision!=RestoreDecision.TryRestore)return;
            if(FindLanguage() is null)
            {
                if(!missingReported){missingReported=true;Monitor.Log("Language restore waiting for unique uk registration.",LogLevel.Info);}
                return;
            }
            if(Select()) Monitor.Log("Language preference restored: uk.",LogLevel.Info);
            else {restorePending=false;Monitor.Log("Language restore failed; choose Ukrainian manually.",LogLevel.Warn);}
        }
        catch(Exception ex){restorePending=false;PersistenceFailure(ex);}
    }
    // Native language selection is scoped to the actual menu input. Startup fallback
    // and unrelated language changes cannot erase our saved choice.
    private static void AfterLanguageSet(LocalizedContentManager.LanguageCode __0)
    {
        var m=Instance;
        if(m is not null && LanguageRestorePolicy.ClearOnNativeChoice(nativeInputDepth>0,__0==LocalizedContentManager.LanguageCode.mod))m.Remember(false);
    }
    private void Failure(Exception e) { last=e.GetBaseException().Message; if (!warned) { warned=true; Monitor.Log("Language bridge skipped: "+last,LogLevel.Warn); } }
    private ModLanguage? FindLanguage()
    {
        var all = DataLoader.AdditionalLanguages(Game1.content);
        ModLanguage? match = null;
        if (all is null) return null;
        foreach(var item in all)
        {
            if (item is null || !string.Equals(item.LanguageCode,"uk",StringComparison.OrdinalIgnoreCase)) continue;
            if (match is not null || item.Id != LanguageId) { last="conflicting uk registrations"; return null; }
            match=item;
        }
        return match;
    }
    private bool Select()
    {
        try
        {
            var lang=FindLanguage();
            if (lang is null) { Monitor.Log("Ukrainian language not uniquely registered by Content Patcher.",LogLevel.Warn); return false; }
            // Never force a built-in language or change a saved game.
            if (Context.IsWorldReady) return false;
            if (LocalizedContentManager.CurrentLanguageCode==LocalizedContentManager.LanguageCode.mod && LocalizedContentManager.CurrentModLanguage?.Id != lang.Id)
            {
                // Switching custom to custom would not fire the native enum-change event on this build.
                // Use the built-in menu to select a built-in language first, rather than changing it implicitly.
                Monitor.Log("Select a built-in language before switching from another custom language.",LogLevel.Warn); return false;
            }
            if (LocalizedContentManager.CurrentModLanguage?.Id != lang.Id) LocalizedContentManager.SetModLanguage(lang);
            last="selected "+lang.Id+"; locale="+Helper.GameContent.CurrentLocale;
            Monitor.Log(last,LogLevel.Info);
            bool success=LocalizedContentManager.CurrentLanguageCode==LocalizedContentManager.LanguageCode.mod && LocalizedContentManager.CurrentModLanguage?.Id==lang.Id;
            if(success)Remember(true);
            return success;
        }
        catch(Exception e){ Failure(e); return false; }
    }
    private void Command(string cmd,string[] args)
    {
        try
        {
            if(args.Length==1 && args[0]=="forget") { Remember(false); return; }
            if (args.Length==1 && args[0]=="uk") { if (!Select()) Monitor.Log("Selection not applied.",LogLevel.Warn); return; }
            var lang=FindLanguage();
            Monitor.Log($"mobile hooks={installed}; registered={lang is not null}; id={lang?.Id ?? "none"}; locale={Helper.GameContent.CurrentLocale}; current={LocalizedContentManager.CurrentModLanguage?.Id ?? "built-in"}; last={last}; remember={preference.RememberUkrainian}; restore pending={restorePending}",LogLevel.Info);
        }
        catch(Exception e){Failure(e);}
    }
    private static void AfterSetup(LanguageSelectionMenu __instance)
    {
        var mod=Instance; if(mod is null || !mod.installed) return;
        try { mod.AddRow(__instance); } catch(Exception e){mod.Failure(e);}
    }
    private void AddRow(LanguageSelectionMenu menu)
    {
        rows.Remove(menu);
        if(languages!.GetValue(menu) is not List<ClickableComponent> list || list.Count!=12) { last="unexpected native row count; untouched"; return; }
        var lang=FindLanguage(); if(lang is null){ last="uk registration missing or ambiguous"; return; }
        var texture=Helper.GameContent.Load<Texture2D>(lang.ButtonTexture);
        if(texture.Width!=174 || texture.Height!=78){last="invalid language button texture";return;}
        var box=(Rectangle)mainBox!.GetValue(menu)!;
        var first=list[0].bounds;
        var rowBounds=list[^1].bounds; rowBounds.Y+=rowBounds.Height;
        if(first.Width<=0 || first.Height<=0 || box.Height<=32 || rowBounds.Height!=first.Height) {last="unsupported menu geometry";return;}
        var row=new ClickableComponent(rowBounds,RowName,null);
        var state=new RowState(row,texture);
        var scroll=scrollArea!.GetValue(menu);
        int overflow=Math.Max(1,13*first.Height-(box.Height-32));
        if(scroll is null)
        {
            // Tall displays had no scrolling for twelve rows; make a native scrollbox for thirteen.
            // Preserve the original panel and row coordinates rather than replacing the menu.
            var bar=barCtor!.Invoke(new object[]{box.X+first.Width,box.Y+16,24,box.Height-36,0,32,false});
            scroll=scrollCtor!.Invoke(new object[]{box.X,box.Y,first.Width,box.Height,overflow,new Rectangle(box.X+16,box.Y+16,first.Width,box.Height-32),bar});
            scrollBar!.SetValue(menu,bar); scrollArea.SetValue(menu,scroll);
        }
        else
        {
            int old=(int)getMax!.Invoke(scroll,null)!;
            setMax!.Invoke(scroll,new object[]{Math.Max(old,overflow)});
        }
        list.Add(row); rows.Add(menu,state);
        updateSlots!.Invoke(menu,null);
        if(LocalizedContentManager.CurrentModLanguage?.Id==LanguageId)
        {
            currentIndex!.SetValue(menu,list.Count-1);
            highlight!.Invoke(menu,new object[]{list.Count-1});
        }
        last="Ukrainian row added (13 languages)";
    }
    private Detached? Detach(LanguageSelectionMenu menu)
    {
        if(!rows.TryGetValue(menu,out var state) || languages!.GetValue(menu) is not List<ClickableComponent> list || list.Count==0 || !ReferenceEquals(list[^1],state.Row))return null;
        list.RemoveAt(list.Count-1); return new Detached(list,state);
    }
    private Rectangle Visible(LanguageSelectionMenu menu,Rectangle row)
    {
        var box=(Rectangle)mainBox!.GetValue(menu)!;
        return Rectangle.Intersect(row,new Rectangle(box.X+16,box.Y+16,row.Width,Math.Max(0,box.Height-32)));
    }
    private static void BeforeDraw(LanguageSelectionMenu __instance,out Detached? __state)
    {
        __state=null; var m=Instance; if(m is null)return;
        try{__state=m.Detach(__instance);}catch(Exception e){m.Failure(e);}
    }
    private static void AfterDraw(LanguageSelectionMenu __instance,SpriteBatch __0,Detached? __state)
    {
        if(__state is null)return; __state.Restore(); var m=Instance;if(m is null)return;
        try
        {
            Rectangle r=__state.State.Row.bounds, v=m.Visible(__instance,r);
            if(v.Width<=0||v.Height<=0)return;
            bool selected=__state.State.Row.label is not null || LocalizedContentManager.CurrentModLanguage?.Id==LanguageId;
            // Draw only the visible part of the custom button after the game's clip scope ends.
            // Both source states are 174×39; no custom font or copied menu texture.
            int sx=(v.X-r.X)*174/r.Width, sy=(v.Y-r.Y)*39/r.Height;
            int ex=(int)Math.Ceiling((v.Right-r.X)*174.0/r.Width), ey=(int)Math.Ceiling((v.Bottom-r.Y)*39.0/r.Height);
            Rectangle source=new(sx,(selected?39:0)+sy,Math.Min(174,ex)-sx,Math.Min(39,ey)-sy);
            if(source.Width>0 && source.Height>0) __0.Draw(__state.State.Texture,v,source,Color.White);
        }
        catch(Exception e){m.Failure(e);}
    }
    private static Exception? Restore(Exception? __exception,Detached? __state){__state?.Restore();return __exception;}
    private static bool BeforeRelease(LanguageSelectionMenu __instance,int __0,int __1,out Detached? __state)
    {
        nativeInputDepth++;
        __state=null; var m=Instance;if(m is null)return true;
        try
        {
            if(!m.rows.TryGetValue(__instance,out var state))return true;
            var r=state.Row.bounds; var visible=m.Visible(__instance,r);
            if(visible.Contains(__0,__1))
            {
                var scroll=m.scrollArea!.GetValue(__instance);
                if(scroll is null || m.scrolled!.GetValue(scroll) is false)
                {
                    if(m.Select()) { __instance.exitThisMenu(true); return false; }
                    __state=m.Detach(__instance); return true;
                }
            }
            // Prevent the native unknown-language fallback from interpreting our row as English.
            __state=m.Detach(__instance); return true;
        }
        catch(Exception e){m.Failure(e);return false;}
    }
    private static Exception? AfterRelease(Exception? __exception,Detached? __state)
    {
        try{__state?.Restore();return __exception;}finally{nativeInputDepth=Math.Max(0,nativeInputDepth-1);}
    }
    private static Exception? AfterGamepad(Exception? __exception)
    {
        nativeInputDepth=Math.Max(0,nativeInputDepth-1);return __exception;
    }
    private static bool BeforeGamepad(LanguageSelectionMenu __instance,Buttons __0)
    {
        nativeInputDepth++;
        var m=Instance;if(m is null || __0!=Buttons.A)return true;
        try
        {
            if(!m.rows.TryGetValue(__instance,out var state) || m.languages!.GetValue(__instance) is not List<ClickableComponent> list || m.currentIndex!.GetValue(__instance) is not int i || i<0 || i>=list.Count || !ReferenceEquals(list[i],state.Row)) return true;
            if(m.Select()) __instance.exitThisMenu(true); return false;
        }
        catch(Exception e){m.Failure(e);return false;}
    }
}

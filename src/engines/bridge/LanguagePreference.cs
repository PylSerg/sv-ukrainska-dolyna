namespace UkrainianValley.LanguageBridge;
public sealed class LanguagePreference
{
    public bool RememberUkrainian {get;set;} = false;
}
public enum RestoreDecision { Wait, AlreadySelected, OtherCustom, TryRestore }
public static class LanguageRestorePolicy
{
    public static RestoreDecision Decide(bool pending,bool titleReady,bool custom,bool ours)
        => !pending || !titleReady ? RestoreDecision.Wait : custom ? (ours ? RestoreDecision.AlreadySelected : RestoreDecision.OtherCustom) : RestoreDecision.TryRestore;
    public static bool ClearOnNativeChoice(bool menuInput,bool custom) => menuInput && !custom;
}

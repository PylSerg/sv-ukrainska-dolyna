using System;
using UkrainianValley.LanguageBridge;
class P
{
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;Console.WriteLine("PASS: "+name);}
    static void Main(){
        Check(!new LanguagePreference().RememberUkrainian,"new install does not force Ukrainian");
        Check(LanguageRestorePolicy.Decide(false,true,false,false)==RestoreDecision.Wait,"no saved choice");
        Check(LanguageRestorePolicy.Decide(true,false,false,false)==RestoreDecision.Wait,"startup not ready");
        Check(LanguageRestorePolicy.Decide(true,true,false,false)==RestoreDecision.TryRestore,"saved Ukrainian and built-in language");
        Check(LanguageRestorePolicy.Decide(true,true,true,true)==RestoreDecision.AlreadySelected,"native restoration already successful");
        Check(LanguageRestorePolicy.Decide(true,true,true,false)==RestoreDecision.OtherCustom,"another custom language is respected");
        Check(!LanguageRestorePolicy.ClearOnNativeChoice(false,false),"startup fallback does not erase preference");
        Check(LanguageRestorePolicy.ClearOnNativeChoice(true,false),"explicit built-in selection clears preference");
        Check(!LanguageRestorePolicy.ClearOnNativeChoice(true,true),"custom selection does not clear preference");
        Console.WriteLine($"{count}/{count} persistence policy checks passed.");
    }
}

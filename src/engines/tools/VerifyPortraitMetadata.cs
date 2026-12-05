using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Verify {
 static void Check(bool ok,string label) { if(!ok) throw new Exception(label); Console.WriteLine("PASS: "+label); }
 static string Sig(MethodReference m)=>m.ReturnType.FullName+"("+string.Join(",",m.Parameters.Select(p=>p.ParameterType.FullName))+")";
 static void Main(string[] args) {
 using var game=AssemblyDefinition.ReadAssembly(args[0]); using var mod=AssemblyDefinition.ReadAssembly(args[1]);
 var d=game.MainModule.GetType("StardewValley.Menus.DialogueBox");
 var st=game.MainModule.GetType("StardewValley.BellsAndWhistles.SpriteText");
 var me=mod.MainModule.GetType("UkrainianValley.Hyphenation.ModEntry");
 var portrait=d.Methods.Single(m=>m.Name=="drawPortrait"&&m.Parameters.Count==1);
 var calls=portrait.Body.Instructions.Where(i=>i.OpCode==OpCodes.Call&&i.Operand is MethodReference m&&m.Name=="drawStringHorizontallyCenteredAt"&&m.DeclaringType.FullName==st.FullName).ToArray();
 Check(calls.Length==1,"exactly one native portrait-name call");
 var call=(MethodReference)calls[0].Operand; var wrapper=me.Methods.Single(m=>m.Name=="DrawCenteredPortraitName");
 Check(Sig(call)==Sig(wrapper)&&wrapper.IsStatic&&!call.HasThis,"wrapper signature matches native call");
 var centered=st.Methods.Single(m=>m.Name==call.Name&&Sig(m)==Sig(call));
 var c=centered.Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>().Select(m=>m.Name).ToArray();
 Check(c.Contains("getWidthOfString")&&c.Contains("drawString"),"centering helper measures and draws");
 Check(me.Methods.Any(m=>m.Name=="PatchPortraitNameCall")&&me.Methods.Any(m=>m.Name=="AfterWidthOffset"),"portrait transpiler and offset hook present");
 Check(wrapper.Body.ExceptionHandlers.Any(h=>h.HandlerType==ExceptionHandlerType.Finally),"wrapper restores scope in finally");
 Check(me.Fields.Any(f=>f.Name=="compactPortraitName")&&me.Fields.Any(f=>f.Name=="portraitHookInstalled"),"portrait state and hook diagnostics present");
 Console.WriteLine("Game: "+game.Name.FullName+"; payload: "+mod.Name.FullName);
 }
}
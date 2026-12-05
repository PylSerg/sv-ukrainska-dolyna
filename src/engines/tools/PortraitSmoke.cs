using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using HarmonyLib;
using StardewValley;
using StardewValley.Menus;
using StardewValley.BellsAndWhistles;
using Microsoft.Xna.Framework.Graphics;

class P {
 static void Check(bool b,string label) { if(!b) throw new Exception(label); Console.WriteLine("PASS: "+label); }
 static void Main(string[] args) {
 var asm=AssemblyLoadContext.Default.LoadFromAssemblyPath(args[0]);
 var mod=asm.GetType("UkrainianValley.Hyphenation.ModEntry",true)!;
 var transpiler=mod.GetMethod("PatchPortraitNameCall")!;
 var wrapper=mod.GetMethod("DrawCenteredPortraitName")!;
 var target=AccessTools.Method(typeof(SpriteText),"drawStringHorizontallyCenteredAt",Array.ConvertAll(wrapper.GetParameters(),x=>x.ParameterType));
 var portrait=AccessTools.Method(typeof(DialogueBox),"drawPortrait",new[]{typeof(SpriteBatch)});
 Check(target!=null && portrait!=null,"native signatures resolved");
 var seq=new List<CodeInstruction>{new(OpCodes.Nop),new(OpCodes.Call,target),new(OpCodes.Ret)};
 var replaced=new List<CodeInstruction>((IEnumerable<CodeInstruction>)transpiler.Invoke(null,new object[]{seq})!);
 Check(replaced.Count==3 && Equals(replaced[1].operand,wrapper) && replaced[0].opcode==OpCodes.Nop && replaced[2].opcode==OpCodes.Ret,"exact single call replaced");
 foreach(int count in new[]{0,2}) {
 var bad=new List<CodeInstruction>();for(int i=0;i<count;i++)bad.Add(new(OpCodes.Call,target));
 bool rejected=false;try {transpiler.Invoke(null,new object[]{bad});} catch(TargetInvocationException e) {rejected=e.InnerException is InvalidOperationException;}
 Check(rejected,"reject unexpected call count "+count);
 }
 var harmony=new Harmony("ukrainianvalley.alpha24.smoke");
 try {
 harmony.Patch(portrait,transpiler:new HarmonyMethod(transpiler));
 Check(System.Linq.Enumerable.Contains(Harmony.GetPatchInfo(portrait)!.Owners,harmony.Id),"Harmony installed actual drawPortrait transpiler");
 } finally { harmony.UnpatchAll(harmony.Id); }
 }
}
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class VerifyIndexedSpacingMetadata
{
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS: "+msg);}
 static bool Calls(Instruction i,string n)=>i.Operand is MethodReference r&&r.Name==n;
 static void Main(string[] args){
 using var g=AssemblyDefinition.ReadAssembly(args[0]);using var mod=AssemblyDefinition.ReadAssembly(args[1]);
 var t=g.MainModule.GetType("StardewValley.BellsAndWhistles.SpriteText");
 var methods=t.Methods.Where(m=>m.HasBody&&m.Body.Instructions.Any(i=>Calls(i,"getWidthOffsetForChar"))).ToArray();
 var expected=new[]{"getWidthOfString","getHeightOfString","getSubstringBeyondHeight","getIndexOfSubstringBeyondHeight","drawString","positionOfNextSpace"};
 Check(methods.Length==6&&expected.All(n=>methods.Count(m=>m.Name==n)==1),"complete set of native SpriteText offset consumers");
 foreach(var m in methods){
 var calls=m.Body.Instructions.Where(i=>Calls(i,"getWidthOffsetForChar")).ToArray();
 Check(calls.Length==2&&calls.All(i=>Calls(i.Previous,"get_Chars")&&((MethodReference)i.Previous.Operand).DeclaringType.FullName=="System.String"),m.Name+": two exact string[index] offset calls");
 Check(!m.Body.Instructions.Any(i=>calls.Any(c=>i.Operand==c || i.Operand is Instruction[] arr&&arr.Contains(c))),m.Name+": no branch directly to replaced call");
 Check(!m.Body.ExceptionHandlers.Any(h=>calls.Any(c=>new[]{h.TryStart,h.TryEnd,h.HandlerStart,h.HandlerEnd,h.FilterStart}.Contains(c)||new[]{h.TryStart,h.TryEnd,h.HandlerStart,h.HandlerEnd,h.FilterStart}.Contains(c.Previous))),m.Name+": no exception boundary on replaced instructions");
 }
 var me=mod.MainModule.GetType("UkrainianValley.Hyphenation.ModEntry");
 Check(me.Methods.Any(m=>m.Name=="IndexedOffsetTranspiler"),"compiled indexed transpiler");
 Check(me.Methods.Count(m=>(m.Name=="IndexedLeftOffset"||m.Name=="IndexedRightOffset")&&m.IsStatic&&m.ReturnType.FullName=="System.Int32"&&m.Parameters.Count==2&&m.Parameters[0].ParameterType.FullName=="System.String"&&m.Parameters[1].ParameterType.FullName=="System.Int32")==2,"stack-compatible left/right wrappers");
 Check(me.Methods.Single(m=>m.Name=="VerifyIndexedSpacing").Body.ExceptionHandlers.Any(h=>h.HandlerType==ExceptionHandlerType.Finally),"probe flags restored in finally");
 Console.WriteLine("Game: "+g.Name.FullName);
 }
}
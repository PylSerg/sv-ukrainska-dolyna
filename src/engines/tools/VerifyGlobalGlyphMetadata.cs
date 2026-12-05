using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class VerifyGlobalGlyphMetadata {
 static void Check(bool ok,string label) {if(!ok) throw new Exception(label);Console.WriteLine("PASS: "+label);}
 static int Calls(MethodDefinition m,string name)=>m.HasBody?m.Body.Instructions.Count(i=>i.Operand is MethodReference r&&r.Name==name):0;
 static void Main(string[] args){
 using var game=AssemblyDefinition.ReadAssembly(args[0]);using var mod=AssemblyDefinition.ReadAssembly(args[1]);
 var st=game.MainModule.GetType("StardewValley.BellsAndWhistles.SpriteText");
 var me=mod.MainModule.GetType("UkrainianValley.Hyphenation.ModEntry");
 var offset=st.Methods.Single(m=>m.Name=="getWidthOffsetForChar"&&m.Parameters.Count==1);
 Check(offset.IsStatic&&offset.ReturnType.FullName=="System.Int32"&&offset.Parameters[0].ParameterType.FullName=="System.Char","native glyph offset signature");
 var width=st.Methods.Single(m=>m.Name=="getWidthOfString"&&m.Parameters.Count==2);
 var draw=st.Methods.Single(m=>m.Name=="drawString"&&m.Parameters.Count==14);
 Check(Calls(width,offset.Name)>=2,"native width reads current and neighboring glyph offsets");
 Check(Calls(draw,offset.Name)>=2,"native draw reads current and neighboring glyph offsets");
 var centered=st.Methods.Where(m=>m.Name=="drawStringHorizontallyCenteredAt").ToArray();
 Check(centered.Any(m=>Calls(m,"getWidthOfString")>0&&Calls(m,"drawString")>0),"native centered text measures and draws");
 Check(Calls(me.Methods.Single(m=>m.Name=="AfterWidthOffset"),"GlobalGlyphs")==1,"global offset dispatch");
 Check(me.Methods.All(m=>m.Name!="PatchPortraitNameCall"),"no portrait-specific transpiler");
 var probe=me.Methods.Single(m=>m.Name=="VerifyGlyphSpacing");
 Check(probe.Body.ExceptionHandlers.Any(h=>h.HandlerType==ExceptionHandlerType.Finally),"probe state restored in finally");
 Check(Calls(me.Methods.Single(m=>m.Name=="GlobalGlyphs"),"VerifyGlyphSpacing")==1,"global verified mask");
 Console.WriteLine("Game: "+game.Name.FullName+"; payload: "+mod.Name.FullName);
 foreach(var method in st.Methods.Where(m=>m.Name=="positionOfNextSpace"||m.Name=="getHeightOfString")) Console.WriteLine("INFO: "+method.Name+" offset calls="+Calls(method,offset.Name)+"; next-space calls="+Calls(method,"positionOfNextSpace"));
 }
}
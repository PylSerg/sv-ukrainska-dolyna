using System;
using Mono.Cecil;
class P
{
    static void Main(string[] args)
    {
        foreach (string file in args)
        {
            using var a = AssemblyDefinition.ReadAssembly(file, new ReaderParameters { InMemory=true });
            foreach(var r in a.MainModule.AssemblyReferences)
                if(r.Name=="StardewModdingAPI") r.Version=new Version(4,0,0,0);
            a.Write(file);
            Console.WriteLine(a.Name.Name+": SMAPI reference floor 4.0.0.0");
        }
    }
}

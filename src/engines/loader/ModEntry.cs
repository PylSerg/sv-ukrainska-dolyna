using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using StardewModdingAPI;
namespace UkrainianValley.Universal;
public sealed class ModEntry : Mod
{
    private object? implementation;
    public override void Entry(IModHelper helper)
    {
        try
        {
            Assembly? game = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var name = a.GetName().Name;
                if (name != "Stardew Valley" && name != "StardewValley") continue;
                if (game is not null) throw new InvalidOperationException("Ambiguous game assembly identity.");
                game = a;
            }
            if (game is null) throw new InvalidOperationException("No supported game assembly loaded.");
            bool mobile = game.GetName().Name == "StardewValley";
#if BRIDGE
            const string module = "LanguageBridge";
            if (!mobile)
            {
                Monitor.Log("Universal Language Bridge: desktop detected; native language selector retained.", LogLevel.Info);
                return;
            }
#else
            const string module = "Hyphenation";
#endif
            string variant = mobile ? "Android" : "Desktop";
            string path = Path.GetFullPath(Path.Combine(helper.DirectoryPath, "platform", "UkrainianValley." + module + "." + variant + ".dll"));
            if (!File.Exists(path)) throw new FileNotFoundException("Missing platform implementation", path);
            var context = AssemblyLoadContext.GetLoadContext(game) ?? throw new InvalidOperationException("Game assembly load context unavailable.");
            var library = context.LoadFromAssemblyPath(path);
            var type = library.GetType("UkrainianValley." + module + ".ModEntry", true)!;
            var entry = type.GetMethod("Entry", new[] { typeof(IModHelper), typeof(IMonitor) }) ?? throw new MissingMethodException(type.FullName, "Entry");
            implementation = Activator.CreateInstance(type) ?? throw new InvalidOperationException("Platform implementation unavailable.");
            Monitor.Log("Universal " + module + ": " + variant + "; game=" + game.GetName().FullName, LogLevel.Info);
            entry.Invoke(implementation, new object[] { helper, Monitor });
        }
        catch (Exception e)
        {
            Monitor.Log("Universal adapter initialization failed: " + e.GetBaseException(), LogLevel.Error);
        }
    }
}

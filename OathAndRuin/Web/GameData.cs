using System.Reflection;

namespace OathAndRuin.Web;

// Loads the creature and Action Card definitions. The JSON files are built into the app (see the .csproj),
// so they're read from the app itself instead of from a folder like the console app does.
public static class GameData
{
    private static List<CreatureDefinition>? creatures;
    private static List<ActionCardDefinition>? actionCards;

    // Every creature, loaded the first time it's asked for
    public static List<CreatureDefinition> Creatures => creatures ??= CreatureLibrary.LoadFromJson(ReadFiles("Creatures/"));

    // Every Action Card, loaded the first time it's asked for
    public static List<ActionCardDefinition> ActionCards => actionCards ??= ActionCardLibrary.LoadFromJson(ReadFiles("ActionCards/"));

    // The built-in files whose names start with the prefix (file name -> JSON text)
    private static Dictionary<string, string> ReadFiles(string prefix)
    {
        Assembly assembly = typeof(GameData).Assembly;
        Dictionary<string, string> jsonByFileName = new();

        foreach (string resourceName in assembly.GetManifestResourceNames().Where(name => name.StartsWith(prefix)))
        {
            using Stream stream = assembly.GetManifestResourceStream(resourceName)!;
            using StreamReader reader = new(stream);
            jsonByFileName[resourceName.Substring(prefix.Length)] = reader.ReadToEnd();
        }

        return jsonByFileName;
    }
}

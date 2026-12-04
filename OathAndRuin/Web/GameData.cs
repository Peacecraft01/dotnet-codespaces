using System.Reflection;

namespace OathAndRuin.Web;

// Loads the creature definitions. The JSON files are built into the app (see the .csproj),
// so they're read from the app itself instead of from a folder like the console app does.
public static class GameData
{
    private const string Prefix = "Creatures/";
    private static List<CreatureDefinition>? creatures;

    // Every creature, loaded the first time it's asked for
    public static List<CreatureDefinition> Creatures => creatures ??= Load();

    private static List<CreatureDefinition> Load()
    {
        Assembly assembly = typeof(GameData).Assembly;
        Dictionary<string, string> jsonByFileName = new();

        foreach (string resourceName in assembly.GetManifestResourceNames().Where(name => name.StartsWith(Prefix)))
        {
            using Stream stream = assembly.GetManifestResourceStream(resourceName)!;
            using StreamReader reader = new(stream);
            jsonByFileName[resourceName.Substring(Prefix.Length)] = reader.ReadToEnd();
        }

        return CreatureLibrary.LoadFromJson(jsonByFileName);
    }
}

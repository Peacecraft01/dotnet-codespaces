using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Loads the Action Cards, like CreatureLibrary does for creatures
public static class ActionCardLibrary
{
    // Loads every Action Card JSON in the Data/ActionCards folder next to the program.
    // (Used by the console app. A web page or Unity reads the files its own way and calls LoadFromJson.)
    public static List<ActionCardDefinition> LoadAll()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Data", "ActionCards");

        Dictionary<string, string> jsonByFileName = new();
        foreach (string path in Directory.GetFiles(folder, "*.json"))
            jsonByFileName[Path.GetFileName(path)] = File.ReadAllText(path);

        return LoadFromJson(jsonByFileName);
    }

    // Loads every Action Card from already-read JSON text (file name -> JSON),
    // and checks that no two cards share a Name.
    public static List<ActionCardDefinition> LoadFromJson(Dictionary<string, string> jsonByFileName)
    {
        List<ActionCardDefinition> cards = jsonByFileName
            .OrderBy(file => file.Key)
            .Select(file => Parse(file.Value, file.Key))
            .ToList();

        string? duplicate = cards.GroupBy(card => card.Name).FirstOrDefault(group => group.Count() > 1)?.Key;
        if (duplicate != null)
            throw new InvalidOperationException($"Two Action Card files use the name '{duplicate}'.");

        return cards;
    }

    // Turns one Action Card's JSON text into an ActionCardDefinition.
    // fileName is only used to say which file is broken in error messages.
    public static ActionCardDefinition Parse(string json, string fileName)
    {
        ActionCardDefinition card = GameJson.Deserialize<ActionCardDefinition>(json, "Action Card file " + fileName);
        card.Validate();
        return card;
    }
}

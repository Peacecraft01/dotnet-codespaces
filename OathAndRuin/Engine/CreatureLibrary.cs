using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

public static class CreatureLibrary
{
    // Every loaded creature by Name, filled by LoadAll (used to look up created cards like "Turret")
    private static Dictionary<string, CreatureDefinition>? creaturesByName = null;

    // Loads every creature JSON in the Data/Creatures folder next to the program.
    // (Used by the console app. A web page or Unity reads the files its own way and calls LoadFromJson.)
    public static List<CreatureDefinition> LoadAll()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Data", "Creatures");

        Dictionary<string, string> jsonByFileName = new();
        foreach (string path in Directory.GetFiles(folder, "*.json"))
            jsonByFileName[Path.GetFileName(path)] = File.ReadAllText(path);

        return LoadFromJson(jsonByFileName);
    }

    // Loads every creature from already-read JSON text (file name -> JSON), and checks that
    // no two creatures share a Name and that every CreateCard action names a creature that exists.
    public static List<CreatureDefinition> LoadFromJson(Dictionary<string, string> jsonByFileName)
    {
        List<CreatureDefinition> creatures = jsonByFileName
            .OrderBy(file => file.Key)
            .Select(file => Parse(file.Value, file.Key))
            .ToList();

        Dictionary<string, CreatureDefinition> byName = new();
        foreach (CreatureDefinition creature in creatures)
        {
            if (byName.ContainsKey(creature.Name))
                throw new InvalidOperationException($"Two creature files use the name '{creature.Name}'.");
            byName[creature.Name] = creature;
        }

        foreach (CreatureDefinition creature in creatures)
        {
            foreach (ActionDefinition action in creature.GetAllActions())
            {
                if (action.Effect == EffectType.CreateCard && !byName.ContainsKey(action.Creature))
                    throw new InvalidOperationException(
                        $"{creature.Name} has a CreateCard action for '{action.Creature}', but no creature has that Name.");
            }
        }

        creaturesByName = byName;
        return creatures;
    }

    // Finds a creature by its Name (not its file name). The library must be loaded first.
    public static CreatureDefinition GetByName(string name)
    {
        if (creaturesByName == null)
            throw new InvalidOperationException("The creature library hasn't been loaded yet (call LoadAll or LoadFromJson first).");

        if (!creaturesByName.TryGetValue(name, out CreatureDefinition? creature))
            throw new InvalidOperationException($"No creature named '{name}' exists.");

        return creature;
    }

    // Loads a single creature file from the Data/Creatures folder
    public static CreatureDefinition Load(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Data", "Creatures", fileName);
        return Parse(File.ReadAllText(path), fileName);
    }

    // Turns one creature's JSON text into a CreatureDefinition.
    // fileName is only used to say which file is broken in error messages.
    public static CreatureDefinition Parse(string json, string fileName)
    {
        // Error on any JSON key that doesn't match a property (e.g. a typo like
        // "CureStatus" instead of "CureStatuses"), instead of silently ignoring it.
        JsonSerializerSettings settings = new()
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            Converters = { new StringEnumConverter() }
        };

        CreatureDefinition? creature;
        try
        {
            creature = JsonConvert.DeserializeObject<CreatureDefinition>(json, settings);
        }
        catch (JsonException ex)
        {
            // Newtonsoft's message already says where in the file the problem is (path, line, position)
            throw new InvalidOperationException($"Error loading creature file {fileName}: {ex.Message}", ex);
        }

        if (creature == null)
            throw new InvalidOperationException($"Could not load creature from {fileName}");

        foreach (CreatureMoveDefinition move in creature.MovePossibilities)
            move.Validate(creature.Name);

        foreach (AbilityDefinition ability in creature.Abilities)
            ability.Validate(creature.Name);

        return creature;
    }
}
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

    // Loads every creature JSON in the Data/Creatures folder and checks that every
    // CreateCard action names a creature that exists
    public static List<CreatureDefinition> LoadAll()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Data", "Creatures");

        List<CreatureDefinition> creatures = Directory.GetFiles(folder, "*.json")
            .OrderBy(path => path)
            .Select(path => Load(Path.GetFileName(path)))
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

    // Finds a creature by its Name (not its file name), loading the library first if needed
    public static CreatureDefinition GetByName(string name)
    {
        if (creaturesByName == null)
            LoadAll();

        if (!creaturesByName!.TryGetValue(name, out CreatureDefinition? creature))
            throw new InvalidOperationException($"No creature named '{name}' exists.");

        return creature;
    }

    public static CreatureDefinition Load(string fileName)
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "Data",
            "Creatures",
            fileName
        );

        string json = File.ReadAllText(path);

        // Error on any JSON key that doesn't match a property (e.g. a typo like
        // "CureStatus" instead of "CureStatuses"), instead of silently ignoring it.
        JsonSerializerSettings settings = new()
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            Converters = { new StringEnumConverter() }
        };

        try
        {
            CreatureDefinition? creature =
                JsonConvert.DeserializeObject<CreatureDefinition>(json, settings);

            if (creature == null)
                throw new Exception($"Could not load creature from {fileName}");

            foreach (AbilityDefinition ability in creature.Abilities)
                ability.Validate(creature.Name);

            return creature;
        }
        catch (JsonSerializationException ex)
        {
            Console.WriteLine($"\nERROR loading creature: {fileName}");
            Console.WriteLine($"  Message:  {ex.Message}");
            Console.WriteLine($"  JSON Path: {ex.Path}");
            Console.WriteLine($"  Line:     {ex.LineNumber}");
            Console.WriteLine($"  Position: {ex.LinePosition}\n");

            throw;
        }
        catch (JsonReaderException ex)
        {
            Console.WriteLine($"\nERROR parsing creature JSON: {fileName}");
            Console.WriteLine($"  Message:  {ex.Message}");
            Console.WriteLine($"  JSON Path: {ex.Path}");
            Console.WriteLine($"  Line:     {ex.LineNumber}");
            Console.WriteLine($"  Position: {ex.LinePosition}\n");

            throw;
        }
    }
}
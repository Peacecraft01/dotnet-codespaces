using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

public static class CreatureLibrary
{
    // Loads every creature JSON in the Data/Creatures folder
    public static List<CreatureDefinition> LoadAll()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Data", "Creatures");

        return Directory.GetFiles(folder, "*.json")
            .OrderBy(path => path)
            .Select(path => Load(Path.GetFileName(path)))
            .ToList();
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
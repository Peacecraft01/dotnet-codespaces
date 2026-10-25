using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

public static class CreatureLibrary
{
    public static CreatureDefinition Load(string fileName)
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "Data",
            "Creatures",
            fileName
        );

        string json = File.ReadAllText(path);

        try
        {
            CreatureDefinition? creature =
                JsonConvert.DeserializeObject<CreatureDefinition>(
                    json,
                    new StringEnumConverter()
                );

            return creature ?? throw new Exception(
                $"Could not load creature from {fileName}"
            );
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
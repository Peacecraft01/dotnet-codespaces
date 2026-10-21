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

        CreatureDefinition? creature =
            JsonConvert.DeserializeObject<CreatureDefinition>(
                json,
                new StringEnumConverter()
            );

        return creature ?? throw new Exception(
            $"Could not load creature from {fileName}"
        );
    }
}
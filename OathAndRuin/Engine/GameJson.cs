using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

// Reads the game's data files (creatures, action cards)
public static class GameJson
{
    // Error on any JSON key that doesn't match a property (e.g. a typo like
    // "CureStatus" instead of "CureStatuses"), instead of silently ignoring it.
    private static readonly JsonSerializerSettings Settings = new()
    {
        MissingMemberHandling = MissingMemberHandling.Error,
        Converters = { new StringEnumConverter() }
    };

    // Turns JSON text into an object. "what" names the file in error messages, e.g. "creature file Hydra.json".
    public static T Deserialize<T>(string json, string what)
    {
        T? result;
        try
        {
            result = JsonConvert.DeserializeObject<T>(json, Settings);
        }
        catch (JsonException ex)
        {
            // Newtonsoft's message already says where in the file the problem is (path, line, position)
            throw new InvalidOperationException($"Error loading {what}: {ex.Message}", ex);
        }

        if (result == null)
            throw new InvalidOperationException($"Could not load {what}");

        return result;
    }
}

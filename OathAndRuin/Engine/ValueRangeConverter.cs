using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class ValueRangeConverter : JsonConverter<ValueRange>
{
    public override ValueRange ReadJson(
        JsonReader reader,
        Type objectType,
        ValueRange existingValue,
        bool hasExistingValue,
        JsonSerializer serializer)
    {
        JToken token = JToken.Load(reader);

        // Single value: "Amount": 100
        if (token.Type == JTokenType.Integer)
        {
            return new ValueRange(token.Value<int>());
        }

        // Range: "Amount": [100, 130]
        if (token.Type == JTokenType.Array)
        {
            JArray values = (JArray)token;

            if (values.Count != 2)
                throw new JsonSerializationException(
                    "ValueRange must contain exactly two values.");

            return new ValueRange(
                values[0].Value<int>(),
                values[1].Value<int>()
            );
        }

        throw new JsonSerializationException(
            "ValueRange must be a number or an array of two numbers.");
    }

    public override void WriteJson(
        JsonWriter writer,
        ValueRange value,
        JsonSerializer serializer)
    {
        if (value.Min == value.Max)
        {
            writer.WriteValue(value.Min);
        }
        else
        {
            writer.WriteStartArray();
            writer.WriteValue(value.Min);
            writer.WriteValue(value.Max);
            writer.WriteEndArray();
        }
    }
}
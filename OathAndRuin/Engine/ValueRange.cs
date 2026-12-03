using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

[JsonConverter(typeof(ValueRangeConverter))]
// A range of values to roll between, like 50-80. 'new ValueRange()' is 0-0.
public struct ValueRange
{
    public int Min { get; set; }
    public int Max { get; set; }
    
    public ValueRange(int min, int max)
    {
        Min = min;
        Max = max;
    }
    
    public ValueRange(int value)
    {
        Min = value;
        Max = value;
    }
    
    public int Roll()
    {
        return GameRandom.Next(Min, Max + 1);
    }
}
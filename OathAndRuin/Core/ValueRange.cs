using Newtonsoft.Json;

[JsonConverter(typeof(ValueRangeConverter))]
public struct ValueRange
{
    public int Min { get; set; }
    public int Max { get; set; }
    
    public ValueRange(int min, int max)
    {
        Min = min;
        Max = max;
    }
    
    public ValueRange()
    {
        Min = 0;
        Max = 0;
    }

    public ValueRange(int value)
    {
        Min = value;
        Max = value;
    }
    
    public int Roll()
    {
        return Random.Shared.Next(Min, Max + 1);
    }
}
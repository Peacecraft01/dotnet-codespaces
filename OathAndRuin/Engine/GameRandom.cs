using System;

// The one place the engine gets random numbers from.
// Random.Shared doesn't exist in netstandard2.1 (Unity), so we keep our own.
// SetSeed makes a whole game repeatable, which is handy for tests and bug reports.
public static class GameRandom
{
    private static Random random = new Random();

    public static void SetSeed(int seed)
    {
        random = new Random(seed);
    }

    // Any non-negative random number. Used for shuffling.
    public static int Next()
    {
        return random.Next();
    }

    // A random number from 0 up to (but not including) maxExclusive.
    public static int Next(int maxExclusive)
    {
        return random.Next(maxExclusive);
    }

    // A random number from minInclusive up to (but not including) maxExclusive.
    public static int Next(int minInclusive, int maxExclusive)
    {
        return random.Next(minInclusive, maxExclusive);
    }
}

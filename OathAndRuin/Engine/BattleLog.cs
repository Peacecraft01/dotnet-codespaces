// Everything the game wants to tell the player ("Stone Golem took 120 damage") goes through here,
// instead of straight to the console. Whoever is showing the game listens to OnMessage:
//  - the console app writes each message to the screen
//  - a web or Unity version can add them to an on-screen battle log
//
// Messages keep their own line breaks ("\n") and indentation, exactly as the console shows them.
public static class BattleLog
{
    // Called with every message. (Written as System.Action because our game has its own Action class.)
    public static event System.Action<string>? OnMessage;

    public static void Write(string message)
    {
        OnMessage?.Invoke(message);
    }
}

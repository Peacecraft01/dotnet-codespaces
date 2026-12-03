public class Program
{
    const int StartingLife  = 10;
    const int DeckSize      = 15;

    public static void Main()
    {
        // Only collectible creatures go in decks (created cards like turrets are left out)
        List<CreatureDefinition> creatures = CreatureLibrary.LoadAll()
            .Where(creature => creature.Collectible)
            .ToList();

        Player user = new Player("Sam", StartingLife, Deck.CreateRandom(creatures, DeckSize));
        Player enemy = new Player("Enemy", StartingLife, Deck.CreateRandom(creatures, DeckSize));

        new ConsoleGame(new Battle(user, enemy)).Run();
    }
}

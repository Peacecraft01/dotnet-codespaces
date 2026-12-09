public class Program
{
    const int StartingLife  = 10;
    const int CreatureCount = Deck.MinCreatureCards;
    const int ActionCount   = 5;

    public static void Main()
    {
        // Only collectible creatures go in decks (created cards like turrets are left out)
        List<CreatureDefinition> creatures = CreatureLibrary.LoadAll()
            .Where(creature => creature.Collectible)
            .ToList();

        List<ActionCardDefinition> actionCards = ActionCardLibrary.LoadAll()
            .Where(card => card.Collectible)
            .ToList();

        Player user = new Player("Sam", StartingLife, Deck.CreateRandom(creatures, actionCards, CreatureCount, ActionCount));
        Player enemy = new Player("Enemy", StartingLife, Deck.CreateRandom(creatures, actionCards, CreatureCount, ActionCount));

        new ConsoleGame(new Battle(user, enemy)).Run();
    }
}

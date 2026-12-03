//TODOS: 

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

        Player user = new Player("Sam", StartingLife, BuildRandomDeck(creatures, DeckSize));
        Player enemy = new Player("Enemy", StartingLife, BuildRandomDeck(creatures, DeckSize));

        Battle battle = new Battle(user, enemy);
        battle.StartMatch();

        while (!battle.WeHaveAWinner())
        {
            battle.ExecuteTurn();
        }

        battle.AnnounceTheWinner();
    }

    // Placeholder until there's a real collection and deck builder:
    // every card is a freshly rolled copy of a random creature
    static Deck BuildRandomDeck(List<CreatureDefinition> creatures, int size)
    {
        List<CreatureCard> cards = new();

        for (int i = 0; i < size; i++)
        {
            CreatureDefinition creature = creatures[Random.Shared.Next(creatures.Count)];
            cards.Add(creature.GenerateCreatureCard());
        }

        return new Deck(cards);
    }
}

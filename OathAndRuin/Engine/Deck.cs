using System;
using System.Collections.Generic;
using System.Linq;

// A player's draw pile: CreatureCards (a card only becomes a BattleCreature once it's set
// on the field) and ActionCards.
public class Deck
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public List<Card>               Cards           { get; private set; } = new();
    public int                      Count           => Cards.Count;

    // Every deck needs at least this many creatures. On top of that it can have as many
    // Action Cards as the player wants to risk.
    public const int                MinCreatureCards = 10;
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Deck(List<Card> cards)
    {
        Cards = new List<Card>(cards);
    }

    public Deck() {}

    // Placeholder until there's a real collection and deck builder:
    // one copy each of random different creatures and Action Cards. If there aren't enough
    // different cards for the counts asked for, the deck is smaller (still one of each).
    public static Deck CreateRandom(List<CreatureDefinition> creatures, List<ActionCardDefinition> actionCards,
                                    int creatureCount, int actionCardCount)
    {
        if (creatureCount < MinCreatureCards)
            throw new ArgumentException($"A deck needs at least {MinCreatureCards} creatures, not {creatureCount}.");

        IEnumerable<Card> creatureCards = creatures
            .OrderBy(creature => GameRandom.Next())
            .Take(creatureCount)
            .Select(creature => creature.GenerateCreatureCard());

        IEnumerable<Card> actions = actionCards
            .OrderBy(card => GameRandom.Next())
            .Take(actionCardCount)
            .Select(card => card.GenerateActionCard());

        return new Deck(creatureCards.Concat(actions).ToList());
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public void Shuffle()
    {
        Cards = Cards.OrderBy(card => GameRandom.Next()).ToList();
    }

    // Takes the top card off the deck. Returns null if the deck is empty.
    public Card? Draw()
    {
        if (Cards.Count == 0)
            return null;

        Card topCard = Cards[0];
        Cards.RemoveAt(0);
        return topCard;
    }

    // Takes the creature closest to the top of the deck (skipping any Action Cards above it).
    // Returns null if there are no creatures left in the deck.
    public CreatureCard? DrawFirstCreature()
    {
        CreatureCard? creature = Cards.OfType<CreatureCard>().FirstOrDefault();

        if (creature != null)
            Cards.Remove(creature);

        return creature;
    }
//______________________________________________________________________________________________________
}

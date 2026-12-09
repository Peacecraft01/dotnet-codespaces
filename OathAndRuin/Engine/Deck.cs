using System;
using System.Collections.Generic;
using System.Linq;

// A player's draw pile. Holds CreatureCards (the rolled cards the player owns);
// a card only becomes a BattleCreature once it's set on the field.
public class Deck
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public List<CreatureCard>       Cards           { get; private set; } = new();
    public int                      Count           => Cards.Count;
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Deck(List<CreatureCard> cards)
    {
        Cards = new List<CreatureCard>(cards);
    }

    public Deck() {}

    // Placeholder until there's a real collection and deck builder:
    // one copy each of random different creatures. If there are fewer creatures than the
    // size asked for, the deck is smaller (one of each).
    public static Deck CreateRandom(List<CreatureDefinition> creatures, int size)
    {
        List<CreatureCard> cards = creatures
            .OrderBy(creature => GameRandom.Next())
            .Take(size)
            .Select(creature => creature.GenerateCreatureCard())
            .ToList();

        return new Deck(cards);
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
    public CreatureCard? Draw()
    {
        if (Cards.Count == 0)
            return null;

        CreatureCard topCard = Cards[0];
        Cards.RemoveAt(0);
        return topCard;
    }
//______________________________________________________________________________________________________
}

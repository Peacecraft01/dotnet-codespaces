using System;
using System.Collections.Generic;
using System.Linq;

public class Player
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                   Name            { get; private set; } = "Blank";
    public int                      Health          { get; private set; } = 0;
    public bool                     IsDead          { get; private set; } = false;
    public List<BattleCreature>     Creatures       { get; private set; } = CreateEmptyZones();
    public Deck                     Deck            { get; private set; } = new Deck();
    public List<Card>               Hand            { get; private set; } = new();

    public const int                MaxHandSize     = 10;
    public const int                ZoneCount       = 2;     // creatures each player can have on the field

    private static List<BattleCreature> CreateEmptyZones()
    {
        List<BattleCreature> zones = new();
        for (int i = 0; i < ZoneCount; i++)
            zones.Add(new BattleCreature());
        return zones;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Player (string name, int health, Deck deck)
    {
        Name = name;
        Health = health;
        Deck = deck;
    }

    public Player (string name, int health) : this(name, health, new Deck()) {}
    
    public Player () {}
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    // Puts a creature straight into a zone (1-3) with no sacrifice. Used for creatures created
    // by CreateCard actions and for testing; setting cards from the hand uses SetCreature.
    public void AddCreature(int zone, BattleCreature creature)
    {
        Creatures[zone-1] = creature;
    }

    public bool IsHandFull()
    {
        return Hand.Count >= MaxHandSize;
    }

    // Takes the top card of the deck and adds it to the hand. If the hand is already full,
    // the card is burned (lost for good) instead. Returns the card, or null if the deck is empty.
    public Card? DrawCard()
    {
        Card? card = Deck.Draw();

        if (card != null)
            AddCardToHand(card);

        return card;
    }

    // Adds a card to the hand. Returns false if the hand was full, in which case the card is burned.
    public bool AddCardToHand(Card card)
    {
        if (IsHandFull())
            return false;

        Hand.Add(card);
        return true;
    }

    // Takes the first creature in the deck (skipping Action Cards) and adds it to the hand.
    // It's never burned, even if the hand is full. Returns null if the deck has no creatures left.
    public CreatureCard? DrawFirstCreature()
    {
        CreatureCard? card = Deck.DrawFirstCreature();

        if (card != null)
            Hand.Add(card);

        return card;
    }

    public bool HasCreatureInHand()
    {
        return Hand.OfType<CreatureCard>().Any();
    }

    // The first empty zone (1 to ZoneCount), or 0 if every zone is taken.
    // A dead creature still waiting for its death triggers counts as taking its zone.
    public int FindEmptyZone()
    {
        for (int zone = 1; zone <= ZoneCount; zone++)
        {
            if (Creatures[zone-1].IsEmpty)
                return zone;
        }
        return 0;
    }

    // Removes a random card from the hand or the deck, picking only from the cards that match.
    // Returns it, or null if there's no matching card.
    public Card? DiscardRandomCard(CardSource from, Func<Card, bool> matches)
    {
        List<Card> pile = from == CardSource.Deck ? Deck.Cards : Hand;
        List<Card> options = pile.Where(matches).ToList();

        if (options.Count == 0)
            return null;

        Card card = options[GameRandom.Next(options.Count)];
        pile.Remove(card);
        return card;
    }

    // An empty zone can always be used. An occupied zone means sacrificing the creature there,
    // which is only allowed if paying its prize wouldn't bring the player's life to 0.
    public bool CanSetCreature(int zone)
    {
        BattleCreature current = Creatures[zone-1];
        return current.IsEmpty || current.Prize < Health;
    }

    // Plays a card from the hand into a zone (1-3), sacrificing whatever creature was there
    public void SetCreature(CreatureCard card, int zone)
    {
        if (!CanSetCreature(zone))
            throw new InvalidOperationException("Sacrificing that creature would cost " + Name + " the game.");

        if (!Creatures[zone-1].IsEmpty)
            SacrificeCreature(zone);

        Hand.Remove(card);
        Creatures[zone-1] = card.GenerateBattleCreature();
    }

    // Removes a creature from the field without it dying: no death abilities, no rebirths,
    // but the player still pays its full prize
    public void SacrificeCreature(int zone)
    {
        Health -= Creatures[zone-1].Prize;
        Creatures[zone-1] = new BattleCreature();
    }
    
    public void DealPrizeDamage(int prize)
    {
        Health = Math.Max(0, Health - prize);
        
        if (Health == 0)
            IsDead = true;
    }
    
    public void Kill()
    {
        IsDead = true;
    }
    
    public bool NoMoreCreatures()
    {
        foreach (BattleCreature creature in Creatures)
        {
            if(!creature.IsEmpty && !creature.IsDead)
                return false;
        }
        return true;
    }
//______________________________________________________________________________________________________
}

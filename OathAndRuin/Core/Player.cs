public class Player
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                   Name            { get; private set; } = "Blank";
    public int                      Health          { get; private set; } = 0;
    public bool                     IsDead          { get; private set; } = false;
    public List<BattleCreature>     Creatures       { get; private set; } = new() {new BattleCreature(), new BattleCreature(), new BattleCreature()};
    public Deck                     Deck            { get; private set; } = new Deck();
    public List<CreatureCard>       Hand            { get; private set; } = new();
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
    // Puts a creature straight into a zone (1-3). Handy for testing; real games use SetCreature.
    public void AddCreature(int zone, BattleCreature creature)
    {
        Creatures[zone-1] = creature;
    }

    // Moves the top card of the deck into the hand. Returns the card, or null if the deck is empty.
    public CreatureCard? DrawCard()
    {
        CreatureCard? card = Deck.Draw();

        if (card != null)
            Hand.Add(card);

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

public class Player
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                   Name            { get; private set; } = "Blank";
    public int                      Health          { get; private set; } = 0;
    public bool                     IsDead          { get; private set; } = false;
    public List<BattleCreature>     Creatures       { get; private set; } = new() {new BattleCreature(), new BattleCreature(), new BattleCreature()};
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Player (string name, int health)
    {
        Name = name;
        Health = health;
    }
    
    public Player () {}
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public void AddCreature(int zone, BattleCreature creature)
    {
        Creatures[zone-1] = creature;
    }
    
    public void DealPrizeDamage(int prize)
    {
        Health -= prize;
        
        if (Health <= 0)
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
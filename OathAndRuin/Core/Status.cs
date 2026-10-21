public class Status
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string               Name                    { get; private set; } = "Blank";
    public StatusType           Type                    { get; private set; } = StatusType.None;
    public int                  Stacks                  { get; private set; } = 0;
    public int                  MaxStacks               { get; private set; } = 0;
    public int                  CurrentDuration         { get; private set; } = 0;
    public int                  MaxDuration             { get; private set; } = 0;
    public int                  DamagePerStack          { get; private set; } = 0;
    public int                  SpeedBuffPerStack       { get; private set; } = 0;
    public int                  AttackBuffPerStack      { get; private set; } = 0;
    public StatModifierType     Modifier                { get; private set; } = StatModifierType.None;
//______________________________________________________________________________________________________
    
    
//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Status(string name, StatusType type, int maxStacks, int maxDuration, int damagePerStack,
                  int speedBuffPerStack, int attackBuffPerStack, StatModifierType modifier)
    {
        Name = name;
        Type = type;
        MaxStacks = maxStacks;
        MaxDuration = maxDuration;
        DamagePerStack = damagePerStack;
        SpeedBuffPerStack = speedBuffPerStack;
        AttackBuffPerStack = attackBuffPerStack;
    }
//______________________________________________________________________________________________________
    

//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public bool IsActive()
    {
        if (Stacks > 0)
            return true;
        else
            return false;
    }
    
    public void AddStacks(int stacks)
    {
        Stacks += stacks;
        if (Stacks > MaxStacks)
            Stacks = MaxStacks;
        CurrentDuration = MaxDuration;
    }
    
    public int GetDamage()
    {
        return DamagePerStack * Stacks;
    }
    
    public void DecrementTurn()
    {
        CurrentDuration--;
        if (CurrentDuration < 1)
            Stacks = 0;
    }
    
    public void Cure()
    {
        Stacks = 0;
    }
//______________________________________________________________________________________________________
}
public class BattleCreature
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string           Name                { get; private set; } = "Empty";
    public int              BaseMaxHealth       { get; private set; } = 0;
    public int              BaseAttack          { get; private set; } = 0;
    public int              BaseSpeed           { get; private set; } = 0;
    public int              BaseArmor           { get; private set; } = 0;
    public int              BaseThorns          { get; private set; } = 0;
    public int              Health              { get; private set; } = 0;
    public int              MaxHealth           { get; private set; } = 0;
    public int              Attack              { get; private set; } = 0;
    public int              Speed               { get; private set; } = 0;
    public int              Armor               { get; private set; } = 0;
    public int              Thorns              { get; private set; } = 0;
    public ElementType      Element             { get; private set; } = ElementType.Neutral;
    public TribeType        Tribe               { get; private set; } = TribeType.None;
    public List<StatusType> Immunities          { get; private set; } = new();
    public int              Prize               { get; private set; } = 0;
    public CreatureMove     MoveA               { get; private set; } = new CreatureMove();
    public CreatureMove     MoveB               { get; private set; } = new CreatureMove();
    public List<Action>     EndOfTurnActions    { get; private set; } = new();
    public List<Action>     EnterBattleActions  { get; private set; } = new();
    public List<Action>     AttackedActions     { get; private set; } = new();
    public List<Action>     OnDeathActions      { get; private set; } = new();
    public List<Action>     OnAllyDeathActions  { get; private set; } = new();
    public List<Action>     OnEnemyDeathActions { get; private set; } = new();
    public List<Status>     Statuses            { get; private set; } = StatusLibrary.GenerateStatusList();
    public bool             IsDead              { get; private set; } = false;
    public bool             IsEmpty             { get; private set; } = false;
    public CreatureMove     ActiveMove          { get; private set; } = new CreatureMove();
    public int              TargetZone          { get; private set; } = 0;
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public BattleCreature(string name, int health, int attack, int speed, int armor, int thorns, ElementType element, TribeType tribe, List<StatusType> immunities,
                          int prize, CreatureMove moveA, CreatureMove moveB,
                          List<Action> endOfTurnActions, List<Action> enterBattleActions, List<Action> attackedActions, List<Action> onDeathActions,
                          List<Action> onAllyDeathActions, List<Action> onEnemyDeathActions)
    {
        Name            = name;
        BaseMaxHealth   = health;
        BaseAttack      = attack;
        BaseSpeed       = speed;
        BaseArmor       = armor;
        BaseThorns      = thorns;
        Element         = element;
        Tribe           = tribe;
        Immunities      = immunities ?? new();
        Prize           = prize;
        MoveA           = moveA;
        MoveB           = moveB;
        EndOfTurnActions    = endOfTurnActions;
        EnterBattleActions  = enterBattleActions;
        AttackedActions     = attackedActions;
        OnDeathActions      = onDeathActions;
        OnAllyDeathActions  = onAllyDeathActions;
        OnEnemyDeathActions = onEnemyDeathActions;
        
        Reset();
    }
    
    public BattleCreature()
    {
        IsEmpty = true;
    }
    
    public void SetActiveMove (CreatureMove move)
    {
        ActiveMove = move;
    }
    
    public void SetTargetZone (int zone)
    {
        TargetZone = zone;
    }
    
    public int GetEffectiveSpeed()
    {
        int flatModifier = 0;
        int percentModifier = 0;

        foreach (Status status in Statuses)
        {
            if (!status.IsActive())
                continue;

            int modifier = status.SpeedBuffPerStack * status.Stacks;

            if (status.Modifier == StatModifierType.Percentage)
                percentModifier += modifier;
            else
                flatModifier += modifier;
        }

        int effectiveSpeed = Speed
            + (Speed * percentModifier / 100)
            + flatModifier;

        return Math.Max(0, effectiveSpeed);
    }
    
    public int GetEffectiveAttack()
    {
        int flatModifier = 0;
        int percentModifier = 0;

        foreach (Status status in Statuses)
        {
            if (!status.IsActive())
                continue;

            int modifier = status.AttackBuffPerStack * status.Stacks;

            if (status.Modifier == StatModifierType.Percentage)
                percentModifier += modifier;
            else
                flatModifier += modifier;
        }

        int effectiveAttack = Attack
            + (Attack * percentModifier / 100)
            + flatModifier;

        return Math.Max(0, effectiveAttack);
    }

    public int GetEffectiveArmor()
    {
        int flatModifier = 0;
        int percentModifier = 0;

        foreach (Status status in Statuses)
        {
            if (!status.IsActive())
                continue;

            int modifier = status.ArmorBuffPerStack * status.Stacks;

            if (status.Modifier == StatModifierType.Percentage)
                percentModifier += modifier;
            else
                flatModifier += modifier;
        }

        return Math.Max(0,
            Armor + (Armor * percentModifier / 100) + flatModifier);
    }

    public int GetEffectiveThorns()
    {
        int flatModifier = 0;
        int percentModifier = 0;

        foreach (Status status in Statuses)
        {
            if (!status.IsActive())
                continue;

            int modifier = status.ReflectBuffPerStack * status.Stacks;

            if (status.Modifier == StatModifierType.Percentage)
                percentModifier += modifier;
            else
                flatModifier += modifier;
        }

        return Math.Max(0,
            Thorns + (Thorns * percentModifier / 100) + flatModifier);
    }

    public bool HasStatus(StatusType statusType)
    {
        foreach (Status status in Statuses)
        {
            if (status.Type == statusType)
                return status.IsActive();
        }
        return false;
    }

    public int GetStatusStacks(StatusType statusType)
    {
        foreach (Status status in Statuses)
            if (status.Type == statusType)
                return status.Stacks;

        return 0;
    }

    public bool IsInState(CreatureState state)
    {
        switch (state)
        {
            case CreatureState.FullHealth:
                return (Health == MaxHealth);

            case CreatureState.BelowHalfHealth:
                return (Health < MaxHealth/2);

            default:
                return false;
        }
    }
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public void Reset()
    {
        Health = BaseMaxHealth;
        MaxHealth = BaseMaxHealth;
        Attack = BaseAttack;
        Speed = BaseSpeed;
        Armor = BaseArmor;
        Thorns = BaseThorns;
        IsDead = false;
    }
    
    public void ApplyDamage(int damage, DamageSource damageSource, StatusType statusType = StatusType.None)
    {
        if (damage <= 0) return;
            
        Health -= damage;
        
        switch (damageSource)
        {
            case DamageSource.Attack:
                Console.Write("  " + Name + " took " + damage + " damage. Reamining HP: " + Health + "\n");
                break;

            case DamageSource.Status:
                Console.Write("  " + Name + " took " + damage + " " + statusType + " damage. Reamining HP: " + Health + "\n");
                break;

            case DamageSource.Thorns:
                Console.Write("  " + Name + " took " + damage + " thorns damage. Reamining HP: " + Health + "\n");
                break;
        }
        
        if (Health <= 0)
        {
            Health = 0;
            Kill();
        }
    }
    
    public void ApplyStatChange(StatType stat, int amount, StatModifierType modifier)
    {
        if(modifier == StatModifierType.Percentage)
            Console.Write("  " + Name + "'s " + stat + " was increased by " + amount + "%\n");
        else
            Console.Write("  " + Name + "'s " + stat + " was increased by " + amount + "\n");
            
        switch (stat)
        {
            case StatType.Attack:
            {
                int change = CalculateStatChange(Attack, BaseAttack, amount, modifier);
                Attack = Math.Max(0, Attack + change); //minimum 0 attack
                break;
            }

            case StatType.Speed:
            {
                int change = CalculateStatChange(Speed, BaseSpeed, amount, modifier);
                Speed = Math.Max(0, Speed + change); //minimum 0 speed
                break;
            }

            case StatType.MaxHealth:
            {
                int change = CalculateStatChange(MaxHealth, BaseMaxHealth, amount, modifier);

                MaxHealth = Math.Max(1, MaxHealth + change); //minimum 1 health
                Health = Math.Max(1, Health + change);
                Health = Math.Min(Health, MaxHealth);
                break;
            }
            
            case StatType.Armor:
            {
                int change = CalculateStatChange(Armor, BaseArmor, amount, modifier);
                Armor = Math.Max(0, Armor + change); //minimum 0 armor
                break;
            }
        }
    }
    
    public void ApplyHeal(int amount)
    {
        Health += amount;
        Health = Math.Min(Health, MaxHealth);
        
        Console.Write("  " + Name + " has been healed by " + amount + ", Health = " + Health + "\n");
    }

    private int CalculateStatChange(int currentStat, int baseStat, int amount, StatModifierType type)
    {
        if (type == StatModifierType.Percentage)
            return (int)(baseStat * (amount / 100f));

        return amount;
    }
    
    public void ApplyStatus(StatusType statusType, int stacks)
    {
        if (Immunities.Contains(statusType) || statusType == StatusType.None)
            return;
            
        Console.Write("  Applied " + statusType + "(" + stacks + ")" + " to " + Name + "\n");
        
        foreach (Status status in Statuses)
        {
            if (status.Type == statusType)
            {
                status.AddStacks(stacks);
            }
        }
    }
    
    public void CureStatus(StatusType statusType)
    {
        Console.Write("  Cured " + Name + " of " + statusType + "\n");
        foreach (Status status in Statuses)
            if (status.Type == statusType)
            {
                status.Cure();
            }
    }
    
    public void ApplyCurrentStatuses()
    {
        foreach (Status status in Statuses)
        {
            if (status.IsActive())
            {
                ApplyDamage(status.GetDamage(), DamageSource.Status, status.Type);
                status.DecrementTurn();
            }
        }
    }
    
    public void Kill()
    {
        Console.Write("  " + Name + " has been killed!\n");
        IsDead = true;
        ClearActiveMove();
    }
    
    public void ClearActiveMove()
    {
        ActiveMove = new CreatureMove();
    }
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        return
        $"=== {Name} ===\n" +
        $"Health: {Health:N0} / {MaxHealth:N0} (Base Max: {BaseMaxHealth:N0})\n" +
        $"Attack: {Attack:N0} (Base: {BaseAttack:N0})\n" +
        $"Speed:  {Speed:N0} (Base: {BaseSpeed:N0})\n" +
        $"Armor:  {Armor:N0} (Base: {BaseArmor:N0})\n" +
        $"Element: {Element}\n" +
        $"\n" +
        $"--- Move A ---\n" +
        $"{MoveA}\n" +
        $"--- Move B ---\n" +
        $"{MoveB}";
    }
    
    public string ToShortString()
    {
        if (IsEmpty)
            return Name;
            
        return Name + ": HP(" + Health + "/" + MaxHealth + ") - Atk(" + GetEffectiveAttack() +
         ") - Spd(" + GetEffectiveSpeed() + ") - Armor(" + GetEffectiveArmor() + ")" + " - Thorns(" + GetEffectiveThorns() + ")" + GetStatusStrings();
    }
    
    public string GetStatusStrings()
    {
        string statusesString = "\n     Statuses: ";
        bool hasStatuses = false;
        
        foreach (Status status in Statuses)
        {
            if(status.IsActive())
            {
                hasStatuses = true;
                statusesString += status.Type + "(" + status.Stacks + ") ";
            }
        }
        statusesString += "\n";
        
        if (hasStatuses)
            return statusesString;
        else
            return "";
    }
//______________________________________________________________________________________________________
}
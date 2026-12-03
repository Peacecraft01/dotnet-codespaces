using System;
using System.Collections.Generic;
using System.Linq;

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
    public int              RebirthsLeft        { get; private set; } = 0;
    public int              RebirthHealth       { get; private set; } = 0; // % of max health when reborn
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
    public List<Ability>    Abilities           { get; private set; } = new();
    public List<Status>     Statuses            { get; private set; } = StatusLibrary.GenerateStatusList();
    public bool             IsDead              { get; private set; } = false;
    public bool             IsEmpty             { get; private set; } = false;
    public CreatureMove     ActiveMove          { get; private set; } = new CreatureMove();
    public BattleCreature?  ChosenTarget        { get; private set; } = null;
    public List<AuraBuff>   AuraBuffs           { get; private set; } = new();
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public BattleCreature(string name, int health, int attack, int speed, int armor, int thorns, int rebirths, int rebirthHealth, ElementType element, TribeType tribe, List<StatusType> immunities,
                          int prize, CreatureMove moveA, CreatureMove moveB,
                          List<Ability> abilities)
    {
        Name            = name;
        BaseMaxHealth   = health;
        BaseAttack      = attack;
        BaseSpeed       = speed;
        BaseArmor       = armor;
        BaseThorns      = thorns;
        RebirthsLeft    = rebirths;
        RebirthHealth   = rebirthHealth;
        Element         = element;
        Tribe           = tribe;
        Immunities      = immunities ?? new();
        Prize           = prize;
        MoveA           = moveA;
        MoveB           = moveB;
        Abilities       = abilities;
        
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
    
    public void SetChosenTarget (BattleCreature? target)
    {
        ChosenTarget = target;
    }
    
    public int GetEffectiveSpeed()  => GetEffectiveStat(StatType.Speed);
    public int GetEffectiveAttack() => GetEffectiveStat(StatType.Attack);
    public int GetEffectiveArmor()  => GetEffectiveStat(StatType.Armor);
    public int GetEffectiveThorns() => GetEffectiveStat(StatType.Thorns);
    public int GetEffectiveMaxHealth() => Math.Max(1, GetEffectiveStat(StatType.MaxHealth));

    // The stat's current value after applying buffs/debuffs from active statuses and auras
    public int GetEffectiveStat(StatType stat)
    {
        int currentValue = GetCurrentStat(stat);
        int flatModifier = 0;
        int percentModifier = 0;

        foreach (Status status in Statuses)
        {
            if (!status.IsActive())
                continue;

            int modifier = status.GetBuffPerStack(stat) * status.Stacks;

            if (status.Modifier == StatModifierType.Percentage)
                percentModifier += modifier;
            else
                flatModifier += modifier;
        }

        foreach (AuraBuff buff in AuraBuffs)
        {
            if (buff.Stat != stat)
                continue;

            if (buff.Modifier == StatModifierType.Percentage)
                percentModifier += buff.Amount;
            else
                flatModifier += buff.Amount;
        }

        int effectiveValue = currentValue
            + (currentValue * percentModifier / 100)
            + flatModifier;

        return Math.Max(0, effectiveValue);
    }

    // The stat's current value before statuses are applied
    public int GetCurrentStat(StatType stat)
    {
        switch (stat)
        {
            case StatType.MaxHealth:    return MaxHealth;
            case StatType.Attack:       return Attack;
            case StatType.Speed:        return Speed;
            case StatType.Armor:        return Armor;
            case StatType.Thorns:       return Thorns;
            default:                    return 0;
        }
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
                return (Health == GetEffectiveMaxHealth());

            case CreatureState.BelowHalfHealth:
                return (Health < GetEffectiveMaxHealth()/2);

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
        if (IsDead) return;

        if (damage <= 0)
        {
            if (damageSource == DamageSource.Attack)
                BattleLog.Write("  " + Name + " blocked all the damage!\n");
            return;
        }
            
        Health = Math.Max(0, Health - damage);
        
        switch (damageSource)
        {
            case DamageSource.Attack:
                BattleLog.Write("  " + Name + " took " + damage + " damage. Remaining HP: " + Health + "\n");
                break;

            case DamageSource.Status:
                BattleLog.Write("  " + Name + " took " + damage + " " + statusType + " damage. Remaining HP: " + Health + "\n");
                break;

            case DamageSource.Thorns:
                BattleLog.Write("  " + Name + " took " + damage + " thorns damage. Remaining HP: " + Health + "\n");
                break;
        }
        
        if (Health == 0)
            Kill();
    }
    
    public void ApplyStatChange(StatType stat, int amount, StatModifierType modifier)
    {
        string direction = amount >= 0 ? "increased" : "decreased";
        string percentSign = modifier == StatModifierType.Percentage ? "%" : "";
        BattleLog.Write("  " + Name + "'s " + stat + " was " + direction + " by " + Math.Abs(amount) + percentSign + "\n");
            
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
                Health = Math.Min(Health, GetEffectiveMaxHealth());
                break;
            }
            
            case StatType.Armor:
            {
                int change = CalculateStatChange(Armor, BaseArmor, amount, modifier);
                Armor = Math.Max(0, Armor + change); //minimum 0 armor
                break;
            }

            case StatType.Thorns:
            {
                int change = CalculateStatChange(Thorns, BaseThorns, amount, modifier);
                Thorns = Math.Max(0, Thorns + change); //minimum 0 thorns
                break;
            }
        }
    }
    
    public void ApplyHeal(int amount)
    {
        Health += amount;
        Health = Math.Min(Health, GetEffectiveMaxHealth());
        
        BattleLog.Write("  " + Name + " has been healed by " + amount + ", Health = " + Health + "\n");
    }

    private int CalculateStatChange(int currentStat, int baseStat, int amount, StatModifierType type)
    {
        if (type == StatModifierType.Percentage)
            return (int)(baseStat * (amount / 100f));

        return amount;
    }
    
    public void ApplyStatus(StatusType statusType, int stacks)
    {
        if (IsDead || Immunities.Contains(statusType) || statusType == StatusType.None)
            return;
            
        BattleLog.Write("  Applied " + statusType + "(" + stacks + ")" + " to " + Name + "\n");
        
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
        BattleLog.Write("  Cured " + Name + " of " + statusType + "\n");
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
    
    // Comes back to life fresh: base stats, no statuses, and RebirthHealth % of max health.
    // Its move for this turn stays cleared (Kill already did that) so it can't act twice.
    public void Rebirth()
    {
        RebirthsLeft--;
        Reset();
        Statuses = StatusLibrary.GenerateStatusList();
        Health = Math.Max(1, MaxHealth * RebirthHealth / 100);

        BattleLog.Write("  " + Name + " is reborn with " + Health + " HP! (" + RebirthsLeft + " rebirths left)\n");
    }

    // Replaces the buffs this creature gets from auras (called by Battle.RecalculateAuras).
    // Gaining max health from an aura also heals by that much, like getting a real +20 HP.
    // Losing it lowers health only if it's now above the max, and can never kill.
    public void SetAuraBuffs(List<AuraBuff> buffs)
    {
        int oldMaxHealth = GetEffectiveMaxHealth();
        AuraBuffs = buffs;
        int newMaxHealth = GetEffectiveMaxHealth();

        if (IsDead)
            return;

        if (newMaxHealth > oldMaxHealth)
            Health += newMaxHealth - oldMaxHealth;

        Health = Math.Clamp(Health, 1, newMaxHealth);
    }

    public void Kill()
    {
        BattleLog.Write("  " + Name + " has been killed!\n");
        IsDead = true;
        ClearActiveMove();
    }
    
    public void ClearActiveMove()
    {
        ActiveMove = new CreatureMove();
    }
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// MOVES
//******************************************************************************************************
    // The moves this creature actually has (one or both slots can be empty)
    public List<CreatureMove> GetAvailableMoves()
    {
        return new List<CreatureMove> { MoveA, MoveB }
            .Where(move => !move.NoMove)
            .ToList();
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        return
        $"=== {Name} ===\n" +
        $"Health: {Health:N0} / {GetEffectiveMaxHealth():N0} (Base Max: {BaseMaxHealth:N0})\n" +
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
            
        return Name + ": HP(" + Health + "/" + GetEffectiveMaxHealth() + ") - Atk(" + GetEffectiveAttack() +
         ") - Spd(" + GetEffectiveSpeed() + ") - Armor(" + GetEffectiveArmor() + ")" + " - Thorns(" + GetEffectiveThorns() + ")" + GetRebirthString() + GetStatusStrings() + GetAuraStrings();
    }

    public string GetRebirthString()
    {
        if (RebirthsLeft == 0)
            return "";
        return " - Rebirths(" + RebirthsLeft + ")";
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

    public string GetAuraStrings()
    {
        if (AuraBuffs.Count == 0)
            return "";

        return "\n     Auras: " + string.Join(" ", AuraBuffs) + "\n";
    }
//______________________________________________________________________________________________________
}
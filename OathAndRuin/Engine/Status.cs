using System;
using System.Collections.Generic;
using System.Linq;

public class Status
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string               Name                    { get; init; } = "Blank";
    public StatusType           Type                    { get; init; } = StatusType.None;
    public int                  MaxStacks               { get; init; } = 0;
    public int                  MaxDuration             { get; init; } = 0;
    public int                  DamagePerStack          { get; init; } = 0;
    public int                  SpeedBuffPerStack       { get; init; } = 0;
    public int                  AttackBuffPerStack      { get; init; } = 0;
    public int                  ArmorBuffPerStack       { get; init; } = 0;
    public int                  ThornsBuffPerStack      { get; init; } = 0;
    public StatModifierType     Modifier                { get; init; } = StatModifierType.Flat;
    public bool                 StacksAreTurns          { get; init; } = false; // each stack is a turn: one wears off at the end of every turn
    public List<StatusType>     Removes                 { get; init; } = new(); // statuses it cures when it lands (e.g. Burn melts Frostbite)
    public int                  Stacks                  { get; private set; } = 0;
    public int                  CurrentDuration         { get; private set; } = 0;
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
    
    // How much this status changes the given stat per stack (e.g. Bleed: -5 Attack per stack)
    public int GetBuffPerStack(StatType stat)
    {
        switch (stat)
        {
            case StatType.Attack:   return AttackBuffPerStack;
            case StatType.Speed:    return SpeedBuffPerStack;
            case StatType.Armor:    return ArmorBuffPerStack;
            case StatType.Thorns:   return ThornsBuffPerStack;
            default:                return 0;
        }
    }

    public int GetDamage()
    {
        return DamagePerStack * Stacks;
    }
    
    public void DecrementTurn()
    {
        if (StacksAreTurns)
        {
            Stacks--;
            return;
        }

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
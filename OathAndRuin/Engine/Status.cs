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

    // Changes to how this status works on this one creature (ModifyStatus actions, e.g. Lingering Poison).
    // Ones from moves and abilities stay for good, even while the creature doesn't have the status.
    // Ones from auras are worked out again every time auras are recalculated.
    public int                  ExtraDamagePercent      { get; private set; } = 0;     // 100 = double damage
    public bool                 Incurable               { get; private set; } = false;  // cures and other statuses can't remove it
    public bool                 Permanent               { get; private set; } = false;  // never wears off on its own
    private int                 auraExtraDamagePercent  = 0;
    private bool                auraIncurable           = false;
    private bool                auraPermanent           = false;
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
        return DamagePerStack * Stacks * GetDamagePercent() / 100;
    }

    // How hard this status hits this creature: 100 normally, 200 after "Poison deals double damage"
    public int GetDamagePercent()
    {
        return Math.Max(0, 100 + ExtraDamagePercent + auraExtraDamagePercent);
    }

    public bool CanBeCured()
    {
        return !Incurable && !auraIncurable;
    }

    public bool NeverWearsOff()
    {
        return Permanent || auraPermanent;
    }

    // A lasting change from a move or ability. Extra damage adds up; the rules, once on, stay on.
    public void Modify(int extraDamagePercent, bool incurable, bool permanent)
    {
        ExtraDamagePercent += extraDamagePercent;
        Incurable = Incurable || incurable;
        Permanent = Permanent || permanent;
    }

    // Replaces the changes that come from auras (called whenever auras are recalculated)
    public void SetAuraModifiers(int extraDamagePercent, bool incurable, bool permanent)
    {
        auraExtraDamagePercent = extraDamagePercent;
        auraIncurable = incurable;
        auraPermanent = permanent;
    }

    public void DecrementTurn()
    {
        if (NeverWearsOff())
            return;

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
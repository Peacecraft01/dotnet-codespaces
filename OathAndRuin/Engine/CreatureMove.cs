using System;
using System.Collections.Generic;
using System.Linq;

public class CreatureMove
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string           Name            { get; private set; } = "Empty";
    public TargetType       Target          { get; private set; } = TargetType.None;
    public List<Action>     Actions         { get; private set; } = new List<Action>();
    public int              Priority        { get; private set; } = 0;
    public bool             NoMove          { get; private set; } = false;
    public int              Uses            { get; private set; } = 0;     // uses per battle, 0 = no limit
    public int              Cooldown        { get; private set; } = 0;     // turns to wait after using it, 0 = none
    public bool             StartsOnCooldown { get; private set; } = false; // must wait out the cooldown before the first use too

    public bool             HasUseLimit     => Uses > 0;
//______________________________________________________________________________________________________
    
//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public CreatureMove(string name, TargetType target, List<Action> actions, int priority,
                        int uses = 0, int cooldown = 0, bool startsOnCooldown = false)
    {
        Name    = name;
        Target  = target;
        Actions = actions;
        Priority = priority;
        Uses    = uses;
        Cooldown = cooldown;
        StartsOnCooldown = startsOnCooldown;
    }
    
    public CreatureMove()
    {
        NoMove = true;
    }
    
    public ElementType GetElementType()
    {
        foreach (Action action in Actions)
        {
            if (action.Element != ElementType.Neutral)
                return action.Element;
        }
        return ElementType.Neutral;
    }
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    // The move's limits in words, e.g. "3 uses per battle, cooldown 2 turns, starts on cooldown".
    // Empty if the move has no limits.
    public string GetLimitText()
    {
        List<string> parts = new();

        if (HasUseLimit)
            parts.Add(Uses + (Uses == 1 ? " use" : " uses") + " per battle");

        if (Cooldown > 0)
            parts.Add("cooldown " + Cooldown + (Cooldown == 1 ? " turn" : " turns"));

        if (Cooldown > 0 && StartsOnCooldown)
            parts.Add("starts on cooldown");

        return string.Join(", ", parts);
    }

    public override string ToString()
    {
        return Describe();
    }

    // The move in words. If the creature's Attack is given, damage shows as real numbers.
    public string Describe(int? attack = null, int extraHits = 0)
    {
        string description = Name + "\n";

        if (GetLimitText() != "")
            description += "  [" + GetLimitText() + "]\n";

        foreach (Action action in Actions)
        {
            description += "  " + action.Describe(attack, extraHits) + "\n";
        }

        return description;
    }
//______________________________________________________________________________________________________
}
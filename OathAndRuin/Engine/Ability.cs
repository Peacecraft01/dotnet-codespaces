using System;
using System.Collections.Generic;
using System.Linq;

public class Ability
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                       Name            { get; set; } = "None";
    public TriggerType                  Trigger         { get; set; } = TriggerType.None;
    public TargetType                   Target          { get; set; } = TargetType.None;
    public List<Action>                 Actions         { get; set; } = new();
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Ability(string name, TriggerType trigger, TargetType target, List<Action> actions)
    {
        Name    = name;
        Trigger = trigger;
        Target  = target;
        Actions = actions;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    // e.g. "Divine Presence (Aura)"
    public string GetTitle()
    {
        return Name + " (" + Trigger + ")";
    }

    public override string ToString()
    {
        string description = GetTitle() + "\n";

        foreach (Action action in Actions)
            description += "  " + action.ToString() + "\n";

        return description;
    }
//______________________________________________________________________________________________________
}
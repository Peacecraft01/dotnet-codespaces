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
//______________________________________________________________________________________________________
    
//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public CreatureMove(string name, TargetType target, List<Action> actions, int priority)
    {
        Name    = name;
        Target  = target;
        Actions = actions;
        Priority = priority;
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
    public override string ToString()
    {
        string description = Name + "\n";

        foreach (Action action in Actions)
        {
            description += "  " + action.ToString() + "\n";
        }

        return description;
    }
//______________________________________________________________________________________________________
}
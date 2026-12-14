using System;
using System.Collections.Generic;
using System.Linq;

// A one-off card played from the hand during the Creature Set Phase. It only affects the
// player's own creatures (one chosen ally, or all of them), then it's gone.
public class ActionCard : Card
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public TargetType           Target          { get; private set; } = TargetType.None;   // SingleAlly or AllAllies
    public List<Action>         Actions         { get; private set; } = new();
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public ActionCard(string name, TargetType target, List<Action> actions)
    {
        Name    = name;
        Target  = target;
        Actions = actions;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    // True if the player picks which creature it goes on (otherwise it hits all their creatures)
    public bool NeedsTarget()
    {
        return Target == TargetType.SingleAlly;
    }

    // What the card does, one line per action, e.g. "+30 Attack to target ally"
    public List<string> DescribeActions()
    {
        return Actions.Select(action => action.Describe()).ToList();
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        return ToShortString();
    }

    // e.g. "Sharpen Fangs (Action) - +30 Attack to target ally"
    public override string ToShortString()
    {
        return $"{Name} (Action) - {string.Join("; ", DescribeActions()).Replace("\n ", "")}";
    }

    public override string ToCardString()
    {
        const int width = 42;
        string border = "+" + new string('-', width) + "+";

        string title = Name.ToUpper() + " (ACTION)";
        string centered = new string(' ', Math.Max(0, (width - title.Length) / 2)) + title;

        string output = border + "\n";
        output += "|" + centered.PadRight(width) + "|\n";
        output += border + "\n";

        foreach (string line in DescribeActions().SelectMany(text => text.Split('\n')))
            output += "|  " + line.TrimEnd().PadRight(width - 2) + "|\n";

        output += border + "\n";
        return output;
    }
//______________________________________________________________________________________________________
}

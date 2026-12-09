using System;
using System.Collections.Generic;
using System.Linq;

// A stat change that only lasts a few turns (a StatChange action with a Duration).
// It's never added to the stat itself: it's counted on top while it lasts (like an aura),
// so when it runs out there's nothing to undo, it just stops being counted.
public class TimedBuff
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public StatType             Stat            { get; private set; }
    public int                  Amount          { get; private set; }   // always flat (percentages are worked out when applied)
    public int                  TurnsLeft       { get; private set; }   // counts down at the end of each turn
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public TimedBuff(StatType stat, int amount, int turns)
    {
        Stat        = stat;
        Amount      = amount;
        TurnsLeft   = turns;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    // One turn has passed. Returns true if the buff has now run out.
    public bool CountDown()
    {
        TurnsLeft--;
        return TurnsLeft <= 0;
    }

    // e.g. "+30 Attack (2 turns)"
    public override string ToString()
    {
        string sign = Amount >= 0 ? "+" : "";
        string turns = TurnsLeft == 1 ? "1 turn" : TurnsLeft + " turns";
        return $"{sign}{Amount} {Stat} ({turns})";
    }
//______________________________________________________________________________________________________
}

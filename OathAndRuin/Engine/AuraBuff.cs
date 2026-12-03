using System;
using System.Collections.Generic;
using System.Linq;

// A stat buff (or debuff) a creature is currently getting from another creature's aura.
// These are recalculated from scratch after every action, so they disappear as soon as
// the aura's creature dies or a condition stops being true.
public class AuraBuff
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string               AuraName        { get; private set; }
    public StatType             Stat            { get; private set; }
    public int                  Amount          { get; private set; }
    public StatModifierType     Modifier        { get; private set; }
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public AuraBuff(string auraName, StatType stat, int amount, StatModifierType modifier)
    {
        AuraName    = auraName;
        Stat        = stat;
        Amount      = amount;
        Modifier    = modifier;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        string sign = Amount >= 0 ? "+" : "";
        string percentSign = Modifier == StatModifierType.Percentage ? "%" : "";
        return AuraName + "(" + sign + Amount + percentSign + " " + Stat + ")";
    }
//______________________________________________________________________________________________________
}

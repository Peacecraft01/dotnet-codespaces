using System;
using System.Collections.Generic;
using System.Linq;

// How well each attacking element does against each defending element.
// A creature can have two elements, and each one counts separately:
//
//   strong against one of its elements      125%  Super effective
//   strong against both                     150%  Extremely effective
//   weak against one                         75%  Not very effective
//   weak against both                        50%  Extremely ineffective
//   strong against one, weak against other  100%  (they cancel out)
public static class TypeChart
{
    public const int StepPercent = 25;   // how much each strong (+) or weak (-) matchup changes damage

    // Attacking element -> the elements it's strong against, and the ones it's weak against.
    // Elements that aren't listed take normal damage.
    private static readonly Dictionary<ElementType, (ElementType[] StrongAgainst, ElementType[] WeakAgainst)> Chart = new()
    {
        //                      Strong against                                                          Weak against
        [ElementType.Fire]     = (new[] { ElementType.Grass, ElementType.Ice, ElementType.Steel },               new ElementType[0]),
        [ElementType.Water]    = (new[] { ElementType.Rock, ElementType.Ground, ElementType.Fire },              new ElementType[0]),
        [ElementType.Grass]    = (new[] { ElementType.Rock, ElementType.Ground, ElementType.Water },             new ElementType[0]),
        [ElementType.Electric] = (new[] { ElementType.Water, ElementType.Ice, ElementType.Steel },                new ElementType[0]),
        [ElementType.Ice]      = (new[] { ElementType.Grass, ElementType.Ground },                               new ElementType[0]),
        [ElementType.Rock]     = (new[] { ElementType.Fire, ElementType.Poison },                                new ElementType[0]),
        [ElementType.Ground]   = (new[] { ElementType.Electric, ElementType.Fire, ElementType.Poison, ElementType.Steel }, new ElementType[0]),
        [ElementType.Poison]   = (new[] { ElementType.Grass },                                                   new ElementType[0]),
        [ElementType.Steel]    = (new[] { ElementType.Ice, ElementType.Poison, ElementType.Rock },               new ElementType[0]),
    };

    // +1 if the attack is strong against this one element, -1 if weak, 0 if normal
    public static int GetMatchup(ElementType attacking, ElementType defending)
    {
        if (!Chart.TryGetValue(attacking, out var row))
            return 0;
        if (row.StrongAgainst.Contains(defending))
            return 1;
        if (row.WeakAgainst.Contains(defending))
            return -1;
        return 0;
    }

    // The damage % an attack of this element does to a creature with these elements (100 = normal)
    public static int GetDamagePercent(ElementType attacking, IEnumerable<ElementType> defending)
    {
        return 100 + StepPercent * defending.Sum(element => GetMatchup(attacking, element));
    }

    // e.g. "Super effective" for 125%. Empty for normal damage.
    public static string Describe(int damagePercent)
    {
        if (damagePercent >= 100 + 2 * StepPercent) return "Extremely effective";
        if (damagePercent > 100)                    return "Super effective";
        if (damagePercent <= 100 - 2 * StepPercent) return "Extremely ineffective";
        if (damagePercent < 100)                    return "Not very effective";
        return "";
    }
}

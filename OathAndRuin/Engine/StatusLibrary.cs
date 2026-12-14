using System;
using System.Collections.Generic;
using System.Linq;

public static class StatusLibrary
{
    public static List<Status> GenerateStatusList()
    {
        return new List<Status>
        {
            new Status
            {
                Name = "Burn",
                Type = StatusType.Burn,
                MaxStacks = 1,
                MaxDuration = 5,
                DamagePerStack = 50,
                AttackBuffPerStack = -25,
                Modifier = StatModifierType.Percentage
            },
            new Status
            {
                Name = "Poison",
                Type = StatusType.Poison,
                MaxStacks = 9999,
                MaxDuration = 9999,
                DamagePerStack = 1
            },
            new Status
            {
                Name = "Paralyze",
                Type = StatusType.Paralyze,
                MaxStacks = 1,
                MaxDuration = 3,
                SpeedBuffPerStack = -50,
                Modifier = StatModifierType.Percentage
            },
            new Status
            {
                Name = "Bleed",
                Type = StatusType.Bleed,
                MaxStacks = 99,
                MaxDuration = 9999,
                DamagePerStack = 5,
                AttackBuffPerStack = -5
            },
            new Status
            {
                Name = "Frostbite",
                Type = StatusType.Frostbite,
                MaxStacks = 99,
                MaxDuration = 9999,
                DamagePerStack = 5,
                SpeedBuffPerStack = -5
            },
            new Status
            {
                // Drops speed to 0 so the creature acts last. Lasts for the rest of the turn
                // it's applied AND all of the next turn, so it matters even if the target already acted.
                Name = "Freeze",
                Type = StatusType.Freeze,
                MaxStacks = 1,
                MaxDuration = 2,
                SpeedBuffPerStack = -999
            },
            new Status
            {
                // Enemies' single-target moves hit this creature instead, until the end of the turn
                Name = "Taunt",
                Type = StatusType.Taunt,
                MaxStacks = 1,
                MaxDuration = 1
            },
            new Status
            {
                // Enemies can't pick this creature as the target of a move, and moves already aimed
                // at it fizzle. Random and all-enemy moves still hit it.
                // 1 stack = the rest of this turn, 2 = this turn and the next, and so on.
                Name = "Elusive",
                Type = StatusType.Elusive,
                MaxStacks = 99,
                MaxDuration = 9999,
                StacksAreTurns = true
            },
            new Status
            {
                Name = "Blocking",
                Type = StatusType.Blocking,
                MaxStacks = 99,
                MaxDuration = 1,
                ArmorBuffPerStack = 50
            }
        };
    }
}
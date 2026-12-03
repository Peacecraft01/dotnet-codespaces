using System;
using System.Collections.Generic;
using System.Linq;

// An ability that has been triggered during battle and is waiting its turn to go off
public class TriggeredAbility
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public BattleCreature       Owner           { get; private set; }
    public Ability              Ability         { get; private set; }
    public BattleCreature?      Attacker        { get; private set; } // only set for Attacked triggers
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public TriggeredAbility(BattleCreature owner, Ability ability, BattleCreature? attacker)
    {
        Owner       = owner;
        Ability     = ability;
        Attacker    = attacker;
    }
//______________________________________________________________________________________________________
}

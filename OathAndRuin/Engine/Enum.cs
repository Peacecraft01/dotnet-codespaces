using System;
using System.Collections.Generic;
using System.Linq;

public enum EffectType
{
    Damage,
    StatChange,
    Heal,
    ApplyStatus,
    CureStatus,
    DrawCards,
    DiscardCards,
    CreateCard,
    HitCountChange,     // a move's damage hits one more (or fewer) times from now on, e.g. Heat Rising
    ResetStat,          // a stat goes back to the creature's original value, e.g. Renew
    ModifyStatus,       // changes how a status works on the target: more damage, can't be cured, never wears off
    Kill,               // kills the target outright, ignoring its HP, Armor and Blocking (e.g. Final Blow)
    None
}

// Which player a card effect (DrawCards, DiscardCards) affects
public enum PlayerTargetType
{
    Self,       // the player who owns the creature using the action
    Enemy,
    Both
}

public enum TargetType
{
    Self,
    SingleAlly,
    SingleOtherAlly,
    SingleEnemy,
    Anyone,
    RandomAlly,
    RandomOtherAlly,
    RandomEnemy,
    AllAllies,
    AllOtherAllies,
    AllEnemies,
    AllOthers,
    All,
    Attacker,
    None
}

public enum StatType
{
    MaxHealth,
    Attack,
    Speed,
    Armor,
    Thorns,
    None
}

public enum StatModifierType
{
    Percentage,
    Flat,
    None
}

public enum StatusType
{
    Burn,
    Poison,
    Paralyze,
    Bleed,
    Frostbite,
    Freeze,
    Blocking,
    Taunt,      // single-target moves from enemies hit this creature instead (e.g. Whirlpool)
    Elusive,    // enemies can't pick it as a target; each stack is one turn (e.g. Return to the Shadows)
    None
}

public enum ElementType
{
    Neutral,
    Fire,
    Water,
    Ice,
    Electric,
    Grass,
    Rock,
    Ground,
    Poison,
    Steel,
    Flying,
    Dragon,
    None
}

public enum TribeType
{
    Elemental,
    Machine,
    Human,
    Turret,
    Beast,
    Totem,
    None
}

// Where a DiscardCards action takes cards from
public enum CardSource
{
    Hand,
    Deck
}

// Which kind of card a DiscardCards action can pick (Any = either)
public enum CardKind
{
    Any,
    Creature,
    Action
}

// Where a CreateCard action puts the new card
public enum CardDestination
{
    Hand,       // reliable, but has to be set during a later Creature Set Phase (burned if the hand is full)
    Field       // instant, but only into an empty zone; fizzles if every zone is taken
}

public enum MoveSlot
{
    A,
    B,
    Force,
    Either
}

public enum CreatureState
{
    FullHealth,
    BelowHalfHealth,
    None
}

public enum ConditionSubject
{
    Target,
    Actor
}

public enum DamageSource
{
    Attack,
    Status,
    Thorns,
    TriggeredAction
}

public enum TriggerType
{
    Attacked,
    EndOfTurn,
    EndOfFirstTurn, // the end of the first turn the creature is on the field (once only)
    OnEnter,        // the moment the creature is set on the field (or appears on it)
    OnOwnDeath,
    OnAllyDeath,
    OnEnemyDeath,
    Aura,           // not a real trigger: an always-on buff while the creature is alive
    None
}

// What the battle is waiting for. Whoever runs the game (console, web, Unity) checks this
// to know which choices to ask the player for next.
public enum BattlePhase
{
    NotStarted,     // call StartMatch
    SetCreatures,   // call SetCreature as many times as wanted, then FinishSetPhase
    ChooseMoves,    // call ChooseMove for each creature, then ResolveTurn
    Resolving,      // the turn is being played out step by step (ResolveTurnStepByStep)
    GameOver        // someone lost (or both did, which is a draw)
}

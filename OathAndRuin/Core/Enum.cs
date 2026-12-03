public enum EffectType
{
    Damage,
    StatChange,
    Heal,
    ApplyStatus,
    CureStatus,
    DrawCards,
    DiscardCards,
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
    None
}

public enum ElementType
{
    Neutral,
    Fire,
    Water,
    Ice,
    Earth,
    Forest,
    Electric,
    None
}

public enum TribeType
{
    Elemental,
    None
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
    OnOwnDeath,
    OnAllyDeath,
    OnEnemyDeath,
    Aura,           // not a real trigger: an always-on buff while the creature is alive
    None
}
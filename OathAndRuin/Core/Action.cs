public class Action
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public EffectType           Effect              { get; init; } = EffectType.None;
    public TargetType           Target              { get; init; } = TargetType.None;
    public ElementType          Element             { get; init; } = ElementType.Neutral;
    public int                  Amount              { get; init; } = 0;
    public int                  HitCount            { get; init; } = 1;
    public bool                 RetargetEachHit     { get; init; } = false;
    public StatType             Stat                { get; init; } = StatType.None;
    public StatModifierType     Modifier            { get; init; } = StatModifierType.None;
    public StatusType           Status              { get; init; } = StatusType.None;
    public int                  StatusStacks        { get; init; } = 0;
    public int                  StatusChance        { get; init; } = 0;
    public List<StatusType>     CureStatuses        { get; init; } = new();
    public PlayerTargetType     Player              { get; init; } = PlayerTargetType.Self;
    public int                  CritChance          { get; init; } = 0;
    public int                  CritMultiplier      { get; init; } = 0;
    public bool                 IsPiercing          { get; init; } = false;
    public ElementType          CondElement         { get; init; } = ElementType.None;
    public StatusType           CondStatus          { get; init; } = StatusType.None;
    public CreatureState        CondState           { get; init; } = CreatureState.None;
    public TribeType            CondTribe           { get; init; } = TribeType.None;
    public ConditionSubject     CondSubject         { get; init; } = ConditionSubject.Target;
    public int?                 CondFailAmount      { get; init; } = null;
    public int                  DamagePerStatusStack { get; init; } = 0;
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        string text;

        switch (Effect)
        {
            case EffectType.Damage:
            {
                string elementText = Element == ElementType.Neutral
                    ? ""
                    : $"{Element} ";

                text = $"Deal {Amount}% {elementText}damage {GetTargetText()}";

                if (DamagePerStatusStack != 0 && CondStatus != StatusType.None)
                    text += $" (+{DamagePerStatusStack}% per {CondStatus} stack)";

                if (HitCount > 1)
                    text += $" ({HitCount} hits)";

                if (IsPiercing)
                    text += " (Piercing)";

                if (Status != StatusType.None && StatusChance > 0)
                    text += $"\n  {StatusChance}% chance to apply {StatusStacks} {Status}";

                if (CritChance > 0)
                    text += $"\n  {CritChance}% crit chance ({CritMultiplier}% damage)";

                break;
            }

            case EffectType.Heal:
                text = $"Heal {GetTargetText()} for {Amount} HP";
                break;

            case EffectType.StatChange:
                text = GetStatChangeText();
                break;

            case EffectType.ApplyStatus:
                text = $"Apply {StatusStacks} {Status} {GetTargetText()} " +
                       $"({StatusChance}% chance)";
                break;
                
            case EffectType.CureStatus:
                text = $"Cure {string.Join(", ", CureStatuses)} {GetTargetText()}";
                break;

            case EffectType.DrawCards:
                text = $"{GetPlayerText("draw", "draws")} {GetCardCountText()}";
                break;

            case EffectType.DiscardCards:
                text = $"{GetPlayerText("discard", "discards")} {GetCardCountText()} at random";
                break;

            default:
                text = "Unknown action";
                break;
        }

        // Applies to any effect that can repeat
        if (HitCount > 1 && Effect != EffectType.Damage)
            text += $" ({HitCount} times)";

        return text;
    }

    private string GetStatChangeText()
    {
        string sign = Amount >= 0 ? "+" : "";

        string value = Modifier == StatModifierType.Percentage
            ? $"{sign}{Amount}%"
            : $"{sign}{Amount}";

        return $"{value} {Stat} {GetTargetText()}";
    }

    // Card effects affect a player's hand instead of creatures, so they ignore Target
    public bool IsCardEffect()
    {
        return Effect is EffectType.DrawCards or EffectType.DiscardCards;
    }

    // e.g. "Draw", "Enemy draws", "Both players draw"
    private string GetPlayerText(string verb, string verbForOnePlayer)
    {
        switch (Player)
        {
            case PlayerTargetType.Enemy:    return $"Enemy {verbForOnePlayer}";
            case PlayerTargetType.Both:     return $"Both players {verb}";
            default:                        return char.ToUpper(verb[0]) + verb.Substring(1);
        }
    }

    private string GetCardCountText()
    {
        return Amount == 1 ? "1 card" : $"{Amount} cards";
    }

    private string GetTargetText()
    {
        switch (Target)
        {
            case TargetType.Self:
                return "to self";

            case TargetType.SingleAlly:
                return "to target ally";

            case TargetType.SingleOtherAlly:
                return "to another ally";

            case TargetType.SingleEnemy:
                return "to target enemy";

            case TargetType.Anyone:
                return "to target creature";

            case TargetType.AllAllies:
                return "to all allies";

            case TargetType.AllOtherAllies:
                return "to all other allies";

            case TargetType.AllEnemies:
                return "to all enemies";

            case TargetType.AllOthers:
                return "to all other creatures";

            case TargetType.All:
                return "to all creatures";

            default:
                return "";
        }
    }
//______________________________________________________________________________________________________
}
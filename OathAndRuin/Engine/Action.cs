using System;
using System.Collections.Generic;
using System.Linq;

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
    public string               Creature            { get; init; } = "";     // CreateCard: the creature's Name
    public string               Move                { get; init; } = "";     // HitCountChange: the move's Name ("" = every damaging move)
    public CardDestination      Destination         { get; init; } = CardDestination.Hand;
    public CardSource           From                { get; init; } = CardSource.Hand;   // DiscardCards: the hand or the deck
    public CardKind             CardKind            { get; init; } = CardKind.Any;      // DiscardCards: only this kind of card
    public ElementType          CardElement         { get; init; } = ElementType.None;  // DiscardCards: only creatures of this element
    public TribeType            CardTribe           { get; init; } = TribeType.None;    // DiscardCards: only creatures of this tribe
    public int                  CritChance          { get; init; } = 0;
    public int                  CritMultiplier      { get; init; } = 0;
    public bool                 IsPiercing          { get; init; } = false;
    public bool                 Incurable           { get; init; } = false;  // ModifyStatus: the status can't be cured
    public bool                 Permanent           { get; init; } = false;  // ModifyStatus: the status never wears off
    public bool                 FlatDamage          { get; init; } = false;  // Amount is exact damage, not a % of Attack
    public ElementType          CondElement         { get; init; } = ElementType.None;
    public StatusType           CondStatus          { get; init; } = StatusType.None;
    public CreatureState        CondState           { get; init; } = CreatureState.None;
    public TribeType            CondTribe           { get; init; } = TribeType.None;
    public ConditionSubject     CondSubject         { get; init; } = ConditionSubject.Target;
    public int?                 CondFailAmount      { get; init; } = null;
    public int                  DamagePerStatusStack { get; init; } = 0;
    public int                  Duration            { get; init; } = 0;      // StatChange: turns it lasts, 0 = for good
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        return Describe();
    }

    // The action in words. If the attacker's Attack is given, damage is shown as the real number
    // ("Deal 230 damage") instead of a percentage ("Deal 100% damage"). extraHits is what a creature
    // on the field has gained for this move (HitCountChange), so "(4 hits)" shows its real hit count.
    public string Describe(int? attack = null, int extraHits = 0)
    {
        string text;

        switch (Effect)
        {
            case EffectType.Damage:
            {
                string elementText = Element == ElementType.Neutral
                    ? ""
                    : $"{Element} ";

                string unit = FlatDamage ? "" : "%";
                bool hasStackBonus = DamagePerStatusStack != 0 && CondStatus != StatusType.None;

                if (hasStackBonus && Amount == 0)
                {
                    // e.g. "Deal 10 Poison damage per Poison stack to target enemy"
                    text = $"Deal {DamagePerStatusStack}{unit} {elementText}damage per {CondStatus} stack {GetTargetText()}";
                }
                else
                {
                    string damageText = FlatDamage ? Amount.ToString()
                                      : attack == null ? Amount + "%"
                                      : (attack.Value * Amount / 100).ToString();
                    text = $"Deal {damageText} {elementText}damage {GetTargetText()}";

                    if (hasStackBonus)
                        text += $" (+{DamagePerStatusStack}{unit} per {CondStatus} stack)";
                }

                int hits = Math.Max(1, HitCount + extraHits);
                if (hits > 1)
                    text += $" ({hits} hits)";

                if (IsPiercing)
                    text += " (Piercing)";

                if (Status != StatusType.None && StatusChance > 0)
                    text += $"\n  {StatusChance}% chance to apply {StatusStacks} {Status}{GetRemovesText(", ", true)}";

                if (CritChance > 0)
                    text += $"\n  {CritChance}% crit chance ({CritMultiplier}% damage)";

                break;
            }

            case EffectType.Heal:
            {
                string healTarget = Target == TargetType.Self ? "itself" : GetTargetName();

                if (Modifier == StatModifierType.Percentage && Amount >= 100)
                    text = $"Fully heal {healTarget}";
                else if (Modifier == StatModifierType.Percentage)
                    text = $"Heal {healTarget} for {Amount}% of max HP";
                else
                    text = $"Heal {healTarget} for {Amount} HP";
                break;
            }

            case EffectType.StatChange:
                text = GetStatChangeText();
                break;

            case EffectType.ResetStat:
            {
                // e.g. "Reset target ally's Attack to its original value"
                string whose = Target == TargetType.Self ? "its" : GetTargetName() + "'s";
                text = $"Reset {whose} {Stat} to its original value";
                break;
            }

            // e.g. "Become Elusive for this turn" or "Make target ally Elusive for 2 turns"
            case EffectType.ApplyStatus when Status == StatusType.Elusive:
            {
                string turns = StatusStacks == 1 ? "this turn" : $"{StatusStacks} turns";
                string chance = StatusChance < 100 ? $"{StatusChance}% chance" : "";
                string notes = chance + GetRemovesText(chance == "" ? "" : ", ", false);
                notes = notes == "" ? "" : $" ({notes})";
                text = Target == TargetType.Self
                    ? $"Become Elusive for {turns}{notes}"
                    : $"Make {GetTargetName()} Elusive for {turns}{notes}";
                break;
            }

            // e.g. "Poison deals double damage to all enemies", "Target enemy can't be cured of Poison"
            case EffectType.ModifyStatus:
            {
                string who = GetTargetName();
                List<string> parts = new();

                if (Amount != 0)
                {
                    string howMuch = Amount == 100 ? "double" : Amount == 200 ? "triple"
                                   : Amount > 0 ? $"+{Amount}%" : $"{Amount}%";
                    parts.Add($"{Status} deals {howMuch} damage to {who}");
                }
                if (Incurable)
                    parts.Add($"{Capitalize(who)} can't be cured of {Status}");
                if (Permanent)
                    parts.Add($"{Status} never wears off {who}");

                text = string.Join("\n  ", parts);
                break;
            }

            case EffectType.ApplyStatus:
                text = $"Apply {StatusStacks} {Status} {GetTargetText()} " +
                       $"({StatusChance}% chance{GetRemovesText(", ", false)})";
                break;
                
            case EffectType.CureStatus:
            {
                // e.g. "Cure target ally of Burn, Poison" or "Cure itself of Bleed"
                string cureTarget = Target == TargetType.Self ? "itself" : GetTargetName();
                text = $"Cure {cureTarget} of {string.Join(", ", CureStatuses)}";
                break;
            }

            case EffectType.HitCountChange:
            {
                // e.g. "Plume gains 1 hit" or "Every attack loses 1 hit for all enemies"
                string moveName = Move == "" ? "Every attack" : Move;
                string verb = Amount >= 0 ? "gains" : "loses";
                string hits = Math.Abs(Amount) == 1 ? "hit" : "hits";
                string forWho = Target == TargetType.Self ? "" : " for " + GetTargetName();
                text = $"{moveName} {verb} {Math.Abs(Amount)} {hits}{forWho}";
                break;
            }

            // e.g. "Instantly kill target enemy"
            case EffectType.Kill:
                text = $"Instantly kill {GetTargetName()}";
                break;

            case EffectType.DrawCards:
                text = $"{GetPlayerText("draw", "draws")} {GetCardCountText()}";
                break;

            // e.g. "Enemy discards 2 cards at random", "Enemy discards 1 Fire creature card at random",
            //      "Enemy discards 2 cards at random from their deck"
            case EffectType.DiscardCards:
            {
                string from = From != CardSource.Deck ? ""
                            : Player == PlayerTargetType.Self ? " from your deck" : " from their deck";
                text = $"{GetPlayerText("discard", "discards")} {GetCardCountText()} at random{from}";
                break;
            }

            case EffectType.CreateCard:
                text = GetCreateCardText();
                break;

            default:
                text = "Unknown action";
                break;
        }

        // Applies to any effect that can repeat
        if (HitCount > 1 && Effect != EffectType.Damage)
            text += $" ({HitCount} times)";

        string conditionText = GetConditionText();
        if (conditionText != "")
            text += $"\n  {conditionText}";

        return text;
    }

    public bool HasConditions()
    {
        return CondElement != ElementType.None
            || CondStatus  != StatusType.None
            || CondState   != CreatureState.None
            || CondTribe   != TribeType.None;
    }

    // Describes the action's conditions, e.g.
    //   "Only if the target has Poison"
    //   "If the target is below half health; otherwise 80% damage"
    //   "Only affects targets that are Elemental"
    // Returns "" if the action has no conditions.
    private string GetConditionText()
    {
        if (!HasConditions())
            return "";

        // ApplyStatus and CureStatus don't use Amount, so with a CondFailAmount
        // they happen either way and the condition changes nothing
        bool usesAmount = Effect is not (EffectType.ApplyStatus or EffectType.CureStatus);
        if (CondFailAmount != null && !usesAmount)
            return "";

        // Who the condition is checked on. Card actions always check the creature using them.
        bool checksActor = CondSubject == ConditionSubject.Actor || IsCardEffect() || Target == TargetType.Self;
        bool checksGroup = !checksActor && Target is TargetType.AllAllies or TargetType.AllOtherAllies
                                                  or TargetType.AllEnemies or TargetType.AllOthers or TargetType.All;

        if (checksGroup)
        {
            string groupConditions = GetConditionPhrase(plural: true);

            if (CondFailAmount == null)
                return $"Only affects targets that {groupConditions}";
            return $"Full effect on targets that {groupConditions}; others get {GetAmountText(CondFailAmount.Value)}";
        }

        string subject = checksActor ? "this creature" : "the target";
        string conditions = GetConditionPhrase(plural: false);

        if (CondFailAmount == null)
            return $"Only if {subject} {conditions}";
        return $"If {subject} {conditions}; otherwise {GetAmountText(CondFailAmount.Value)}";
    }

    // What has to be true for a single-target action, e.g. "the target is below half health"
    public string GetConditionRequirement()
    {
        bool checksActor = CondSubject == ConditionSubject.Actor || IsCardEffect() || Target == TargetType.Self;
        string subject = checksActor ? "this creature" : "the target";
        return $"{subject} {GetConditionPhrase(plural: false)}";
    }

    // e.g. "is Grass and has Poison" (or "are Grass and have Poison" for groups)
    private string GetConditionPhrase(bool plural)
    {
        string isOrAre = plural ? "are" : "is";
        string hasOrHave = plural ? "have" : "has";
        List<string> parts = new();

        if (CondElement != ElementType.None)
            parts.Add($"{isOrAre} {CondElement}");

        if (CondTribe != TribeType.None)
            parts.Add($"{isOrAre} {CondTribe}");

        if (CondStatus != StatusType.None)
            parts.Add($"{hasOrHave} {CondStatus}");

        if (CondState == CreatureState.FullHealth)
            parts.Add($"{isOrAre} at full health");
        else if (CondState == CreatureState.BelowHalfHealth)
            parts.Add($"{isOrAre} below half health");

        return string.Join(" and ", parts);
    }

    // How an amount reads for this effect, e.g. "80% damage", "75 HP", "-10 Attack", "2 cards"
    private string GetAmountText(int amount)
    {
        switch (Effect)
        {
            case EffectType.Damage:
                return FlatDamage ? $"{amount} damage" : $"{amount}% damage";

            case EffectType.Heal:
                return Modifier == StatModifierType.Percentage ? $"{amount}% of max HP" : $"{amount} HP";

            case EffectType.StatChange:
            {
                string sign = amount >= 0 ? "+" : "";
                string percentSign = Modifier == StatModifierType.Percentage ? "%" : "";
                return $"{sign}{amount}{percentSign} {Stat}";
            }

            case EffectType.DrawCards:
            case EffectType.DiscardCards:
                return amount == 1 ? "1 card" : $"{amount} cards";

            default:
                return amount.ToString();
        }
    }

    private string GetStatChangeText()
    {
        string sign = Amount >= 0 ? "+" : "";

        string value = Modifier == StatModifierType.Percentage
            ? $"{sign}{Amount}%"
            : $"{sign}{Amount}";

        string forHowLong = Duration == 1 ? " this turn"
                          : Duration > 1 ? $" for {Duration} turns"
                          : "";

        return $"{value} {Stat} {GetTargetText()}{forHowLong}";
    }

    // Card effects affect a player's hand instead of creatures, so they ignore Target
    public bool IsCardEffect()
    {
        return Effect is EffectType.DrawCards or EffectType.DiscardCards or EffectType.CreateCard;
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

    // e.g. "Add 2 Turret cards to your hand"
    //      "Summon 1 Turret onto your field (fizzles if no zone is empty)"
    private string GetCreateCardText()
    {
        string whose = Player switch
        {
            PlayerTargetType.Enemy  => "the enemy's",
            PlayerTargetType.Both   => "each player's",
            _                       => "your"
        };

        if (Destination == CardDestination.Field)
        {
            string creatures = Amount == 1 ? Creature : $"{Creature}s";
            return $"Summon {Amount} {creatures} onto {whose} field (fizzles if no zone is empty)";
        }

        string cards = Amount == 1 ? "card" : "cards";
        return $"Add {Amount} {Creature} {cards} to {whose} hand";
    }

    // e.g. "2 cards", "1 Fire creature card", "3 Action cards"
    private string GetCardCountText()
    {
        return $"{Amount} {GetCardTypeText(Amount != 1)}";
    }

    // e.g. "cards", "Fire creature card", "Action cards"
    public string GetCardTypeText(bool plural)
    {
        string kind = CardKind == CardKind.Action ? "Action card"
                    : CardKind == CardKind.Creature || CardElement != ElementType.None || CardTribe != TribeType.None ? "creature card"
                    : "card";

        string filters = (CardElement != ElementType.None ? CardElement + " " : "")
                       + (CardTribe != TribeType.None ? CardTribe + " " : "");

        return filters + kind + (plural ? "s" : "");
    }

    // Whether a DiscardCards action can pick this card (its CardKind, CardElement and CardTribe)
    public bool MatchesCard(Card card)
    {
        if (CardKind == CardKind.Action)
            return card is ActionCard;

        bool needsCreature = CardKind == CardKind.Creature || CardElement != ElementType.None || CardTribe != TribeType.None;
        if (!needsCreature)
            return true;

        if (card is not CreatureCard creature)
            return false;

        // Neutral creatures have no element to list, so "Neutral" means "no element"
        bool elementMatches = CardElement == ElementType.None
            || (CardElement == ElementType.Neutral ? creature.GetElements().Count == 0 : creature.HasElement(CardElement));

        return elementMatches && (CardTribe == TribeType.None || creature.Tribe == CardTribe);
    }

    // e.g. "to target enemy", "to all allies"
    private string GetTargetText()
    {
        string name = GetTargetName();
        return name == "" ? "" : "to " + name;
    }

    // The statuses this action's status removes when it lands, e.g. "removes Frostbite, Freeze".
    // Empty if it removes none. ownBrackets wraps it in brackets; otherwise "separator" goes in front.
    private string GetRemovesText(string separator, bool ownBrackets)
    {
        List<StatusType> removes = StatusLibrary.GetRemoves(Status);
        if (removes.Count == 0)
            return "";

        string text = "removes " + string.Join(", ", removes);
        return ownBrackets ? $" ({text})" : separator + text;
    }

    private static string Capitalize(string text)
    {
        return text == "" ? text : char.ToUpper(text[0]) + text.Substring(1);
    }

    // Who the action affects, e.g. "target enemy", "all allies"
    private string GetTargetName()
    {
        switch (Target)
        {
            case TargetType.Self:
                return "self";

            case TargetType.SingleAlly:
                return "target ally";

            case TargetType.SingleOtherAlly:
                return "another ally";

            case TargetType.SingleEnemy:
                return "target enemy";

            case TargetType.Anyone:
                return "target creature";

            case TargetType.RandomAlly:
                return "a random ally";

            case TargetType.RandomOtherAlly:
                return "a random other ally";

            case TargetType.RandomEnemy:
                return "a random enemy";

            case TargetType.Attacker:
                return "the attacker";

            case TargetType.AllAllies:
                return "all allies";

            case TargetType.AllOtherAllies:
                return "all other allies";

            case TargetType.AllEnemies:
                return "all enemies";

            case TargetType.AllOthers:
                return "all other creatures";

            case TargetType.All:
                return "all creatures";

            default:
                return "";
        }
    }
//______________________________________________________________________________________________________
}
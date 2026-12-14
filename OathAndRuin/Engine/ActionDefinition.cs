using System;
using System.Collections.Generic;
using System.Linq;

public class ActionDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public EffectType           Effect              { get; init; } = EffectType.None;
    public TargetType           Target              { get; init; } = TargetType.None;
    public ElementType          Element             { get; init; } = ElementType.Neutral;
    public ValueRange           Amount              { get; init; } = new ValueRange();
    public ValueRange           HitCount            { get; init; } = new ValueRange(1, 1);
    public bool                 RetargetEachHit     { get; init; } = false;
    public StatType             Stat                { get; init; } = StatType.None;
    public StatModifierType     Modifier            { get; init; } = StatModifierType.Flat;
    public StatusType           Status              { get; init; } = StatusType.None;
    public ValueRange           StatusStacks        { get; init; } = new ValueRange(1, 1);
    public ValueRange           StatusChance        { get; init; } = new ValueRange(100, 100);
    public List<StatusType>     CureStatuses        { get; init; } = new();
    public PlayerTargetType     Player              { get; init; } = PlayerTargetType.Self;
    public string               Creature            { get; init; } = "";     // CreateCard: the creature's Name
    public string               Move                { get; init; } = "";     // HitCountChange: the move's Name ("" = every damaging move)
    public CardDestination      Destination         { get; init; } = CardDestination.Hand;
    public CardSource           From                { get; init; } = CardSource.Hand;   // DiscardCards: the hand or the deck
    public CardKind             CardKind            { get; init; } = CardKind.Any;      // DiscardCards: only this kind of card
    public ElementType          CardElement         { get; init; } = ElementType.None;  // DiscardCards: only creatures of this element
    public TribeType            CardTribe           { get; init; } = TribeType.None;    // DiscardCards: only creatures of this tribe
    public ValueRange           CritChance          { get; init; } = new ValueRange();
    public int                  CritMultiplier      { get; init; } = 150;
    public bool                 IsPiercing          { get; init; } = false;
    public bool                 Incurable           { get; init; } = false;  // ModifyStatus: the status can't be cured
    public bool                 Permanent           { get; init; } = false;  // ModifyStatus: the status never wears off
    public bool                 FlatDamage          { get; init; } = false;  // Damage: Amount is exact damage, not a % of Attack
    public ElementType          CondElement         { get; init; } = ElementType.None;
    public StatusType           CondStatus          { get; init; } = StatusType.None;
    public CreatureState        CondState           { get; init; } = CreatureState.None;
    public TribeType            CondTribe           { get; init; } = TribeType.None;
    public ConditionSubject     CondSubject         { get; init; } = ConditionSubject.Target;
    public ValueRange?          CondFailAmount      { get; init; } = null;
    public ValueRange           DamagePerStatusStack { get; init; } = new ValueRange();
    // StatChange: how many turns the change lasts (1 = until the end of this turn). 0 = for good.
    public int                  Duration            { get; init; } = 0;
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    // Card effects affect a player's hand instead of creatures, so they ignore Target
    public bool IsCardEffect()
    {
        return Effect is EffectType.DrawCards or EffectType.DiscardCards or EffectType.CreateCard;
    }

    public Action GenerateAction(TargetType parentTarget)
    {
        return new Action()
        {
            Effect          =       this.Effect,

            //If TargetType is None, inherit the parent's target
            Target = this.Target == TargetType.None
            ? parentTarget
            : this.Target,

            Element         =       this.Element,
            Amount          =       this.Amount.Roll(),
            HitCount        =       this.HitCount.Roll(),
            RetargetEachHit =       this.RetargetEachHit,
            Stat            =       this.Stat,
            Modifier        =       this.Modifier,
            Status          =       this.Status,
            StatusStacks    =       this.StatusStacks.Roll(),
            StatusChance    =       this.StatusChance.Roll(),
            CureStatuses    =       this.CureStatuses,
            Player          =       this.Player,
            Creature        =       this.Creature,
            Move            =       this.Move,
            Destination     =       this.Destination,
            From            =       this.From,
            CardKind        =       this.CardKind,
            CardElement     =       this.CardElement,
            CardTribe       =       this.CardTribe,
            CritChance      =       this.CritChance.Roll(),
            CritMultiplier  =       this.CritMultiplier,
            IsPiercing      =       this.IsPiercing,
            Incurable       =       this.Incurable,
            Permanent       =       this.Permanent,
            FlatDamage      =       this.FlatDamage,
            CondElement     =       this.CondElement,
            CondStatus      =       this.CondStatus,
            CondState       =       this.CondState,
            CondTribe       =       this.CondTribe,
            CondSubject     =       this.CondSubject,
            CondFailAmount  =       this.CondFailAmount?.Roll(),
            DamagePerStatusStack = this.DamagePerStatusStack.Roll(),
            Duration        =       this.Duration
        };
    }

    // Checks the settings that only make sense together. Throws an error explaining the problem if not.
    // "where" says what the action belongs to, e.g. "Move 'Whirlpool' on Water Elemental".
    public void Validate(string where)
    {
        if (Duration < 0)
            throw new InvalidOperationException($"{where}: Duration can't be negative.");

        if (Duration > 0 && Effect != EffectType.StatChange)
            throw new InvalidOperationException($"{where}: only StatChange actions can have a Duration.");

        bool hasCardFilter = CardKind != CardKind.Any || CardElement != ElementType.None || CardTribe != TribeType.None;
        if (Effect != EffectType.DiscardCards && (hasCardFilter || From != CardSource.Hand))
            throw new InvalidOperationException($"{where}: From, CardKind, CardElement and CardTribe only work on DiscardCards.");

        if (CardKind == CardKind.Action && (CardElement != ElementType.None || CardTribe != TribeType.None))
            throw new InvalidOperationException($"{where}: Action Cards have no element or tribe, so CardElement/CardTribe can't go with CardKind Action.");

        if (Effect == EffectType.ModifyStatus && Status == StatusType.None)
            throw new InvalidOperationException($"{where}: ModifyStatus needs a Status.");

        if (Effect == EffectType.ModifyStatus && Amount.Min == 0 && Amount.Max == 0 && !Incurable && !Permanent)
            throw new InvalidOperationException($"{where}: ModifyStatus needs an Amount (extra damage %), Incurable or Permanent.");

        if (Effect is EffectType.StatChange or EffectType.ResetStat && Stat == StatType.None)
            throw new InvalidOperationException($"{where}: {Effect} needs a Stat.");

        // A Kill either happens or misses, so there's no partial amount to fall back on
        if (Effect == EffectType.Kill && CondFailAmount != null)
            throw new InvalidOperationException($"{where}: Kill can't have a CondFailAmount (it either kills or misses).");
    }
//______________________________________________________________________________________________________
}
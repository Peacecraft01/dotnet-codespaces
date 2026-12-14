using System;
using System.Collections.Generic;
using System.Linq;

public class AbilityDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                       Name            { get; init; } = "None";
    public TriggerType                  Trigger         { get; init; } = TriggerType.None;
    public TargetType                   Target          { get; init; } = TargetType.None;
    public List<ActionDefinition>       Actions         { get; init; } = new();

    // Abilities that share a Group are alternatives: each new card gets one of them, picked at random
    // (e.g. a Bard gets one of its three "Melody" auras). Abilities with no Group are always included.
    public string                       Group           { get; init; } = "";
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public Ability GenerateRolledAbility()
    {
        List<Action> generatedActions = new();

        foreach (ActionDefinition action in Actions)
        {
            generatedActions.Add(action.GenerateAction(this.Target));
        }

        return new Ability(Name, Trigger, Target, generatedActions);
    }

    // Checks the ability follows the trigger rules. Throws an error explaining the problem if not.
    public void Validate(string creatureName)
    {
        string where = $"Ability '{Name}' on {creatureName}";

        if (Trigger == TriggerType.None)
            throw new InvalidOperationException($"{where} has no Trigger.");

        foreach (ActionDefinition action in Actions)
        {
            action.Validate(where);

            // Same rule as GenerateAction: actions without a target use the ability's target
            TargetType target = action.Target == TargetType.None ? Target : action.Target;

            // Attacked abilities can't deal damage, otherwise two creatures could keep
            // triggering each other's Attacked abilities forever
            if (Trigger == TriggerType.Attacked && action.Effect == EffectType.Damage)
                throw new InvalidOperationException(
                    $"{where}: Attacked abilities can't deal damage (this prevents infinite loops).");

            // Card effects pick a player instead of creatures, so the target rules below don't apply.
            // Auras still reject them (auras only allow StatChange and ModifyStatus).
            if (action.IsCardEffect())
            {
                if (Trigger == TriggerType.Aura)
                    ValidateAuraAction(action, target, where);
                continue;
            }

            // Nobody picks a target when an ability triggers
            if (Battle.IsChosenTargetType(target))
                throw new InvalidOperationException(
                    $"{where}: abilities can't use the {target} target because no one gets to choose it. " +
                    "Use Self, Random*, All* or Attacker instead.");

            if (target == TargetType.Attacker && Trigger != TriggerType.Attacked)
                throw new InvalidOperationException(
                    $"{where}: the Attacker target only works with the Attacked trigger.");

            if (target == TargetType.None)
                throw new InvalidOperationException($"{where} has an action with no Target.");

            if (Trigger == TriggerType.Aura)
                ValidateAuraAction(action, target, where);
        }
    }

    // Auras are always-on stat buffs, so only stat changes on fixed groups of creatures make sense
    private void ValidateAuraAction(ActionDefinition action, TargetType target, string where)
    {
        if (action.Effect is not (EffectType.StatChange or EffectType.ModifyStatus))
            throw new InvalidOperationException(
                $"{where}: auras can only use StatChange or ModifyStatus actions, not {action.Effect}.");

        if (action.Effect == EffectType.StatChange && action.Stat == StatType.None)
            throw new InvalidOperationException($"{where}: aura StatChange has no Stat.");

        if (action.Duration > 0)
            throw new InvalidOperationException($"{where}: auras last while their creature lives, so they can't have a Duration.");

        // Random targets would pick someone new every time auras are recalculated
        bool isFixedGroup = target is TargetType.Self
                                   or TargetType.AllAllies
                                   or TargetType.AllOtherAllies
                                   or TargetType.AllEnemies
                                   or TargetType.AllOthers
                                   or TargetType.All;
        if (!isFixedGroup)
            throw new InvalidOperationException(
                $"{where}: auras can't use the {target} target. Use Self or one of the All* targets.");
    }
//______________________________________________________________________________________________________
}
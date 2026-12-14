using System;
using System.Collections.Generic;
using System.Linq;

// An Action Card as written in its JSON file (Data/ActionCards). See ActionCard for the rules.
public class ActionCardDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                   Name            { get; init; } = "Empty";
    public TargetType               Target          { get; init; } = TargetType.None;   // SingleAlly or AllAllies
    public List<ActionDefinition>   Actions         { get; init; } = new();
    public bool                     Collectible     { get; init; } = true;   // false = never found in packs
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public ActionCard GenerateActionCard()
    {
        List<Action> actions = Actions.Select(action => action.GenerateAction(Target)).ToList();
        return new ActionCard(Name, Target, actions);
    }

    // Action Cards only change the player's own creatures, so only these effects are allowed
    private static readonly EffectType[] AllowedEffects =
    {
        EffectType.StatChange, EffectType.Heal, EffectType.ApplyStatus, EffectType.CureStatus, EffectType.ResetStat
    };

    // Checks the card only does things Action Cards can do. Throws an error explaining the problem if not.
    public void Validate()
    {
        string where = $"Action Card '{Name}'";

        if (Target is not (TargetType.SingleAlly or TargetType.AllAllies))
            throw new InvalidOperationException(
                $"{where}: Target must be SingleAlly or AllAllies (Action Cards only affect your own creatures), not {Target}.");

        if (Actions.Count == 0)
            throw new InvalidOperationException($"{where} has no Actions.");

        foreach (ActionDefinition action in Actions)
        {
            action.Validate(where);

            if (!AllowedEffects.Contains(action.Effect))
                throw new InvalidOperationException(
                    $"{where}: Action Cards can only use {string.Join(", ", AllowedEffects)}, not {action.Effect}.");

            if (action.Target != TargetType.None)
                throw new InvalidOperationException(
                    $"{where}: leave out the actions' Target, they always use the card's Target.");
        }
    }
//______________________________________________________________________________________________________
}

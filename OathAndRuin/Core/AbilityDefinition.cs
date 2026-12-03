public class AbilityDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                       Name            { get; set; } = "None";
    public TriggerType                  Trigger         { get; set; } = TriggerType.None;
    public TargetType                   Target          { get; set; } = TargetType.None;
    public List<ActionDefinition>       Actions         { get; set; } = new();
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public AbilityDefinition(string name, TriggerType trigger, TargetType target, List<ActionDefinition> actions)
    {
        Name    = name;
        Trigger = trigger;
        Target  = target;
        Actions = actions;
    }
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
            // Same rule as GenerateAction: actions without a target use the ability's target
            TargetType target = action.Target == TargetType.None ? Target : action.Target;

            // Attacked abilities can't deal damage, otherwise two creatures could keep
            // triggering each other's Attacked abilities forever
            if (Trigger == TriggerType.Attacked && action.Effect == EffectType.Damage)
                throw new InvalidOperationException(
                    $"{where}: Attacked abilities can't deal damage (this prevents infinite loops).");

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
        }
    }
//______________________________________________________________________________________________________
}
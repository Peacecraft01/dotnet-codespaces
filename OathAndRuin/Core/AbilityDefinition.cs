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
//______________________________________________________________________________________________________
}
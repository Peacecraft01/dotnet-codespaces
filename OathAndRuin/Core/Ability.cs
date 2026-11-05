public class Ability
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                       Name            { get; set; } = "None";
    public TriggerType                  Trigger         { get; set; } = TriggerType.None;
    public TargetType                   Target          { get; set; } = TargetType.None;
    public List<Action>                 Actions         { get; set; } = new();
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Ability(string name, TriggerType trigger, TargetType target, List<Action> actions)
    {
        Name    = name;
        Trigger = trigger;
        Target  = target;
        Actions = actions;
    }
//______________________________________________________________________________________________________
}
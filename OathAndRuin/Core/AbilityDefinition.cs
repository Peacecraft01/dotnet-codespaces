public class AbilityDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string Name { get; set; }
    public TriggerType Trigger { get; set; }
    public List<Action> Actions { get; set; }
}
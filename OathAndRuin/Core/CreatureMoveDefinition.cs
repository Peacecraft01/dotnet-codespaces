public class CreatureMoveDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                   Name            { get; private set; } = "Empty";
    public TargetType               Target          { get; private set; } = TargetType.None;
    public List<ActionDefinition>   Actions         { get; private set; } = new List<ActionDefinition>();
    public int                      Priority        { get; init; } = 0;
    public MoveSlot                 Slot            { get; init; } = MoveSlot.Either;
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public CreatureMoveDefinition(string name, TargetType target, List<ActionDefinition> actions)
    {
        Name    = name;
        Target  = target;
        Actions = actions;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public CreatureMove GenerateCreatureMove()
    {
        List<Action> generatedActions = new List<Action>();
        
        foreach (ActionDefinition action in Actions)
        {
            generatedActions.Add(action.GenerateAction(this.Target));
        }
        
        return new CreatureMove(Name, Target, generatedActions, Priority);
    }
//______________________________________________________________________________________________________
}
using System;
using System.Collections.Generic;
using System.Linq;

public class CreatureMoveDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                   Name            { get; init; } = "Empty";
    public TargetType               Target          { get; init; } = TargetType.None;
    public List<ActionDefinition>   Actions         { get; init; } = new List<ActionDefinition>();
    public int                      Priority        { get; init; } = 0;
    public MoveSlot                 Slot            { get; init; } = MoveSlot.Either;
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
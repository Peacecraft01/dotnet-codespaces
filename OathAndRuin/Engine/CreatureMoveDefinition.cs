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

    // How many times the move can be used per battle, like a quiver of 3 special arrows. 0 = no limit.
    public ValueRange               Uses            { get; init; } = new ValueRange();
    // After using the move, the creature must wait this many turns before using it again. 0 = no cooldown.
    public ValueRange               Cooldown        { get; init; } = new ValueRange();
    // The cooldown also has to be waited out before the first use (e.g. a big nuke).
    // It starts counting when the creature enters the field.
    public bool                     StartsOnCooldown { get; init; } = false;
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
        
        return new CreatureMove(Name, Target, generatedActions, Priority, Uses.Roll(), Cooldown.Roll(), StartsOnCooldown);
    }

    // Checks the use limit and cooldown make sense. Throws an error explaining the problem if not.
    public void Validate(string creatureName)
    {
        string where = $"Move '{Name}' on {creatureName}";

        if (Uses.Min < 0 || Cooldown.Min < 0)
            throw new InvalidOperationException($"{where} can't have negative Uses or Cooldown.");

        if (StartsOnCooldown && Cooldown.Min < 1)
            throw new InvalidOperationException($"{where} has StartsOnCooldown, but its Cooldown can roll 0.");

        foreach (ActionDefinition action in Actions)
            action.Validate(where);
    }
//______________________________________________________________________________________________________
}
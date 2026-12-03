using System;
using System.Collections.Generic;
using System.Linq;

public class CreatureDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                           Name                    { get; init; } = "Empty";
    public ValueRange                       HealthRange             { get; init; } = new ValueRange();
    public ValueRange                       AttackRange             { get; init; } = new ValueRange();
    public ValueRange                       SpeedRange              { get; init; } = new ValueRange();
    public ValueRange                       ArmorRange              { get; init; } = new ValueRange();
    public ValueRange                       ThornsRange             { get; init; } = new ValueRange();
    public ValueRange                       RebirthsRange           { get; init; } = new ValueRange();
    public ValueRange                       RebirthHealthRange      { get; init; } = new ValueRange(100); // % of max health
    public ElementType                      Element                 { get; init; } = ElementType.Neutral;
    public TribeType                        Tribe                   { get; init; } = TribeType.None;
    public List<StatusType>                 Immunities              { get; init; } = new();
    public int                              Prize                   { get; init; } = 0;
    public List<CreatureMoveDefinition>     MovePossibilities       { get; init; } = new List<CreatureMoveDefinition>();
    public List<AbilityDefinition>          Abilities               { get; init; } = new();
    public bool                             Collectible             { get; init; } = true;   // false = never found in packs (e.g. created tokens)
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    // Every action this creature could have, from all its possible moves and abilities
    public List<ActionDefinition> GetAllActions()
    {
        return MovePossibilities.SelectMany(move => move.Actions)
            .Concat(Abilities.SelectMany(ability => ability.Actions))
            .ToList();
    }

    // Picks which moves a new card gets. Most creatures get two different moves,
    // but a creature with only one move (or none, e.g. an ability-only turret) leaves slots empty.
    private (CreatureMoveDefinition? A, CreatureMoveDefinition? B) PickMoves()
    {
        // Debug case to force a specific move
        foreach (CreatureMoveDefinition move in MovePossibilities)
        {
            if (move.Slot == MoveSlot.Force)
                return (move, move);
        }

        if (MovePossibilities.Count == 0)
            return (null, null);

        if (MovePossibilities.Count == 1)
            return (MovePossibilities[0], null);

        var validCombinations = (
        from a in MovePossibilities
        from b in MovePossibilities
        where (a.Slot == MoveSlot.A || a.Slot == MoveSlot.Either)
        && (b.Slot == MoveSlot.B || b.Slot == MoveSlot.Either)
        && a != b
        select (A: a, B: b)
        ).ToList();

        if (validCombinations.Count == 0)
            throw new InvalidOperationException($"{Name} has no valid move combinations!");

        return validCombinations[GameRandom.Next(validCombinations.Count)];
    }

    public CreatureCard GenerateCreatureCard()
    {
        var (moveA, moveB) = PickMoves();

        //Roll the Abilities
        List<Ability> rolledAbilities = new();
        foreach (AbilityDefinition ability in Abilities)
        {
            rolledAbilities.Add(ability.GenerateRolledAbility());
        }

        return new CreatureCard
        (
            Name,
            HealthRange.Roll(),
            AttackRange.Roll(),
            SpeedRange.Roll(),
            ArmorRange.Roll(),
            ThornsRange.Roll(),
            RebirthsRange.Roll(),
            RebirthHealthRange.Roll(),
            Element,
            Tribe,
            Immunities,
            Prize,
            moveA?.GenerateCreatureMove() ?? new CreatureMove(),
            moveB?.GenerateCreatureMove() ?? new CreatureMove(),
            rolledAbilities
        );
    }
//______________________________________________________________________________________________________
}
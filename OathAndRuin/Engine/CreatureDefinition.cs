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
    public ElementType                      SecondElement           { get; init; } = ElementType.None;     // for dual-element creatures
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
    // Every action this creature could have, from all its possible moves and abilities (including
    // every ability in a Group, even though each card only gets one of them)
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

    // Picks which abilities a new card gets. Abilities with no Group are always included;
    // from each Group, one ability is picked at random. They stay in the order they're written in.
    private List<AbilityDefinition> PickAbilities()
    {
        List<AbilityDefinition> pickedFromGroups = new();

        foreach (IGrouping<string, AbilityDefinition> group in Abilities.Where(ability => ability.Group != "").GroupBy(ability => ability.Group))
        {
            List<AbilityDefinition> options = group.ToList();
            pickedFromGroups.Add(options[GameRandom.Next(options.Count)]);
        }

        return Abilities
            .Where(ability => ability.Group == "" || pickedFromGroups.Contains(ability))
            .ToList();
    }

    public CreatureCard GenerateCreatureCard()
    {
        var (moveA, moveB) = PickMoves();

        //Roll the Abilities
        List<Ability> rolledAbilities = new();
        foreach (AbilityDefinition ability in PickAbilities())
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
            SecondElement,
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
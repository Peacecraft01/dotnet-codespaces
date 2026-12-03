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
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public CreatureCard GenerateCreatureCard()
    {
        var validCombinations = (
        from a in MovePossibilities
        from b in MovePossibilities
        where (a.Slot == MoveSlot.A || a.Slot == MoveSlot.Either)
        && (b.Slot == MoveSlot.B || b.Slot == MoveSlot.Either)
        && a != b
        select (A: a, B: b)
        ).ToList();

        if (validCombinations.Count == 0)
            throw new InvalidOperationException("No valid move combinations!");

        var selected = validCombinations[
            Random.Shared.Next(validCombinations.Count)
        ];

        CreatureMoveDefinition finalMoveA = selected.A;
        CreatureMoveDefinition finalMoveB = selected.B;

        // Debug case to force a specific move
        foreach (CreatureMoveDefinition move in MovePossibilities)
        {
            if (move.Slot == MoveSlot.Force)
            {
                finalMoveA = move;
                finalMoveB = move;
            }
        }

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
            finalMoveA.GenerateCreatureMove(),
            finalMoveB.GenerateCreatureMove(),
            rolledAbilities
        );
    }
//______________________________________________________________________________________________________
}
public class CreatureDefinition
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string                           Name                    { get; private set; } = "Empty";
    public ValueRange                       HealthRange             { get; private set; } = new ValueRange();
    public ValueRange                       AttackRange             { get; private set; } = new ValueRange();
    public ValueRange                       SpeedRange              { get; private set; } = new ValueRange();
    public ValueRange                       ArmorRange              { get; private set; } = new ValueRange();
    public ValueRange                       ThornsRange             { get; private set; } = new ValueRange();
    public ElementType                      Element                 { get; private set; } = ElementType.Neutral;
    public TribeType                        Tribe                   { get; private set; } = TribeType.None;
    public List<StatusType>                 Immunities              { get; private set; } = new();
    public int                              Prize                   { get; private set; } = 0;
    public List<CreatureMoveDefinition>     MovePossibilities       { get; private set; } = new List<CreatureMoveDefinition>();
    public List<Action>                     EndOfTurnActions        { get; private set; } = new();
    public List<Action>                     EnterBattleActions      { get; private set; } = new();
    public List<Action>                     AttackedActions         { get; private set; } = new();
    public List<Action>                     OnDeathActions          { get; private set; } = new();
    public List<Action>                     OnAllyDeathActions      { get; private set; } = new();
    public List<Action>                     OnEnemyDeathActions     { get; private set; } = new();
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public CreatureDefinition(string name, ValueRange healthRange, ValueRange attackRange, ValueRange speedRange, ValueRange armorRange, ValueRange thornsRange, 
                              ElementType element, TribeType tribe, List<StatusType> immunities, int prize, List<CreatureMoveDefinition> movePossibilities,
                              List<Action> EndOfTurnActions, List<Action> EnterBattleActions, List<Action> AttackedActions, List<Action> OnDeathActions,
                              List<Action> OnAllyDeathActions, List<Action> OnEnemyDeathActions)
    {
        Name                = name;
        HealthRange         = healthRange;
        AttackRange         = attackRange;
        SpeedRange          = speedRange;
        ArmorRange          = armorRange;
        ThornsRange         = thornsRange;
        Element             = element;
        Tribe               = tribe;
        Immunities          = immunities ?? new();
        Prize               = prize;
        MovePossibilities   = movePossibilities;
    }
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

        return new CreatureCard
        (
            Name,
            HealthRange.Roll(),
            AttackRange.Roll(),
            SpeedRange.Roll(),
            ArmorRange.Roll(),
            ThornsRange.Roll(),
            Element,
            Tribe,
            Immunities,
            Prize,
            finalMoveA.GenerateCreatureMove(),
            finalMoveB.GenerateCreatureMove()
        );
    }
//______________________________________________________________________________________________________
}
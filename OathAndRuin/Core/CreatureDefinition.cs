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
    public ElementType                      Element                 { get; private set; } = ElementType.Neutral;
    public int                              Prize                   { get; private set; } = 0;
    public List<CreatureMoveDefinition>     MoveAPossibilities      { get; private set; } = new List<CreatureMoveDefinition>();
    public List<CreatureMoveDefinition>     MoveBPossibilities      { get; private set; } = new List<CreatureMoveDefinition>();
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public CreatureDefinition(string name, ValueRange healthRange, ValueRange attackRange, ValueRange speedRange, ValueRange armorRange, 
                              ElementType element, int prize, List<CreatureMoveDefinition> moveAPossibilities, List<CreatureMoveDefinition> moveBPossibilities)
    {
        Name                = name;
        HealthRange         = healthRange;
        AttackRange         = attackRange;
        SpeedRange          = speedRange;
        ArmorRange          = armorRange;
        Element             = element;
        Prize               = prize;
        MoveAPossibilities  = moveAPossibilities;
        MoveBPossibilities  = moveBPossibilities;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public CreatureCard GenerateCreatureCard()
    {
        return new CreatureCard
        (
            Name,
            HealthRange.Roll(),
            AttackRange.Roll(),
            SpeedRange.Roll(),
            ArmorRange.Roll(),
            Element,
            Prize,
            MoveAPossibilities[Random.Shared.Next(MoveAPossibilities.Count)].GenerateCreatureMove(),
            MoveBPossibilities[Random.Shared.Next(MoveBPossibilities.Count)].GenerateCreatureMove()
        );
    }
//______________________________________________________________________________________________________
}
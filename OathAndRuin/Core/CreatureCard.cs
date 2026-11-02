public class CreatureCard
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string               Name            { get; private set; } = "Empty";
    public int                  Health          { get; private set; } = 0;
    public int                  Attack          { get; private set; } = 0;
    public int                  Speed           { get; private set; } = 0;
    public int                  Armor           { get; private set; } = 0;
    public int                  Thorns          { get; private set; } = 0;
    public ElementType          Element         { get; private set; } = ElementType.Neutral;
    public TribeType            Tribe           { get; private set; } = TribeType.None;
    public List<StatusType>     Immunities      { get; private set; } = new();
    public int                  Prize           { get; private set; } = 0;
    public CreatureMove         MoveA           { get; private set; } = new CreatureMove();
    public CreatureMove         MoveB           { get; private set; } = new CreatureMove();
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
    public CreatureCard(string name, int health, int attack, int speed, int armor, int thorns,
                        ElementType element, TribeType tribe, List<StatusType> immunities, int prize, CreatureMove moveA, CreatureMove moveB,
                        List<Action> endOfTurnActions, List<Action> enterBattleActions, List<Action> attackedActions, List<Action> onDeathActions,
                        List<Action> onAllyDeathActions, List<Action> onEnemyDeathActions)
    {
        Name            = name;
        Health          = health;
        Attack          = attack;
        Speed           = speed;
        Armor           = armor;
        Thorns          = thorns;
        Element         = element;
        Tribe           = tribe;
        Immunities      = immunities ?? new();
        Prize           = prize;
        MoveA           = moveA;
        MoveB           = moveB;
        EndOfTurnActions    = endOfTurnActions;
        EnterBattleActions  = enterBattleActions;
        AttackedActions     = attackedActions;
        OnDeathActions      = onDeathActions;
        OnAllyDeathActions  = onAllyDeathActions;
        OnEnemyDeathActions = onEnemyDeathActions;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public BattleCreature GenerateBattleCreature()
    {
        return new BattleCreature
        (
            Name,
            Health,
            Attack, 
            Speed, 
            Armor, 
            Thorns, 
            Element, 
            Tribe, 
            Immunities, 
            Prize, 
            MoveA, 
            MoveB,
            EndOfTurnActions,
            EnterBattleActions,
            AttackedActions,
            OnDeathActions,
            OnAllyDeathActions,
            OnEnemyDeathActions
        );
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        return
        $"=== {Name} ===\n" +
        $"Health:  {Health}\n" +
        $"Attack:  {Attack}\n" +
        $"Speed:   {Speed}\n" +
        $"Armor:   {Armor}\n" +
        $"Thorns:  {Thorns}\n" +
        $"Element: {Element}\n" +
        $"Prize:   {Prize}\n" +
        $"\n" +
        $"--- Move A ---\n" +
        $"{MoveA}\n" +
        $"--- Move B ---\n" +
        $"{MoveB}";
    }
    
    
    public string ToCardString()
    {
        const int width = 42;

        string border = "+" + new string('-', width) + "+";
        string output = "";

        // Create a line with properly aligned borders
        string Line(string text = "")
        {
            return "|" + text.PadRight(width) + "|";
        }

        // Center text inside the card
        string Center(string text)
        {
            int padding = Math.Max(0, (width - text.Length) / 2);
            return Line(new string(' ', padding) + text);
        }

        // Add text, wrapping if it exceeds the card width
        void AddText(string text)
        {
            const int indent = 2;
            int availableWidth = width - indent;

            while (text.Length > availableWidth)
            {
                int split = text.LastIndexOf(' ', availableWidth);

                if (split <= 0)
                    split = availableWidth;

                output += Line("  " + text.Substring(0, split)) + "\n";
                text = text.Substring(split).TrimStart();
            }

            output += Line("  " + text) + "\n";
        }

        // Header
        output += border + "\n";
        output += Center(Name.ToUpper()) + "\n";
        output += border + "\n";

        // Stats
        output += Line() + "\n";
        output += Line($"  HEALTH : {Health:N0}") + "\n";
        output += Line($"  ATTACK : {Attack:N0}") + "\n";
        output += Line($"  SPEED  : {Speed:N0}") + "\n";
        output += Line($"  PRIZE  : {Prize:N0}") + "\n";
        output += Line() + "\n";
        output += border + "\n";

        // Add a move and all its actions
        void AddMove(string label, CreatureMove move)
        {
            AddText($"[{label}] {move.Name.ToUpper()}");
            output += Line() + "\n";

            foreach (Action action in move.Actions)
            {
                AddText(action.ToString());
            }

            output += Line() + "\n";
            output += border + "\n";
        }

        AddMove("A", MoveA);
        AddMove("B", MoveB);

        return output;
    }
//______________________________________________________________________________________________________
}
using System;
using System.Collections.Generic;
using System.Linq;

public class CreatureCard : Card
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public int                  Health          { get; private set; } = 0;
    public int                  Attack          { get; private set; } = 0;
    public int                  Speed           { get; private set; } = 0;
    public int                  Armor           { get; private set; } = 0;
    public int                  Thorns          { get; private set; } = 0;
    public int                  Rebirths        { get; private set; } = 0;
    public int                  RebirthHealth   { get; private set; } = 0;
    public ElementType          Element         { get; private set; } = ElementType.Neutral;
    public ElementType          SecondElement   { get; private set; } = ElementType.None;     // for dual-element creatures
    public TribeType            Tribe           { get; private set; } = TribeType.None;
    public List<StatusType>     Immunities      { get; private set; } = new();
    public int                  Prize           { get; private set; } = 0;
    public CreatureMove         MoveA           { get; private set; } = new CreatureMove();
    public CreatureMove         MoveB           { get; private set; } = new CreatureMove();
    public List<Ability>        Abilities       { get; private set; } = new();
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public CreatureCard(string name, int health, int attack, int speed, int armor, int thorns, int rebirths, int rebirthHealth,
                        ElementType element, ElementType secondElement, TribeType tribe, List<StatusType> immunities, int prize, CreatureMove moveA, CreatureMove moveB,
                        List<Ability> abilities)
    {
        Name            = name;
        Health          = health;
        Attack          = attack;
        Speed           = speed;
        Armor           = armor;
        Thorns          = thorns;
        Rebirths        = rebirths;
        RebirthHealth   = rebirthHealth;
        Element         = element;
        SecondElement   = secondElement;
        Tribe           = tribe;
        Immunities      = immunities ?? new();
        Prize           = prize;
        MoveA           = moveA;
        MoveB           = moveB;
        Abilities       = abilities;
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
            Rebirths,
            RebirthHealth,
            Element, 
            SecondElement,
            Tribe, 
            Immunities, 
            Prize, 
            MoveA, 
            MoveB,
            Abilities
        );
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// ELEMENTS
//******************************************************************************************************
    // The creature's elements: one, or two for a dual-element creature (Neutral counts as none)
    public List<ElementType> GetElements()
    {
        return new[] { Element, SecondElement }
            .Where(element => element != ElementType.Neutral && element != ElementType.None)
            .Distinct()
            .ToList();
    }

    public bool HasElement(ElementType element)
    {
        return Element == element || SecondElement == element;
    }

    // e.g. "Fire", "Fire/Rock", or "Neutral"
    public string GetElementText()
    {
        List<ElementType> elements = GetElements();
        return elements.Count == 0 ? "Neutral" : string.Join("/", elements);
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// MOVES
//******************************************************************************************************
    // The moves this creature actually has (one or both slots can be empty)
    public List<CreatureMove> GetMoves()
    {
        return new List<CreatureMove> { MoveA, MoveB }
            .Where(move => !move.NoMove)
            .ToList();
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
        $"Rebirths: {Rebirths} (at {RebirthHealth}% health)\n" +
        $"Element: {GetElementText()}\n" +
        $"Prize:   {Prize}\n" +
        $"\n" +
        $"--- Move A ---\n" +
        $"{MoveA}\n" +
        $"--- Move B ---\n" +
        $"{MoveB}";
    }
    
    
    // One line for hand listings, e.g.
    // "Stone Golem - HP 1,150 / Atk 270 / Spd 120 / Prize 3 - Crushing Fist, Ancient Harden"
    public override string ToShortString()
    {
        string text = $"{Name} - HP {Health:N0} / Atk {Attack:N0} / Spd {Speed:N0} / Prize {Prize}";

        if (Armor > 0)
            text += $" / Armor {Armor}";
        if (Thorns > 0)
            text += $" / Thorns {Thorns}";
        if (Rebirths > 0)
            text += $" / Rebirths {Rebirths}";

        List<CreatureMove> moves = GetMoves();
        text += moves.Count == 0 ? " - No moves" : " - " + string.Join(", ", moves.Select(move => move.Name));

        if (Abilities.Count > 0)
            text += " - " + string.Join(", ", Abilities.Select(ability => ability.GetTitle()));

        return text;
    }

    public override string ToCardString()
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

        // Add text, wrapping if it exceeds the card width.
        // Text with line breaks (e.g. a damage action's crit chance line) is wrapped line by line.
        void AddText(string text)
        {
            foreach (string line in text.Split('\n'))
                AddWrappedLine(line.TrimEnd());
        }

        // Wrapped lines keep the original line's indentation, so sub-lines stay lined up
        void AddWrappedLine(string text)
        {
            string indent = "  " + new string(' ', text.Length - text.TrimStart().Length);
            text = text.TrimStart();
            int availableWidth = width - indent.Length;

            while (text.Length > availableWidth)
            {
                int split = text.LastIndexOf(' ', availableWidth);

                if (split <= 0)
                    split = availableWidth;

                output += Line(indent + text.Substring(0, split)) + "\n";
                text = text.Substring(split).TrimStart();
            }

            output += Line(indent + text) + "\n";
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
        if (GetElements().Count > 0)
            output += Line($"  ELEMENT: {GetElementText()}") + "\n";
        if (Tribe != TribeType.None)
            output += Line($"  TRIBE  : {Tribe}") + "\n";
        if (Armor > 0)
            output += Line($"  ARMOR  : {Armor:N0}") + "\n";
        if (Thorns > 0)
            output += Line($"  THORNS : {Thorns:N0}") + "\n";
        if (Rebirths > 0)
            output += Line($"  REBIRTH: {Rebirths} (at {RebirthHealth}% health)") + "\n";
        output += Line() + "\n";
        output += border + "\n";

        // Add a move and all its actions
        void AddMove(string label, CreatureMove move)
        {
            AddText($"[{label}] {move.Name.ToUpper()}");
            if (move.GetLimitText() != "")
                AddText($"({move.GetLimitText()})");
            output += Line() + "\n";

            foreach (Action action in move.Actions)
            {
                AddText(action.Describe(Attack));
            }

            output += Line() + "\n";
            output += border + "\n";
        }

        if (!MoveA.NoMove)
            AddMove("A", MoveA);
        if (!MoveB.NoMove)
            AddMove("B", MoveB);

        foreach (Ability ability in Abilities)
        {
            AddText($"[ABILITY] {ability.GetTitle().ToUpper()}");
            output += Line() + "\n";

            foreach (Action action in ability.Actions)
                AddText(action.Describe(Attack));

            output += Line() + "\n";
            output += border + "\n";
        }

        return output;
    }
//______________________________________________________________________________________________________
}
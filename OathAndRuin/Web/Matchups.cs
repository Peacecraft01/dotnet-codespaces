namespace OathAndRuin.Web;

// How a move's element lines up against a creature, for showing before the player commits:
// e.g. "▲ Super effective" in green or "▼▼ Extremely ineffective" in red.
public record Matchup(string Text, string Arrows, string Css)
{
    // The matchup of a move's damage against the target, or null if the move does normal damage
    // (or no damage at all). For a move with several damaging actions, the first one's element counts.
    public static Matchup? For(CreatureMove move, BattleCreature target)
    {
        Action? damage = move.Actions.FirstOrDefault(action => action.Effect == EffectType.Damage);
        if (damage == null || target.IsEmpty || target.IsDead)
            return null;

        int percent = Battle.GetElementalPercent(damage, target);
        string text = TypeChart.Describe(percent);
        if (text == "")
            return null;

        int steps = Math.Abs(percent - 100) / TypeChart.StepPercent;
        bool strong = percent > 100;
        string arrows = new string(strong ? '▲' : '▼', steps);
        string css = (strong ? "m-strong" : "m-weak") + (steps > 1 ? "2" : "");
        return new Matchup(text, arrows, css);
    }
}

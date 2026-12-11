using System.Collections.Generic;
using System.Linq;

namespace OathAndRuin.Web;

// How the battle is shown step by step: after each step the page compares every creature with how it
// was at the step before, and turns the differences into a flash and some floating labels.

// What a creature looked like at one moment, to compare with the next
public record CreatureSnapshot(int Health, int Attack, int Speed, int Armor, int Thorns, int ExtraHits,
                               Dictionary<StatusType, int> Statuses)
{
    public static CreatureSnapshot Of(BattleCreature creature) => new(
        creature.Health,
        creature.GetEffectiveAttack(),
        creature.GetEffectiveSpeed(),
        creature.GetEffectiveArmor(),
        creature.GetEffectiveThorns(),
        creature.GetTotalExtraHits(),
        creature.Statuses.Where(status => status.IsActive()).ToDictionary(status => status.Type, status => status.Stacks));
}

// A floating label, e.g. "-230" (Kind "hit") or "▲ Atk +50" (Kind "buff")
public record Popup(string Text, string Kind);

// What to show on one creature after a step
public class CreatureEffect
{
    // The flash on the whole card (also a CSS class): fx-hit, fx-heal, fx-debuff, fx-buff or fx-status
    public string Flash { get; private set; } = "";
    public List<Popup> Popups { get; } = new();

    // The effect for a creature that went from "before" to "after", or null if nothing visible changed
    public static CreatureEffect? Compare(CreatureSnapshot before, CreatureSnapshot after)
    {
        CreatureEffect effect = new();
        int healthChange = after.Health - before.Health;

        if (healthChange < 0)
            effect.Popups.Add(new Popup("-" + -healthChange, "hit"));
        if (after.Health == 0 && before.Health > 0)
            effect.Popups.Add(new Popup("Defeated!", "hit"));
        if (healthChange > 0)
            effect.Popups.Add(new Popup(before.Health == 0 ? "Reborn! +" + healthChange : "+" + healthChange, "heal"));

        effect.AddStatChange("Atk", before.Attack, after.Attack);
        effect.AddStatChange("Spd", before.Speed, after.Speed);
        effect.AddStatChange("Armor", before.Armor, after.Armor);
        effect.AddStatChange("Thorns", before.Thorns, after.Thorns);
        effect.AddStatChange("Hits", before.ExtraHits, after.ExtraHits);

        foreach (var (status, stacks) in after.Statuses)
        {
            int added = stacks - before.Statuses.GetValueOrDefault(status);
            if (added > 0)
                effect.Popups.Add(new Popup(status + (stacks > 1 ? " +" + added : ""), IsHelpful(status) ? "buff" : "status"));
        }
        foreach (StatusType status in before.Statuses.Keys.Where(status => !after.Statuses.ContainsKey(status)))
            effect.Popups.Add(new Popup(status + " ended", "faded"));

        if (effect.Popups.Count == 0)
            return null;

        // The most important change decides the flash
        bool any(string kind) => effect.Popups.Any(popup => popup.Kind == kind);
        effect.Flash = healthChange < 0 ? "fx-hit"
                     : healthChange > 0 ? "fx-heal"
                     : any("debuff")    ? "fx-debuff"
                     : any("buff")      ? "fx-buff"
                     : any("status")    ? "fx-status"
                     : "";
        return effect;
    }

    private void AddStatChange(string stat, int before, int after)
    {
        if (after > before)
            Popups.Add(new Popup("▲ " + stat + " +" + (after - before), "buff"));
        else if (after < before)
            Popups.Add(new Popup("▼ " + stat + " " + (after - before), "debuff"));
    }

    // Statuses you're glad to get
    private static bool IsHelpful(StatusType status) => status is StatusType.Blocking or StatusType.Taunt;
}

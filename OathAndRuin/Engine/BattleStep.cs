// One moment of a turn being played out, so a screen can show the battle step by step
// instead of all at once (see Battle.ResolveTurnStepByStep).
public class BattleStep
{
    public BattleStepKind   Kind    { get; }
    public BattleCreature?  Actor   { get; }   // who is acting, if anyone (status damage has no actor)
    public BattleCreature?  Target  { get; }   // the target it chose, if its move has one
    public string           Text    { get; }   // what's happening, e.g. "Kraken uses Crushing Tentacles" (can be empty)

    private BattleStep(BattleStepKind kind, BattleCreature? actor, BattleCreature? target, string text)
    {
        Kind   = kind;
        Actor  = actor;
        Target = target;
        Text   = text;
    }

    // A creature is about to do something. Nothing has changed yet.
    public static BattleStep Acting(BattleCreature actor, BattleCreature? target, string text) =>
        new BattleStep(BattleStepKind.Acting, actor, target, text);

    // Something just happened (damage, healing, buffs, statuses, deaths...). The step doesn't
    // say what: compare the creatures with how they were at the previous step to find out.
    public static BattleStep Result(BattleCreature? actor = null, string text = "") =>
        new BattleStep(BattleStepKind.Result, actor, null, text);
}

public enum BattleStepKind
{
    Acting,
    Result
}

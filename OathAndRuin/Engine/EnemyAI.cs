using System;
using System.Collections.Generic;
using System.Linq;

// The computer opponent's decisions. It makes its choices through the same Battle methods the user does.
//
// It isn't clever, it just follows a few rules of thumb:
//  - Set phase:  fill empty zones with the best cards in hand, and sacrifice a creature whose
//                Attack has been crippled if there's a better card to replace it with
//  - Move phase: give every move/target option a score (damage dealt, kills, healing, buffs...)
//                and use the best one. Options that would do nothing score 0.
//  - Variety:    it doesn't always make the top play, so games don't feel scripted (see the
//                constants below)
public static class EnemyAI
{
    // A creature counts as crippled when its Attack is down to this % of its card's Attack or lower
    private const int CrippledAttackPercent = 50;

    // Bonus score for a move that would kill its target (on top of the damage)
    private const int KillBonus = 150;

    // Variety: moves are picked at random from every option scoring at least this % of the best one,
    // so close calls go either way but clearly bad moves are never picked
    private const int NearBestMovePercent = 75;

    // Variety: % chance to fill an empty zone with a random card from the hand instead of the best one
    private const int RandomCardChance = 25;


//******************************************************************************************************
// SET PHASE
//******************************************************************************************************
    public static void SetCreatures(Battle battle, Player player)
    {
        Player opponent = battle.UserPlayer == player ? battle.EnemyPlayer : battle.UserPlayer;

        // Empty zones first: they cost nothing to fill
        for (int zone = 1; zone <= Player.ZoneCount; zone++)
        {
            if (!player.Creatures[zone - 1].IsEmpty || player.Hand.Count == 0)
                continue;

            CreatureCard card = GameRandom.Next(100) < RandomCardChance
                ? player.Hand[GameRandom.Next(player.Hand.Count)]
                : PickBestCard(player, opponent);

            battle.SetCreature(player, card, zone);
        }

        // Then replace crippled creatures, if the player can afford the prize.
        // Always with the best card: paying life for a random one would be a waste.
        for (int zone = 1; zone <= Player.ZoneCount; zone++)
        {
            BattleCreature current = player.Creatures[zone - 1];

            if (current.IsEmpty || !IsCrippled(current) || !player.CanSetCreature(zone) || player.Hand.Count == 0)
                continue;

            CreatureCard replacement = PickBestCard(player, opponent);

            if (replacement.Attack > current.GetEffectiveAttack())
                battle.SetCreature(player, replacement, zone);
        }
    }

    // Its Attack has been knocked down to half or less, and it relies on Attack to deal damage
    private static bool IsCrippled(BattleCreature creature)
    {
        bool usesAttack = creature.GetMoves()
            .SelectMany(move => move.Actions)
            .Any(action => action.Effect == EffectType.Damage && !action.FlatDamage);

        return usesAttack && creature.GetEffectiveAttack() * 100 <= creature.BaseAttack * CrippledAttackPercent;
    }

    // The card in hand with the highest score (ties go to a random one)
    private static CreatureCard PickBestCard(Player player, Player opponent)
    {
        return PickBest(player.Hand, card => ScoreCard(card, opponent));
    }

    // Rough worth of a card, judged from the card alone (the battle hasn't happened yet):
    //   its best move + its every-turn abilities + a share of its health (counting rebirths),
    //   plus a bonus if one of its attacks is super effective against a creature the opponent has out
    private static int ScoreCard(CreatureCard card, Player opponent)
    {
        int bestMove = card.GetMoves()
            .Select(move => move.Actions.Sum(action => ScoreActionOnPaper(action, card)))
            .DefaultIfEmpty(0)
            .Max();

        int abilities = card.Abilities
            .Where(ability => ability.Trigger is TriggerType.EndOfTurn or TriggerType.Aura)
            .Sum(ability => ability.Actions.Sum(action => ScoreActionOnPaper(action, card)));

        int health = card.Health + card.Health * card.Rebirths * card.RebirthHealth / 100;

        int score = bestMove + abilities + health / 3;

        bool hasAdvantage = card.GetMoves()
            .SelectMany(move => move.Actions)
            .Where(action => action.Effect == EffectType.Damage)
            .Any(action => opponent.Creatures.Any(enemy => !enemy.IsEmpty && !enemy.IsDead
                                                           && Battle.IsSuperEffective(action.Element, enemy.Element)));
        if (hasAdvantage)
            score += card.Attack / 4;

        return score;
    }

    // What an action is worth per use, assuming it hits as many creatures as its target type allows
    // and every hit lands. Hitting both enemies counts double, 3 hits count triple, and so on.
    private static int ScoreActionOnPaper(Action action, CreatureCard card)
    {
        bool hitsSelf = action.Target == TargetType.Self;

        int valuePerTarget = action.Effect switch
        {
            EffectType.Damage when hitsSelf => -action.Amount / 2,
            EffectType.Damage      => (action.FlatDamage ? action.Amount : card.Attack * action.Amount / 100) * action.HitCount,
            EffectType.Heal        => action.Modifier == StatModifierType.Percentage ? 100 : action.Amount / 2, // only helps once hurt
            EffectType.StatChange  => action.Stat switch
            {
                StatType.Attack => Math.Abs(action.Amount),
                StatType.Armor  => Math.Abs(action.Amount) * 2,
                _               => Math.Abs(action.Amount) / 2
            },
            EffectType.ApplyStatus => 50 * action.StatusChance / 100,
            EffectType.CureStatus  => 20,
            _                      => 0
        };

        return valuePerTarget * CountPossibleTargets(action.Target);
    }

    // How many creatures a target type can hit when both fields are full
    private static int CountPossibleTargets(TargetType targetType)
    {
        return targetType switch
        {
            TargetType.AllEnemies or TargetType.AllAllies => Player.ZoneCount,
            TargetType.AllOtherAllies                     => Player.ZoneCount - 1,
            TargetType.AllOthers                          => Player.ZoneCount * 2 - 1,
            TargetType.All                                => Player.ZoneCount * 2,
            _                                             => 1
        };
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// MOVE PHASE
//******************************************************************************************************
    // Every creature uses its best-scoring move. If nothing scores above 0 it still uses one,
    // since doing something is never worse than skipping.
    public static void ChooseMoves(Battle battle, Player player)
    {
        foreach (BattleCreature creature in battle.GetLivingCreatures(player))
        {
            List<(CreatureMove Move, BattleCreature? Target)> options = GetOptions(battle, creature);

            if (options.Count == 0)
                continue; // nothing it can use, so it does nothing this turn

            var best = PickBest(options, option => ScoreMove(battle, creature, option.Move, option.Target),
                                NearBestMovePercent);
            battle.ChooseMove(creature, best.Move, best.Target);
        }
    }

    // Every usable move paired with every target it could be aimed at (or null if it doesn't take one)
    private static List<(CreatureMove, BattleCreature?)> GetOptions(Battle battle, BattleCreature creature)
    {
        var options = new List<(CreatureMove, BattleCreature?)>();

        foreach (CreatureMove move in battle.GetUsableMoves(creature))
        {
            if (!Battle.IsChosenTargetType(move.Target))
            {
                options.Add((move, null));
                continue;
            }

            foreach (BattleCreature target in battle.GetValidTargets(creature, move.Target))
                options.Add((move, target));
        }

        return options;
    }

    // How good a move would be right now: the sum of its actions' scores
    private static int ScoreMove(Battle battle, BattleCreature actor, CreatureMove move, BattleCreature? chosenTarget)
    {
        int score = 0;

        foreach (Action action in move.Actions)
        {
            List<BattleCreature> targets = Battle.IsChosenTargetType(action.Target) && chosenTarget != null
                ? new List<BattleCreature> { chosenTarget }
                : battle.GetValidTargets(actor, action.Target);

            if (targets.Count == 0)
                continue;

            int total = targets.Sum(target => ScoreAction(battle, actor, action, target)) * action.HitCount;

            // A random target type only hits one of them, so count the average
            if (IsRandomTargetType(action.Target))
                total /= targets.Count;

            score += total;
        }

        return score;
    }

    // How good one hit of an action on one target would be. Helping allies or hurting enemies
    // is positive, the other way round is negative.
    private static int ScoreAction(Battle battle, BattleCreature actor, Action action, BattleCreature target)
    {
        // Conditions like "only Grass creatures" can make an action skip this target
        int? conditionalAmount = battle.GetConditionalAmount(action, actor, target);
        if (conditionalAmount == null)
            return 0;
        int amount = conditionalAmount.Value;

        bool isEnemy = battle.GetEnemies(actor).Contains(target);
        int sign = isEnemy ? -1 : 1; // for effects that are good on allies and bad on enemies

        switch (action.Effect)
        {
            case EffectType.Damage:
            {
                int damage = Math.Min(battle.EstimateDamage(action, actor, target), target.Health);
                bool kills = damage >= target.Health && target.RebirthsLeft == 0;
                int score = damage + (kills ? KillBonus : 0);

                if (isEnemy)
                    return score - target.GetEffectiveThorns(); // thorns hurt the attacker back

                // Hurting itself or an ally: fine if it survives, very bad if it doesn't
                return kills ? -KillBonus * 3 : -damage / 2;
            }

            case EffectType.Heal:
            {
                if (action.Modifier == StatModifierType.Percentage)
                    amount = target.GetEffectiveMaxHealth() * amount / 100;
                int missing = target.GetEffectiveMaxHealth() - target.Health;
                return sign * Math.Min(amount, missing);
            }

            case EffectType.StatChange:
                return ScoreStatChange(action.Stat, amount, action.Modifier, target, isEnemy);

            case EffectType.ApplyStatus:
            {
                int value = ScoreStatus(action.Status, action.StatusStacks, target, battle, actor) * action.StatusChance / 100;
                return isEnemy == IsHarmful(action.Status) ? value : -value;
            }

            case EffectType.CureStatus:
            {
                int value = action.CureStatuses.Where(target.HasStatus).Count() * 60;
                return sign * value;
            }

            default:
                return 0;
        }
    }

    // Raising an ally's stat or lowering an enemy's. A stat can't go below 0, so lowering one
    // that's already at 0 is worth nothing.
    private static int ScoreStatChange(StatType stat, int change, StatModifierType modifier, BattleCreature target, bool isEnemy)
    {
        int current = target.GetEffectiveStat(stat);

        if (modifier == StatModifierType.Percentage)
            change = current * change / 100;

        if (change < 0)
            change = -Math.Min(-change, current);

        int value = stat switch
        {
            StatType.Attack    => change * 3 / 2, // lasts the rest of the battle, so worth more than one hit
            StatType.Armor     => change * 2,
            StatType.Thorns    => change,
            StatType.MaxHealth => change / 2,
            StatType.Speed     => change / 3,
            _                  => change / 2
        };

        return isEnemy ? -value : value;
    }

    // Rough worth of a status on a creature (before deciding if that's good or bad for us)
    private static int ScoreStatus(StatusType status, int stacks, BattleCreature target, Battle battle, BattleCreature actor)
    {
        if (target.Immunities.Contains(status))
            return 0;

        stacks = Math.Max(1, stacks);

        switch (status)
        {
            case StatusType.Burn:     return target.HasStatus(status) ? 0 : 100;
            case StatusType.Paralyze: return target.HasStatus(status) ? 0 : 80;
            case StatusType.Freeze:   return target.HasStatus(status) ? 0 : 60;
            case StatusType.Poison:   return stacks * 8;
            case StatusType.Bleed:    return stacks * 8;
            case StatusType.Frostbite: return stacks * 10;

            // Blocking is only worth it if the other side can actually hit
            case StatusType.Blocking:
                return battle.GetEnemies(target).Any(enemy => !enemy.IsDead && !enemy.IsEmpty && enemy.GetEffectiveAttack() > 0)
                    ? stacks * 30
                    : 0;

            // Taunt protects allies, so it's worth a lot when an ally could die to one enemy hit
            // and this creature can take that hit instead
            case StatusType.Taunt:
            {
                if (target.HasStatus(status))
                    return 0;

                int biggestHit = battle.GetEnemies(target)
                    .Where(enemy => !enemy.IsEmpty && !enemy.IsDead)
                    .Select(enemy => enemy.GetEffectiveAttack())
                    .DefaultIfEmpty(0)
                    .Max();

                bool allyInDanger = battle.GetAllies(target)
                    .Any(ally => ally != target && !ally.IsEmpty && !ally.IsDead && ally.Health <= biggestHit);

                return allyInDanger && target.Health > biggestHit ? 300 : 20;
            }

            default:
                return 30;
        }
    }

    // Statuses you want on enemies rather than on your own creatures
    private static bool IsHarmful(StatusType status)
    {
        return status is not (StatusType.Blocking or StatusType.Taunt);
    }

    private static bool IsRandomTargetType(TargetType targetType)
    {
        return targetType is TargetType.RandomEnemy or TargetType.RandomAlly or TargetType.RandomOtherAlly;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// HELPERS
//******************************************************************************************************
    // A random item from the ones scoring at least nearBestPercent % of the highest score
    // (100 = only the best ones, with ties broken at random). If the best score isn't above 0,
    // only the best ones count, since a % of a negative score doesn't make sense.
    private static T PickBest<T>(List<T> items, Func<T, int> score, int nearBestPercent = 100)
    {
        List<int> scores = items.Select(score).ToList();
        int bestScore = scores.Max();
        int cutoff = bestScore > 0 ? bestScore * nearBestPercent / 100 : bestScore;

        List<T> candidates = items.Where((item, index) => scores[index] >= cutoff).ToList();
        return candidates[GameRandom.Next(candidates.Count)];
    }
}

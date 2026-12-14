using System;
using System.Collections.Generic;
using System.Linq;

// The computer opponent's decisions. It makes its choices through the same Battle methods the user does.
//
// It isn't clever, it just follows a few rules of thumb:
//  - Set phase:  fill empty zones with the best creature cards in hand, sacrifice a creature whose
//                Attack has been crippled if there's a better card to replace it with, then play
//                the Action Cards that are clearly worth it right now (the rest are kept for later)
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

    // An Action Card is only played if it scores at least this much (about a +30 Attack buff),
    // so e.g. a cure is kept until something needs curing
    private const int MinActionCardScore = 40;

    // What drawing one card is worth (a new creature or Action Card to play later)
    private const int CardDrawValue = 60;

    // What making the opponent discard one card is worth: from the hand it's a card they were
    // about to use; from the deck it's one they might have drawn much later
    private const int HandDiscardValue = 50;
    private const int DeckDiscardValue = 15;


//******************************************************************************************************
// SET PHASE
//******************************************************************************************************
    // The whole set phase: creatures first, then Action Cards (so the creatures it just set can be buffed too)
    public static void PlaySetPhase(Battle battle, Player player)
    {
        SetCreatures(battle, player);
        PlayActionCards(battle, player);
    }

    public static void SetCreatures(Battle battle, Player player)
    {
        Player opponent = battle.UserPlayer == player ? battle.EnemyPlayer : battle.UserPlayer;

        // Empty zones first: they cost nothing to fill
        for (int zone = 1; zone <= Player.ZoneCount; zone++)
        {
            if (!player.Creatures[zone - 1].IsEmpty || !player.HasCreatureInHand())
                continue;

            List<CreatureCard> creatureCards = player.Hand.OfType<CreatureCard>().ToList();
            CreatureCard card = GameRandom.Next(100) < RandomCardChance
                ? creatureCards[GameRandom.Next(creatureCards.Count)]
                : PickBestCard(player, opponent);

            battle.SetCreature(player, card, zone);
        }

        // Then replace crippled creatures, if the player can afford the prize.
        // Always with the best card: paying life for a random one would be a waste.
        for (int zone = 1; zone <= Player.ZoneCount; zone++)
        {
            BattleCreature current = player.Creatures[zone - 1];

            if (current.IsEmpty || !IsCrippled(current) || !player.CanSetCreature(zone) || !player.HasCreatureInHand())
                continue;

            CreatureCard replacement = PickBestCard(player, opponent);

            if (replacement.Attack > current.GetEffectiveAttack())
                battle.SetCreature(player, replacement, zone);
        }
    }

    // Plays each Action Card that scores well enough, on the creature it helps most
    public static void PlayActionCards(Battle battle, Player player)
    {
        foreach (ActionCard card in player.Hand.OfType<ActionCard>().ToList())
        {
            List<BattleCreature> living = battle.GetLivingCreatures(player);
            if (living.Count == 0)
                return;

            // Cards without a target affect everyone, so there's only one way to play them
            List<BattleCreature?> options = card.NeedsTarget()
                ? living.Cast<BattleCreature?>().ToList()
                : new List<BattleCreature?> { null };

            BattleCreature? target = PickBest(options, option => ScoreActionCard(battle, player, card, option));

            if (ScoreActionCard(battle, player, card, target) >= MinActionCardScore)
                battle.PlayActionCard(player, card, target);
        }
    }

    // What an Action Card would do for the player, scored like a move: each creature it affects
    // counts as using the card's actions on itself
    private static int ScoreActionCard(Battle battle, Player player, ActionCard card, BattleCreature? target)
    {
        return battle.GetActionCardTargets(player, card, target)
            .Sum(creature => card.Actions.Sum(action => ScoreAction(battle, creature, action, creature) * action.HitCount));
    }

    // Its Attack has been knocked down to half or less, and it relies on Attack to deal damage
    private static bool IsCrippled(BattleCreature creature)
    {
        bool usesAttack = creature.GetMoves()
            .SelectMany(move => move.Actions)
            .Any(action => action.Effect == EffectType.Damage && !action.FlatDamage);

        return usesAttack && creature.GetEffectiveAttack() * 100 <= creature.BaseAttack * CrippledAttackPercent;
    }

    // The creature card in hand with the highest score (ties go to a random one)
    private static CreatureCard PickBestCard(Player player, Player opponent)
    {
        return PickBest(player.Hand.OfType<CreatureCard>().ToList(), card => ScoreCard(card, player, opponent));
    }

    // Rough worth of a card, judged from the card alone (the battle hasn't happened yet):
    //   its best move + its every-turn abilities + a share of its health (counting rebirths),
    //   plus a bonus if one of its attacks is super effective against a creature the opponent has out
    private static int ScoreCard(CreatureCard card, Player owner, Player opponent)
    {
        int bestMove = card.GetMoves()
            .Select(move => move.Actions.Sum(action => ScoreActionOnPaper(action, card, owner)))
            .DefaultIfEmpty(0)
            .Max();

        int abilities = card.Abilities
            .Where(ability => ability.Trigger is TriggerType.EndOfTurn or TriggerType.Aura)
            .Sum(ability => ability.Actions.Sum(action => ScoreActionOnPaper(action, card, owner)));

        int health = card.Health + card.Health * card.Rebirths * card.RebirthHealth / 100;

        int score = bestMove + abilities + health / 3;

        // Its best element matchup against what the opponent has out: +25% Attack for super effective,
        // +50% for extremely effective. (Weak matchups aren't counted against it: it can pick another target.)
        List<BattleCreature> enemies = opponent.Creatures.Where(enemy => !enemy.IsEmpty && !enemy.IsDead).ToList();
        int bestPercent = card.GetMoves()
            .SelectMany(move => move.Actions)
            .Where(action => action.Effect == EffectType.Damage)
            .SelectMany(action => enemies.Select(enemy => Battle.GetElementalPercent(action, enemy)))
            .DefaultIfEmpty(100)
            .Max();

        if (bestPercent > 100)
            score += card.Attack * (bestPercent - 100) / 100;

        return score;
    }

    // What an action is worth per use, assuming it hits as many creatures as its target type allows
    // and every hit lands. Hitting both enemies counts double, 3 hits count triple, and so on.
    private static int ScoreActionOnPaper(Action action, CreatureCard card, Player owner)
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
            EffectType.HitCountChange => card.Attack * action.Amount * 2, // more hits every turn adds up
            EffectType.ModifyStatus => 40,
            EffectType.Kill        => KillBonus,
            EffectType.DiscardCards => (action.Player == PlayerTargetType.Self ? -1 : 1) * action.Amount
                                       * (action.From == CardSource.Deck ? DeckDiscardValue : HandDiscardValue),
            EffectType.DrawCards   => action.Player == PlayerTargetType.Enemy ? 0 : CardDrawValue * action.Amount,
            _                      => 0
        };

        return valuePerTarget * CountTargetsOnPaper(action, card, owner);
    }

    // How many creatures an action would affect. Actions that only affect a tribe or element
    // (e.g. "+75 Attack to Beast allies") only count the allies that match: the card itself,
    // plus the owner's creatures on the field and in hand, up to the number of zones.
    private static int CountTargetsOnPaper(Action action, CreatureCard card, Player owner)
    {
        int possible = CountPossibleTargets(action.Target);

        if (action.CondTribe == TribeType.None && action.CondElement == ElementType.None)
            return possible;

        bool Matches(TribeType tribe, Func<ElementType, bool> hasElement) =>
            (action.CondTribe == TribeType.None || tribe == action.CondTribe) &&
            (action.CondElement == ElementType.None || hasElement(action.CondElement));

        // The condition is about the creature using the action, not the targets
        if (action.CondSubject == ConditionSubject.Actor)
            return Matches(card.Tribe, card.HasElement) ? possible : 0;

        bool hitsSelf = action.Target is TargetType.Self or TargetType.SingleAlly or TargetType.RandomAlly or TargetType.AllAllies;
        bool hitsOtherAllies = action.Target is TargetType.SingleAlly or TargetType.SingleOtherAlly or TargetType.RandomAlly
                                             or TargetType.RandomOtherAlly or TargetType.AllAllies or TargetType.AllOtherAllies;

        // Conditions on enemies can't be predicted, so count every target
        if (!hitsSelf && !hitsOtherAllies)
            return possible;

        int count = hitsSelf && Matches(card.Tribe, card.HasElement) ? 1 : 0;

        if (hitsOtherAllies)
        {
            int onField = owner.Creatures.Count(ally => !ally.IsEmpty && !ally.IsDead && Matches(ally.Tribe, ally.HasElement));
            int inHand = owner.Hand.OfType<CreatureCard>().Count(other => other != card && Matches(other.Tribe, other.HasElement));
            count += Math.Min(onField + inHand, Player.ZoneCount - 1);
        }

        return Math.Min(count, possible);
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

            int total = targets.Sum(target => ScoreAction(battle, actor, action, target)) * actor.GetHitCount(move, action);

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

                // A status it applies can remove one already there (e.g. a Burn melting our Frostbite)
                if (!kills && action.Status != StatusType.None)
                    score += ScoreRemovedStatuses(battle, actor, action.Status, target, isEnemy) * action.StatusChance / 100;

                if (isEnemy)
                    return score - target.GetEffectiveThorns(); // thorns hurt the attacker back

                // Hurting itself or an ally: fine if it survives, very bad if it doesn't
                return kills ? -KillBonus * 3 : -damage / 2;
            }

            // Worth the target's remaining HP plus the kill. Not worth spending a limited move on
            // a creature a normal attack would finish anyway (e.g. save Final Blow).
            case EffectType.Kill:
            {
                if (!isEnemy)
                    return -KillBonus * 3;

                bool normalAttackKills = battle.GetUsableMoves(actor)
                    .Where(move => !move.HasUseLimit)
                    .SelectMany(move => move.Actions.Where(a => a.Effect == EffectType.Damage && a.Target != TargetType.Self))
                    .Any(a => battle.EstimateDamage(a, actor, target) >= target.Health);
                if (normalAttackKills)
                    return 1;

                int kill = target.RebirthsLeft == 0 ? KillBonus : 0;
                return target.Health + kill - target.GetEffectiveThorns();
            }

            case EffectType.Heal:
            {
                if (action.Modifier == StatModifierType.Percentage)
                    amount = target.GetEffectiveMaxHealth() * amount / 100;
                int missing = target.GetEffectiveMaxHealth() - target.Health;
                return sign * Math.Min(amount, missing);
            }

            case EffectType.StatChange:
                return ScoreStatChange(battle, action.Stat, amount, action.Modifier, target, isEnemy);

            // Worth whatever it undoes: good after a debuff, bad after a buff
            case EffectType.ResetStat:
                return ScoreStatChange(battle, action.Stat, target.GetResetChange(action.Stat), StatModifierType.Flat, target, isEnemy);

            case EffectType.ApplyStatus:
            {
                int value = ScoreStatus(action.Status, action.StatusStacks, target, battle, actor);
                value = isEnemy == IsHarmful(action.Status) ? value : -value;
                value += ScoreRemovedStatuses(battle, actor, action.Status, target, isEnemy);
                return value * action.StatusChance / 100;
            }

            case EffectType.CureStatus:
            {
                int value = action.CureStatuses.Count(status => target.HasStatus(status) && target.GetStatus(status).CanBeCured()) * 60;
                return sign * value;
            }

            // Roughly one more (or one less) attack every turn from now on
            case EffectType.HitCountChange:
                return sign * target.GetEffectiveAttack() * amount;

            // Worth what it adds to the status: the extra damage over a few turns, or keeping it around
            case EffectType.ModifyStatus:
            {
                Status status = target.GetStatus(action.Status);
                int value = 0;

                if (amount != 0)
                    value += status.Stacks * status.DamagePerStack * amount / 100 * 3 + 10;
                if (action.Incurable && status.CanBeCured())
                    value += status.IsActive() ? 40 : 15;
                if (action.Permanent && !status.NeverWearsOff())
                    value += status.IsActive() ? 40 : 15;

                return isEnemy == IsHarmful(action.Status) ? value : -value;
            }

            // Only the cards that fit in the hand count (the rest are burned)
            case EffectType.DrawCards:
            {
                if (action.Player == PlayerTargetType.Enemy)
                    return 0;
                Player owner = battle.GetOwner(actor);
                int drawn = Math.Min(amount, Math.Min(owner.Deck.Count, Player.MaxHandSize - owner.Hand.Count));
                return CardDrawValue * Math.Max(0, drawn);
            }

            // Only the cards that can actually be discarded count (the AI looks at the real cards,
            // so it won't waste a "discard a Fire creature" move on an opponent with none)
            case EffectType.DiscardCards:
            {
                Player owner = battle.GetOwner(actor);
                Player opponent = owner == battle.UserPlayer ? battle.EnemyPlayer : battle.UserPlayer;
                int valuePerCard = action.From == CardSource.Deck ? DeckDiscardValue : HandDiscardValue;

                int Discardable(Player player) =>
                    Math.Min(amount, (action.From == CardSource.Deck ? player.Deck.Cards : player.Hand).Count(action.MatchesCard));

                int value = 0;
                if (action.Player is PlayerTargetType.Enemy or PlayerTargetType.Both)
                    value += Discardable(opponent) * valuePerCard;
                if (action.Player is PlayerTargetType.Self or PlayerTargetType.Both)
                    value -= Discardable(owner) * valuePerCard;
                return value;
            }

            default:
                return 0;
        }
    }

    // Raising an ally's stat or lowering an enemy's. A stat can't go below 0, so lowering one
    // that's already at 0 is worth nothing.
    private static int ScoreStatChange(Battle battle, StatType stat, int change, StatModifierType modifier, BattleCreature target, bool isEnemy)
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
            StatType.Speed     => change / 3 + SpeedOrderBonus * CountSpeedSwaps(battle, target, current, change),
            _                  => change / 2
        };

        return isEnemy ? -value : value;
    }

    // Extra worth of a speed change for each opposing creature it makes the target faster than
    // (or slower than, which counts against it): going first is what speed is for
    private const int SpeedOrderBonus = 40;

    private static int CountSpeedSwaps(Battle battle, BattleCreature target, int speed, int change)
    {
        int swaps = 0;

        foreach (BattleCreature opponent in battle.GetEnemies(target).Where(enemy => !enemy.IsEmpty && !enemy.IsDead))
        {
            int theirSpeed = opponent.GetEffectiveSpeed();

            if (speed <= theirSpeed && speed + change > theirSpeed)
                swaps++;    // now goes first
            else if (speed > theirSpeed && speed + change <= theirSpeed)
                swaps--;    // now goes second
        }

        return swaps;
    }

    // What we gain or lose from the statuses that applying this one would remove (see StatusLibrary),
    // e.g. burning an enemy covered in our Frostbite throws that Frostbite away
    private static int ScoreRemovedStatuses(Battle battle, BattleCreature actor, StatusType applied, BattleCreature target, bool isEnemy)
    {
        if (target.Immunities.Contains(applied))
            return 0; // it won't land, so nothing gets removed

        int total = 0;
        foreach (Status removed in target.Statuses.Where(status => status.IsActive() && status.CanBeCured()
                                                                   && StatusLibrary.GetRemoves(applied).Contains(status.Type)))
        {
            int worth = ScoreStatus(removed.Type, removed.Stacks, target, battle, actor, countIfPresent: true);
            total += isEnemy == IsHarmful(removed.Type) ? -worth : worth;
        }
        return total;
    }

    // Rough worth of a status on a creature (before deciding if that's good or bad for us).
    // Normally a status it already has is worth nothing more; countIfPresent values the one it has.
    private static int ScoreStatus(StatusType status, int stacks, BattleCreature target, Battle battle, BattleCreature actor,
                                   bool countIfPresent = false)
    {
        if (target.Immunities.Contains(status))
            return 0;

        stacks = Math.Max(1, stacks);

        // Damage statuses hit harder on a creature that takes extra damage from them (e.g. Poisonous Ruin)
        int damagePercent = target.GetStatus(status).GetDamagePercent();

        switch (status)
        {
            case StatusType.Burn:     return !countIfPresent && target.HasStatus(status) ? 0 : 100 * damagePercent / 100;
            case StatusType.Paralyze: return !countIfPresent && target.HasStatus(status) ? 0 : 80;
            case StatusType.Freeze:   return !countIfPresent && target.HasStatus(status) ? 0 : 60;
            case StatusType.Poison:   return stacks * 8 * damagePercent / 100;
            case StatusType.Bleed:    return stacks * 8 * damagePercent / 100;
            case StatusType.Frostbite: return stacks * 10 * damagePercent / 100;

            // Blocking is only worth it if the other side can actually hit
            case StatusType.Blocking:
                return battle.GetEnemies(target).Any(enemy => !enemy.IsDead && !enemy.IsEmpty && enemy.GetEffectiveAttack() > 0)
                    ? stacks * 30
                    : 0;

            // Elusive is worth about half of what the enemies could hit it for this turn
            // (they might have aimed elsewhere anyway), a lot more if that would kill it
            case StatusType.Elusive:
            {
                if (!countIfPresent && target.HasStatus(status))
                    return 0;

                int threat = battle.GetEnemies(target)
                    .Where(enemy => !enemy.IsEmpty && !enemy.IsDead)
                    .Sum(enemy => battle.GetUsableMoves(enemy)
                        .Where(move => move.Target is TargetType.SingleEnemy or TargetType.Anyone)
                        .SelectMany(move => move.Actions.Where(action => action.Effect == EffectType.Damage))
                        .Select(action => battle.EstimateDamage(action, enemy, target))
                        .DefaultIfEmpty(0)
                        .Max());

                int value = Math.Min(threat, target.Health) / 2;
                if (threat >= target.Health)
                    value += KillBonus;
                return value + (stacks - 1) * 20; // extra turns help later
            }

            // Taunt protects allies, so it's worth a lot when an ally could die to one enemy hit
            // and this creature can take that hit instead
            case StatusType.Taunt:
            {
                if (!countIfPresent && target.HasStatus(status))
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
        return status is not (StatusType.Blocking or StatusType.Taunt or StatusType.Elusive);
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

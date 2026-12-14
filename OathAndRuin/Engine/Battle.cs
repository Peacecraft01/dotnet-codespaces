using System;
using System.Collections.Generic;
using System.Linq;

public class Battle
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public Player       UserPlayer          { get; private set; } = new Player();
    public Player       EnemyPlayer         { get; private set; } = new Player();
    public int          Turn                { get; private set; } = 1;
    public BattlePhase  Phase               { get; private set; } = BattlePhase.NotStarted;

    public const int    OpeningHandSize     = 5;
    public const int    OpeningCreatures    = 4;    // at least this many of the opening hand are creatures
    public const int    TurnLimit           = 100;  // if nobody has won after this many turns, the game is a draw

    // Abilities that have been triggered but haven't gone off yet
    private List<TriggeredAbility>  PendingAbilities    = new();

    // Dead creatures whose death has already been handled (prize paid, death triggers queued).
    // Dead creatures stay in their zone until all triggers are resolved, then get removed.
    private HashSet<BattleCreature> HandledDeaths       = new();
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public Battle (Player user, Player enemy)
    {
        UserPlayer = user;
        EnemyPlayer = enemy;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// TURN ORDER OF OPERATIONS
//******************************************************************************************************
    // The battle runs one step at a time, so a console, web page or Unity scene can show it
    // and wait for the player's choices in between. Each turn goes:
    //
    //   StartMatch()                      deals opening hands, starts turn 1      -> SetCreatures
    //   (draw phase happens automatically at the start of every turn)
    //   SetCreature(player, card, zone)   any number of times, for both players
    //   PlayActionCard(player, card, target)  any number of times, for both players
    //   FinishSetPhase()                  empty field check, auras                -> ChooseMoves
    //   ChooseMove(creature, move, target) for each creature (skipped ones do nothing)
    //   ResolveTurn()                     battle, status effects, end of turn,
    //                                     then the next turn's draw phase         -> SetCreatures
    //
    // Any step that ends the game moves the battle to GameOver instead.

    // Shuffles both decks, draws everyone's opening hand and starts turn 1
    public void StartMatch()
    {
        if (Phase != BattlePhase.NotStarted)
            throw new InvalidOperationException("The match has already started.");

        foreach (Player player in new[] { UserPlayer, EnemyPlayer })
        {
            player.Deck.Shuffle();
            DealOpeningHand(player);
        }

        BattleLog.Write("Both players draw " + OpeningHandSize + " cards.\n");
        StartTurn();
    }

    // OpeningHandSize cards, at least OpeningCreatures of them creatures (if the deck has that many):
    // the first creatures from the top of the shuffled deck, then the top cards, whatever they are
    private void DealOpeningHand(Player player)
    {
        for (int i = 0; i < OpeningCreatures; i++)
            player.DrawFirstCreature();

        while (player.Hand.Count < OpeningHandSize && player.DrawCard() != null)
        {
            // keep drawing until the hand is full or the deck runs out
        }
    }

    // Ends the set phase for both players. A player with nothing on the field loses (no stalling).
    public void FinishSetPhase()
    {
        RequirePhase(BattlePhase.SetCreatures);

        foreach (Player player in new[] { UserPlayer, EnemyPlayer })
        {
            if (player.NoMoreCreatures())
            {
                BattleLog.Write(player.Name + " has no creatures on the field and loses!\n");
                player.Kill();
            }
        }

        if (WeHaveAWinner())
        {
            Phase = BattlePhase.GameOver;
            return;
        }

        // Every creature starts the move selection with no move picked (skipping is allowed)
        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures))
            creature.ClearActiveMove();

        RecalculateAuras(); // picks up auras from creatures that were just set
        Phase = BattlePhase.ChooseMoves;
    }

    // Plays out the rest of the turn using the moves that were chosen,
    // then starts the next turn (or ends the game).
    public void ResolveTurn()
    {
        foreach (BattleStep step in ResolveTurnStepByStep())
        {
            // nothing to show, just run every step
        }
    }

    // The same as ResolveTurn, but it pauses at every moment of the turn (a creature about to act,
    // damage dealt, a status ticking...) so a screen can show the battle step by step.
    // Nothing happens until you go through the steps (e.g. with foreach), and the turn
    // is only over once you've gone through all of them.
    public IEnumerable<BattleStep> ResolveTurnStepByStep()
    {
        RequirePhase(BattlePhase.ChooseMoves);
        Phase = BattlePhase.Resolving;

        foreach (BattleStep step in ExecuteBattlePhase())
            yield return step;

        foreach (BattleStep step in ExecuteStatusEffects())
            yield return step;

        foreach (BattleStep step in TriggerEndOfTurnAbilities())
            yield return step;

        if (WeHaveAWinner())
        {
            Phase = BattlePhase.GameOver;
            yield break;
        }

        if (Turn >= TurnLimit)
        {
            BattleLog.Write("\nThe turn limit (" + TurnLimit + ") was reached. The game is a draw!\n");
            Phase = BattlePhase.GameOver;
            yield break;
        }

        Turn++;
        StartTurn();
    }

    private void StartTurn()
    {
        ExecuteDrawPhase();
        DrawCreatureIfFieldIsEmpty(UserPlayer);
        DrawCreatureIfFieldIsEmpty(EnemyPlayer);

        BattleLog.Write("\n===== TURN " + Turn + ": CREATURE SET PHASE =====\n");
        Phase = BattlePhase.SetCreatures;
    }

    private void RequirePhase(BattlePhase phase)
    {
        if (Phase != phase)
            throw new InvalidOperationException("This can only be done in the " + phase + " phase, but the battle is in the " + Phase + " phase.");
    }
//______________________________________________________________________________________________________
    
    
    
//******************************************************************************************************
// DRAW PHASE
//******************************************************************************************************
    private void ExecuteDrawPhase()
    {
        BattleLog.Write("\n===== TURN " + Turn + ": DRAW PHASE =====\n");

        DrawCards(UserPlayer, 1);
        DrawCards(EnemyPlayer, 1);
    }

    // Safety net: a player with no creatures on the field and none in hand would lose at the end
    // of the set phase, even with a hand full of Action Cards. So they get the first creature in
    // their deck. Only a player whose deck has no creatures left can lose this way.
    private void DrawCreatureIfFieldIsEmpty(Player player)
    {
        if (!player.NoMoreCreatures() || player.HasCreatureInHand())
            return;

        CreatureCard? card = player.DrawFirstCreature();

        if (card == null)
            BattleLog.Write("  " + player.Name + " has no creatures left, not even in their deck!\n");
        else if (player == UserPlayer)
            BattleLog.Write("  Your field is empty, so you draw a creature from your deck: " + card.ToShortString() + "\n");
        else
            BattleLog.Write("  " + player.Name + "'s field is empty, so they draw a creature from their deck.\n");
    }

    // Draws cards one at a time for a player, explaining what happened to each.
    // Used by the Draw Phase and by DrawCards actions.
    public void DrawCards(Player player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            bool handWasFull = player.IsHandFull();
            Card? card = player.DrawCard();

            if (card == null)
            {
                BattleLog.Write("  " + player.Name + "'s deck is empty, no card drawn.\n");
                return;
            }

            if (handWasFull)
                BattleLog.Write("  " + player.Name + "'s hand is full! " + card.Name + " was burned.\n");
            else if (player == UserPlayer)
                BattleLog.Write("  You drew: " + card.ToShortString() + "\n");
            else
                BattleLog.Write("  " + player.Name + " drew a card.\n");
        }
    }

    // Discards random cards from the player's hand or deck, only ones the action allows
    // (e.g. "1 Fire creature card"). Discarded cards are shown to both players.
    // Stops early if there are no matching cards left.
    public void DiscardCards(Player player, Action action, int count)
    {
        string pile = action.From == CardSource.Deck ? "deck" : "hand";

        for (int i = 0; i < count; i++)
        {
            Card? card = player.DiscardRandomCard(action.From, action.MatchesCard);

            if (card == null)
            {
                BattleLog.Write("  " + player.Name + " has no " + action.GetCardTypeText(true) + " left in their " + pile + " to discard.\n");
                return;
            }

            BattleLog.Write("  " + player.Name + " discarded " + card.Name + " from their " + pile + ".\n");
        }
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// CREATURE SET PHASE
//******************************************************************************************************
    // Both players set creatures from their hand without seeing what the other is doing.
    // Nothing triggers here: setting a creature on an occupied zone sacrifices the old one,
    // which skips its death abilities and rebirths but still costs its prize.

    // Sets a card from the player's hand into a zone (1 to Player.ZoneCount), sacrificing whatever was there.
    // Returns false (and changes nothing) if that isn't allowed, e.g. the sacrifice would end the game.
    public bool SetCreature(Player player, CreatureCard card, int zone)
    {
        RequirePhase(BattlePhase.SetCreatures);

        if (!player.Hand.Contains(card) || zone < 1 || zone > Player.ZoneCount)
            return false;

        BattleCreature current = player.Creatures[zone - 1];

        if (!player.CanSetCreature(zone))
        {
            if (player == UserPlayer)
                BattleLog.Write("You can't sacrifice " + current.Name + ", its prize would bring your life to 0.\n");
            return false;
        }

        // The enemy's set phase is hidden, so only the user's own choices are announced
        if (player == UserPlayer)
        {
            if (!current.IsEmpty)
                BattleLog.Write("You sacrificed " + current.Name + " (-" + current.Prize + " life).\n");
            BattleLog.Write("You set " + card.Name + " in zone " + zone + ".\n\n");
        }

        player.SetCreature(card, zone);
        player.Creatures[zone - 1].EnterField(Turn); // it can pick a move this turn

        QueueTrigger(TriggerType.OnEnter, player.Creatures[zone - 1]);
        ResolveDeathsAndTriggers();
        return true;
    }

    // Plays an Action Card from the player's hand. Cards that need a target (SingleAlly) go on one
    // of the player's own living creatures; the rest affect all of them and take null.
    // Returns false (and changes nothing) if that isn't allowed.
    public bool PlayActionCard(Player player, ActionCard card, BattleCreature? target)
    {
        RequirePhase(BattlePhase.SetCreatures);

        if (!player.Hand.Contains(card))
            return false;

        List<BattleCreature> targets = GetActionCardTargets(player, card, target);
        if (targets.Count == 0)
            return false;

        string onWho = card.NeedsTarget() ? " on " + targets[0].Name : "";
        string who = player == UserPlayer ? "You" : player.Name;
        BattleLog.Write(who + " played " + card.Name + onWho + ".\n");

        player.Hand.Remove(card);

        // There's no other creature involved, so each target counts as using the action on itself
        foreach (Action action in card.Actions)
        {
            foreach (BattleCreature creature in targets)
            {
                for (int hit = 0; hit < action.HitCount; hit++)
                    ApplyAction(action, creature, creature);
            }
        }

        BattleLog.Write("\n");
        return true;
    }

    // Who an Action Card would affect: the chosen creature if it's one of the player's own living
    // creatures, or all of them for cards without a target. Empty if the card can't be played that way.
    public List<BattleCreature> GetActionCardTargets(Player player, ActionCard card, BattleCreature? target)
    {
        List<BattleCreature> living = GetLivingCreatures(player);

        if (!card.NeedsTarget())
            return living;

        return target != null && living.Contains(target)
            ? new List<BattleCreature> { target }
            : new List<BattleCreature>();
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// MOVE/TARGET SELECTIONS
//******************************************************************************************************
    // Picks the move a creature will use this turn and, for Single*/Anyone moves, its target.
    // Pass "new CreatureMove()" to skip. Returns false (and changes nothing) if the choice isn't valid.
    public bool ChooseMove(BattleCreature creature, CreatureMove move, BattleCreature? target)
    {
        RequirePhase(BattlePhase.ChooseMoves);

        if (creature.IsEmpty || creature.IsDead)
            return false;

        if (!move.NoMove && !GetUsableMoves(creature).Contains(move))
            return false;

        // Only moves with a chosen target type keep a target
        if (move.NoMove || !IsChosenTargetType(move.Target))
            target = null;
        else if (target != null && !GetValidTargets(creature, move.Target).Contains(target))
            return false;

        creature.SetActiveMove(move);
        creature.SetChosenTarget(target);
        return true;
    }

    // The moves a creature can pick this turn (not out of uses or on cooldown)
    public List<CreatureMove> GetUsableMoves(BattleCreature creature)
    {
        return creature.GetUsableMoves(Turn);
    }

    // Why a creature can't pick one of its moves this turn ("no uses left", "on cooldown..."),
    // or empty if it can
    public string GetUnusableReason(BattleCreature creature, CreatureMove move)
    {
        return creature.GetUnusableReason(move, Turn);
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// TARGETING
//******************************************************************************************************
    // Target types where one specific creature is picked when the move is selected
    public static bool IsChosenTargetType(TargetType targetType)
    {
        return targetType is TargetType.SingleAlly
                          or TargetType.SingleOtherAlly
                          or TargetType.SingleEnemy
                          or TargetType.Anyone;
    }

    // Every living creature that the target type could legally hit.
    // "attacker" is only needed for TargetType.Attacker (used by triggered abilities).
    public List<BattleCreature> GetValidTargets(BattleCreature actor, TargetType targetType, BattleCreature? attacker = null)
    {
        List<BattleCreature> allies = GetLivingCreatures(GetAllies(actor));
        List<BattleCreature> enemies = GetLivingCreatures(GetEnemies(actor));
        List<BattleCreature> everyone = allies.Concat(enemies).ToList();

        switch (targetType)
        {
            case TargetType.Self:
                return new() { actor };

            case TargetType.SingleAlly:
            case TargetType.RandomAlly:
            case TargetType.AllAllies:
                return allies;

            case TargetType.SingleOtherAlly:
            case TargetType.RandomOtherAlly:
            case TargetType.AllOtherAllies:
                return allies.Where(creature => creature != actor).ToList();

            // Elusive enemies can't be picked, but random and all-enemy moves still hit them
            case TargetType.SingleEnemy:
                return enemies.Where(CanBePicked).ToList();

            case TargetType.RandomEnemy:
            case TargetType.AllEnemies:
                return enemies;

            case TargetType.Anyone:
                return allies.Concat(enemies.Where(CanBePicked)).ToList();

            case TargetType.All:
                return everyone;

            case TargetType.AllOthers:
                return everyone.Where(creature => creature != actor).ToList();

            case TargetType.Attacker:
                if (attacker == null || attacker.IsDead)
                    return new();
                return new() { attacker };

            default:
                return new();
        }
    }

    // The creatures an action actually hits right now.
    //  - Chosen target types hit the chosen creature, if it's still a valid target
    //  - Random target types pick one valid target at random
    //  - Everything else hits all valid targets
    public List<BattleCreature> ResolveTargets(BattleCreature actor, TargetType targetType,
                                               BattleCreature? chosenTarget, BattleCreature? attacker = null)
    {
        List<BattleCreature> validTargets = GetValidTargets(actor, targetType, attacker);

        if (IsChosenTargetType(targetType))
        {
            BattleCreature? taunter = FindTaunter(actor, targetType, chosenTarget);
            if (taunter != null)
            {
                if (taunter != chosenTarget)
                    BattleLog.Write("  " + taunter.Name + " draws the attack!\n");
                return new() { taunter };
            }

            if (chosenTarget != null && validTargets.Contains(chosenTarget))
                return new() { chosenTarget };
            return new();
        }

        if (targetType is TargetType.RandomAlly or TargetType.RandomOtherAlly or TargetType.RandomEnemy)
        {
            BattleCreature? randomTarget = PickRandom(validTargets);
            if (randomTarget == null)
                return new();
            return new() { randomTarget };
        }

        return validTargets;
    }

    // Whether an enemy can pick this creature as the target of a move (not if it's Elusive)
    private static bool CanBePicked(BattleCreature creature)
    {
        return !creature.HasStatus(StatusType.Elusive);
    }

    // True if the move was aimed at an enemy that has become Elusive since, so it fizzles.
    // (Unless a Taunt pulls it onto another creature: then it goes off as usual.)
    private bool TargetSlippedAway(BattleCreature actor, CreatureMove move, BattleCreature? chosenTarget)
    {
        if (!IsChosenTargetType(move.Target) || chosenTarget == null || chosenTarget.IsDead)
            return false;

        if (!GetEnemies(actor).Contains(chosenTarget) || CanBePicked(chosenTarget))
            return false;

        return FindTaunter(actor, move.Target, chosenTarget) == null;
    }

    // A living enemy with Taunt (e.g. from Whirlpool) that pulls this single-target move onto itself,
    // or null if there isn't one. Only moves aimed at the taunter's side are pulled; moves on
    // your own allies and random-target moves aren't.
    private BattleCreature? FindTaunter(BattleCreature actor, TargetType targetType, BattleCreature? chosenTarget)
    {
        bool aimedAtEnemy = targetType == TargetType.SingleEnemy
            || (targetType == TargetType.Anyone && chosenTarget != null && GetEnemies(actor).Contains(chosenTarget));

        if (!aimedAtEnemy)
            return null;

        // An Elusive creature can't draw attacks: nobody can target it
        return GetLivingCreatures(GetEnemies(actor))
            .FirstOrDefault(creature => creature.HasStatus(StatusType.Taunt) && CanBePicked(creature));
    }

    public Player GetOwner(BattleCreature creature)
    {
        return UserPlayer.Creatures.Contains(creature) ? UserPlayer : EnemyPlayer;
    }

    public List<BattleCreature> GetAllies(BattleCreature creature)
    {
        return GetOwner(creature).Creatures;
    }

    public List<BattleCreature> GetEnemies(BattleCreature creature)
    {
        return GetOwner(creature) == UserPlayer ? EnemyPlayer.Creatures : UserPlayer.Creatures;
    }

    private List<BattleCreature> GetLivingCreatures(List<BattleCreature> creatures)
    {
        return creatures.Where(creature => !creature.IsEmpty && !creature.IsDead).ToList();
    }

    private BattleCreature? PickRandom(List<BattleCreature> creatures)
    {
        if (creatures.Count == 0)
            return null;
        return creatures[GameRandom.Next(creatures.Count)];
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// BATTLE PHASE FUNCTIONS
//******************************************************************************************************
    private IEnumerable<BattleStep> ExecuteBattlePhase()
    {
        while (true)
        {
            BattleCreature nextCreature = GetNextFastestCreature();
            if (nextCreature.IsEmpty || WeHaveAWinner()) break; //no more creatures with active moves or someone won

            CreatureMove move = nextCreature.ActiveMove;
            nextCreature.SpendMove(move, Turn);

            string usesText = "";
            int? usesLeft = nextCreature.GetUsesLeft(move);
            if (usesLeft != null)
                usesText = " (" + usesLeft + (usesLeft == 1 ? " use" : " uses") + " left)";

            BattleLog.Write(nextCreature.Name + " uses " + move.Name + usesText + "\n");
            yield return BattleStep.Acting(nextCreature, nextCreature.ChosenTarget, nextCreature.Name + " uses " + move.Name);

            if (TargetSlippedAway(nextCreature, move, nextCreature.ChosenTarget))
                BattleLog.Write("  " + nextCreature.ChosenTarget!.Name + " is Elusive, so " + move.Name + " fizzles!\n");
            else
                ExecuteActionList(nextCreature, move.Actions, nextCreature.ChosenTarget, move: move);
            nextCreature.ClearActiveMove();
            yield return BattleStep.Result(nextCreature);

            foreach (BattleStep step in ResolveDeathsAndTriggersStepByStep())
                yield return step;
        }
    }
    
    public BattleCreature GetNextFastestCreature()
    {
        BattleCreature fastest = new BattleCreature();
        int tiedCount = 0;

        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures))
        {
            // Skip creatures that cannot act
            if (creature.ActiveMove.NoMove || creature.IsDead || creature.IsEmpty)
                continue;

            // First eligible creature
            if (fastest.IsEmpty)
            {
                fastest = creature;
                tiedCount = 1;
                continue;
            }

            int priority = creature.ActiveMove.Priority;
            int fastestPriority = fastest.ActiveMove.Priority;

            int speed = creature.GetEffectiveSpeed();
            int fastestSpeed = fastest.GetEffectiveSpeed();

            // Higher priority always wins, regardless of speed
            if (priority > fastestPriority)
            {
                fastest = creature;
                tiedCount = 1;
            }
            // Same priority: compare speed
            else if (priority == fastestPriority)
            {
                if (speed > fastestSpeed)
                {
                    fastest = creature;
                    tiedCount = 1;
                }
                // Same priority AND speed: randomly break tie
                else if (speed == fastestSpeed)
                {
                    tiedCount++;

                    if (GameRandom.Next(tiedCount) == 0)
                        fastest = creature;
                }
            }
        }
        return fastest;
    }
    
    // Runs a list of actions for a creature. Used for both moves and triggered abilities.
    //  - chosenTarget:   the creature picked for Single*/Anyone targets (null if none)
    //  - attacker:       the creature that caused a trigger, for TargetType.Attacker (null if none)
    //  - allowDeadActor: lets a creature finish its actions even though it's dead (OnOwnDeath abilities)
    //  - move:           the move being used, so hits it has gained count (null for abilities)
    public void ExecuteActionList(BattleCreature actor, List<Action> actionList, BattleCreature? chosenTarget,
                                  BattleCreature? attacker = null, bool allowDeadActor = false, CreatureMove? move = null)
    {
        // A creature stops acting when it dies (e.g. from thorns), unless it's a death ability
        bool ActorCanAct() => allowDeadActor || !actor.IsDead;

        foreach (Action action in actionList)
        {
            if (!ActorCanAct()) break;

            // Card effects affect players' hands, not creatures, so they skip targeting
            if (action.IsCardEffect())
            {
                for (int hit = 0; hit < action.HitCount; hit++)
                    ApplyCardAction(action, actor);
                continue;
            }

            List<BattleCreature> targets = ResolveTargets(actor, action.Target, chosenTarget, attacker);

            if (targets.Count == 0 && IsChosenTargetType(action.Target))
                BattleLog.Write("  But the target is no longer there!\n");

            int hitCount = move == null ? action.HitCount : actor.GetHitCount(move, action);

            for (int hit = 0; hit < hitCount; hit++)
            {
                // Pick new targets for every hit after the first (e.g. random targets)
                if (hit > 0 && action.RetargetEachHit)
                    targets = ResolveTargets(actor, action.Target, chosenTarget, attacker);

                foreach (BattleCreature target in targets)
                {
                    if (ActorCanAct())
                        ApplyAction(action, actor, target);
                }
            }
        }
    }

    public void ApplyAction (Action action, BattleCreature actor, BattleCreature target)
    {
        if (target.IsEmpty || target.IsDead)
            return;

        int? conditionalAmount = GetConditionalAmount(action, actor, target);
        if (conditionalAmount == null)
        {
            // A Kill that fails its condition is a miss, e.g. Final Blow on a creature above half health
            if (action.Effect == EffectType.Kill)
                BattleLog.Write("  It missed! It only works if " + action.GetConditionRequirement() + ".\n");
            return;
        }
        int amount = conditionalAmount.Value;

        // Calculate the stack bonus before subsequent actions can cure the status.
        amount += GetStackBonus(action, target);

        switch (action.Effect)
        {
            case EffectType.Damage:
            {
                bool isSelfDamage = actor == target;
                int damage = CalculateDamage(action, actor, target, amount,
                                             GetCritMultiplier(action), GetElementalModifier(action, target));
                target.ApplyDamage(damage, DamageSource.Attack);

                //thorns hurt the attacker even if armor blocked all the damage, but never on self damage
                if (!isSelfDamage)
                    actor.ApplyDamage(target.GetEffectiveThorns(), DamageSource.Thorns);

                //being hit by another creature triggers the target's Attacked abilities
                if (!isSelfDamage)
                    QueueTrigger(TriggerType.Attacked, target, actor);
            
                if (RollStatusChance(action.StatusChance))
                    target.ApplyStatus(action.Status, action.StatusStacks);
                break;
            }
            
            // No damage is dealt, but it still counts as being hit: thorns and Attacked abilities happen
            case EffectType.Kill:
            {
                bool isSelf = actor == target;
                target.KillOutright();

                if (!isSelf)
                {
                    actor.ApplyDamage(target.GetEffectiveThorns(), DamageSource.Thorns);
                    QueueTrigger(TriggerType.Attacked, target, actor);
                }
                break;
            }

            case EffectType.StatChange:
                target.ApplyStatChange(action.Stat, amount, action.Modifier, action.Duration);
                break;
            
            case EffectType.Heal:
                // A Percentage heal is a % of the target's max health (100% = full heal)
                if (action.Modifier == StatModifierType.Percentage)
                    amount = target.GetEffectiveMaxHealth() * amount / 100;
                target.ApplyHeal(amount);
                break;
            
            case EffectType.ApplyStatus:
                if (RollStatusChance(action.StatusChance))
                    target.ApplyStatus(action.Status, action.StatusStacks);
                break;
                
            case EffectType.CureStatus:
                foreach (StatusType status in action.CureStatuses)
                    target.CureStatus(status);
                break;

            case EffectType.HitCountChange:
                target.ChangeHitCount(action.Move, amount);
                break;

            case EffectType.ResetStat:
                target.ResetStat(action.Stat);
                break;

            case EffectType.ModifyStatus:
                target.ModifyStatus(action.Status, amount, action.Incurable, action.Permanent);
                break;
        }

        // Anything above could have killed an aura's creature or changed an aura's condition
        RecalculateAuras();
    }

    // Draws, discards or creates cards. Conditions are checked against the creature using the action,
    // since there's no target creature (e.g. "draw 2 cards if this creature is below half health").
    public void ApplyCardAction(Action action, BattleCreature actor)
    {
        int? conditionalAmount = GetConditionalAmount(action, actor, actor);
        if (conditionalAmount == null)
            return;

        Player owner = GetOwner(actor);
        Player opponent = owner == UserPlayer ? EnemyPlayer : UserPlayer;

        List<Player> players = action.Player switch
        {
            PlayerTargetType.Enemy  => new() { opponent },
            PlayerTargetType.Both   => new() { owner, opponent },
            _                       => new() { owner }
        };

        foreach (Player player in players)
        {
            switch (action.Effect)
            {
                case EffectType.DrawCards:
                    DrawCards(player, conditionalAmount.Value);
                    break;

                case EffectType.DiscardCards:
                    DiscardCards(player, action, conditionalAmount.Value);
                    break;

                case EffectType.CreateCard:
                    CreateCards(player, action.Creature, conditionalAmount.Value, action.Destination);
                    break;
            }
        }

        // A creature created on the field may have an aura, or be affected by one
        RecalculateAuras();
    }

    // Makes brand new cards of a creature (e.g. "Turret") that weren't in the player's deck.
    // Each one is freshly rolled like any other card.
    //  - Hand:  added to the hand, burned if the hand is full
    //  - Field: put straight into an empty zone; fizzles if every zone is taken.
    //           It can't act until next turn because it has no move chosen.
    public void CreateCards(Player player, string creatureName, int count, CardDestination destination)
    {
        CreatureDefinition definition = CreatureLibrary.GetByName(creatureName);

        for (int i = 0; i < count; i++)
        {
            CreatureCard card = definition.GenerateCreatureCard();

            if (destination == CardDestination.Hand)
            {
                if (player.AddCardToHand(card))
                    BattleLog.Write("  " + player.Name + " gets a " + card.Name + " card in their hand.\n");
                else
                    BattleLog.Write("  " + player.Name + "'s hand is full! The new " + card.Name + " card was burned.\n");
            }
            else
            {
                int zone = player.FindEmptyZone();

                if (zone == 0)
                {
                    BattleLog.Write("  " + player.Name + " has no empty zone, so the " + card.Name + " fizzles.\n");
                    continue;
                }

                BattleCreature creature = card.GenerateBattleCreature();
                creature.EnterField(Turn + 1); // it can't pick a move until next turn
                player.AddCreature(zone, creature);
                BattleLog.Write("  A " + card.Name + " appears in " + player.Name + "'s zone " + zone + "!\n");
                QueueTrigger(TriggerType.OnEnter, creature); // runs with the other pending abilities
            }
        }
    }

    // Extra damage from the target's stacks of a status (e.g. "+10 per Poison stack")
    private int GetStackBonus(Action action, BattleCreature target)
    {
        if (action.Effect != EffectType.Damage || action.DamagePerStatusStack == 0 || action.CondStatus == StatusType.None)
            return 0;

        return target.GetStatusStacks(action.CondStatus) * action.DamagePerStatusStack;
    }

    // One hit's damage. Crit and elemental modifiers are percentages (100 = normal).
    private int CalculateDamage(Action action, BattleCreature actor, BattleCreature target, int amount,
                                int critMultiplier, int elementalModifier)
    {
        // Flat damage: Amount is the damage itself. Otherwise Amount is a % of the attacker's Attack.
        long baseDamage = action.FlatDamage ? amount : (long)actor.GetEffectiveAttack() * amount / 100;
        int damage = (int)(baseDamage * critMultiplier * elementalModifier / 10_000);

        // Armor reduces it, unless it's self damage or piercing
        if (actor != target && !action.IsPiercing)
            damage -= target.GetEffectiveArmor();

        return Math.Max(0, damage);
    }

    // The damage one hit of this action would deal to the target right now, without rolling crits,
    // logging or changing anything. Used by the AI to compare its options. 0 if it wouldn't hit.
    public int EstimateDamage(Action action, BattleCreature actor, BattleCreature target)
    {
        int? amount = GetConditionalAmount(action, actor, target);
        if (action.Effect != EffectType.Damage || amount == null)
            return 0;

        int elementalModifier = GetElementalPercent(action, target);
        return CalculateDamage(action, actor, target, amount.Value + GetStackBonus(action, target), 100, elementalModifier);
    }

    // The amount an action uses against this target, based on its conditions:
    //  - conditions pass:                       the normal Amount
    //  - conditions fail, has a CondFailAmount: the CondFailAmount
    //  - conditions fail, no CondFailAmount:    null, meaning skip this target
    public int? GetConditionalAmount(Action action, BattleCreature actor, BattleCreature target)
    {
        if (ConditionsPassed(action, actor, target))
            return action.Amount;

        return action.CondFailAmount;
    }

    public bool ConditionsPassed(Action action, BattleCreature actor, BattleCreature target)
    {
        BattleCreature subject =
            action.CondSubject == ConditionSubject.Actor
                ? actor
                : target;

        bool elementPassed =
            action.CondElement == ElementType.None ||
            subject.HasElement(action.CondElement);

        bool statusPassed =
            action.CondStatus == StatusType.None ||
            subject.HasStatus(action.CondStatus);

        bool statePassed =
            action.CondState == CreatureState.None ||
            subject.IsInState(action.CondState);

        bool tribePassed =
            action.CondTribe == TribeType.None ||
            subject.Tribe == action.CondTribe;

        return elementPassed && statusPassed && statePassed && tribePassed;
    }
    
    public int GetCritMultiplier(Action action)
    {
        if (RollCritChance(action.CritChance))
        {
            BattleLog.Write("  CRIT!\n");
            return action.CritMultiplier;
        }
        else
            return 100;
    }
    
    // The damage % an action does to this target because of elements (see TypeChart), saying so in the log
    public int GetElementalModifier(Action action, BattleCreature target)
    {
        int percent = GetElementalPercent(action, target);
        string text = TypeChart.Describe(percent);

        if (text != "")
            BattleLog.Write("  " + text + (percent > 100 ? "!" : "...") + "\n");

        return percent;
    }

    // The damage % an action does to this target because of elements, e.g. 125 for super effective
    public static int GetElementalPercent(Action action, BattleCreature target)
    {
        return TypeChart.GetDamagePercent(action.Element, target.GetElements());
    }
    
    public bool RollStatusChance(int statusChance)
    {
        return GameRandom.Next(100) < statusChance;
    }
    
    public bool RollCritChance(int critChance)
    {
        return GameRandom.Next(100) < critChance;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// STATUS EFFECT FUNCTIONS
//******************************************************************************************************
    private IEnumerable<BattleStep> ExecuteStatusEffects()
    {
        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures).ToList())
        {
            if (!creature.IsDead && !creature.IsEmpty)
            {
                creature.ApplyCurrentStatuses();
                creature.CountDownTimedBuffs();
                RecalculateAuras();
                yield return BattleStep.Result(text: "Status effects");
            }
        }

        foreach (BattleStep step in ResolveDeathsAndTriggersStepByStep())
            yield return step;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// ABILITY TRIGGERS AND DEATHS
//******************************************************************************************************
    // How triggers work:
    //  1. Something happens (a creature is attacked, dies, the turn ends...) and QueueTrigger
    //     adds every ability that reacts to it to PendingAbilities.
    //  2. ResolveDeathsAndTriggers runs all pending abilities in speed order. Anything they
    //     trigger (more deaths, more attacks) is queued and resolved in the next round.
    //  3. Once nothing is left pending, dead creatures are reborn if they have rebirths left,
    //     otherwise they're removed from their zones.
    //
    // This can't loop forever: Attacked abilities can never deal damage (checked when loading
    // the creature JSON), each creature only dies once, and the other triggers fire once per turn.

    // Adds every ability that reacts to this event to the pending list.
    //  - subject:  the creature the event happened to (the one attacked, the one that died...)
    //  - attacker: the creature that attacked the subject (only for TriggerType.Attacked)
    public void QueueTrigger(TriggerType trigger, BattleCreature subject, BattleCreature? attacker = null)
    {
        List<BattleCreature> reactingCreatures;

        switch (trigger)
        {
            case TriggerType.OnAllyDeath:
                reactingCreatures = GetLivingCreatures(GetAllies(subject));
                break;

            case TriggerType.OnEnemyDeath:
                reactingCreatures = GetLivingCreatures(GetEnemies(subject));
                break;

            default: // Attacked, EndOfTurn, EndOfFirstTurn, OnOwnDeath, OnEnter
                reactingCreatures = new() { subject };
                break;
        }

        foreach (BattleCreature creature in reactingCreatures)
        {
            foreach (Ability ability in creature.Abilities)
            {
                if (ability.Trigger == trigger)
                    PendingAbilities.Add(new TriggeredAbility(creature, ability, attacker));
            }
        }
    }

    // Handles new deaths and runs pending abilities until everything has settled.
    // Call this after anything that can deal damage or trigger abilities.
    public void ResolveDeathsAndTriggers()
    {
        foreach (BattleStep step in ResolveDeathsAndTriggersStepByStep())
        {
            // nothing to show, just run every step
        }
    }

    // ResolveDeathsAndTriggers, pausing before and after each ability and after the dead are removed
    private IEnumerable<BattleStep> ResolveDeathsAndTriggersStepByStep()
    {
        const int maxRounds = 100; // safety net, the rules above should make this unreachable
        int round = 0;

        while (true)
        {
            HandleNewDeaths();

            if (PendingAbilities.Count == 0)
                break;

            round++;
            if (round > maxRounds)
            {
                BattleLog.Write("WARNING: Abilities kept triggering each other, stopping the chain.\n");
                PendingAbilities.Clear();
                break;
            }

            // Take the current batch; anything these abilities trigger goes into the next batch
            List<TriggeredAbility> batch = SortBySpeed(PendingAbilities);
            PendingAbilities = new();

            foreach (TriggeredAbility triggered in batch)
            {
                if (!CanActivate(triggered))
                    continue;

                yield return BattleStep.Acting(triggered.Owner, null, triggered.Owner.Name + "'s " + triggered.Ability.Name);
                ExecuteTriggeredAbility(triggered);
                yield return BattleStep.Result(triggered.Owner);
            }
        }

        bool anyoneDied = UserPlayer.Creatures.Concat(EnemyPlayer.Creatures).Any(creature => creature.IsDead);
        RebirthOrRemoveDeadCreatures();

        if (anyoneDied)
            yield return BattleStep.Result();
    }

    // An ability can't go off if its creature died first, unless it's that creature's death ability
    private static bool CanActivate(TriggeredAbility triggered)
    {
        return !triggered.Owner.IsDead || triggered.Ability.Trigger == TriggerType.OnOwnDeath;
    }

    public void ExecuteTriggeredAbility(TriggeredAbility triggered)
    {
        BattleCreature owner = triggered.Owner;
        bool isDeathAbility = triggered.Ability.Trigger == TriggerType.OnOwnDeath;

        // The creature died before its ability could go off
        if (!CanActivate(triggered))
            return;

        BattleLog.Write(owner.Name + "'s " + triggered.Ability.Name + " activates!\n");
        ExecuteActionList(owner, triggered.Ability.Actions, chosenTarget: null,
                          attacker: triggered.Attacker, allowDeadActor: isDeathAbility);
    }

    // Fastest creature first, ties broken randomly
    private List<TriggeredAbility> SortBySpeed(List<TriggeredAbility> abilities)
    {
        return abilities
            .OrderByDescending(triggered => triggered.Owner.GetEffectiveSpeed())
            .ThenBy(triggered => GameRandom.Next())
            .ToList();
    }

    // Creatures that just died: queue their death triggers, and pay out their prize if it's
    // their final death. They stay in their zone for now so their abilities still know who
    // their allies are. Death triggers fire on every death, even ones the creature is reborn from.
    private void HandleNewDeaths()
    {
        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures))
        {
            if (creature.IsEmpty || !creature.IsDead || HandledDeaths.Contains(creature))
                continue;

            HandledDeaths.Add(creature);

            bool isFinalDeath = creature.RebirthsLeft == 0;
            if (isFinalDeath)
                GetOwner(creature).DealPrizeDamage(creature.Prize);

            QueueTrigger(TriggerType.OnOwnDeath, creature);
            QueueTrigger(TriggerType.OnAllyDeath, creature);
            QueueTrigger(TriggerType.OnEnemyDeath, creature);
        }
    }

    // Dead creatures with rebirths left come back to life, the rest are cleared from their zones.
    // Then checks if a player is out of creatures.
    private void RebirthOrRemoveDeadCreatures()
    {
        foreach (Player player in new[] { UserPlayer, EnemyPlayer })
        {
            for (int i = 0; i < player.Creatures.Count; i++)
            {
                BattleCreature creature = player.Creatures[i];

                if (creature.IsEmpty || !creature.IsDead)
                    continue;

                if (creature.RebirthsLeft > 0)
                    creature.Rebirth();
                else
                    player.Creatures[i] = new BattleCreature();
            }

            RecalculateAuras();
        }

        HandledDeaths.Clear();
    }

    private IEnumerable<BattleStep> TriggerEndOfTurnAbilities()
    {
        if (WeHaveAWinner())
            yield break;

        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures))
        {
            if (creature.IsEmpty || creature.IsDead)
                continue;

            QueueTrigger(TriggerType.EndOfTurn, creature);

            if (creature.FirstTurn == Turn)
                QueueTrigger(TriggerType.EndOfFirstTurn, creature);
        }

        foreach (BattleStep step in ResolveDeathsAndTriggersStepByStep())
            yield return step;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// AURAS
//******************************************************************************************************
    // Works out every aura buff from scratch: each living creature's Aura abilities give their
    // StatChange and ModifyStatus actions to whoever they currently target (conditions checked live).
    // Nothing is ever "removed": when an aura's creature dies it just isn't counted next time.
    // Called after every action, status tick and death, so auras are always up to date.
    public void RecalculateAuras()
    {
        List<BattleCreature> board = UserPlayer.Creatures.Concat(EnemyPlayer.Creatures)
            .Where(creature => !creature.IsEmpty)
            .ToList();

        Dictionary<BattleCreature, List<AuraBuff>> newBuffs = new();
        var newStatusModifiers = new Dictionary<BattleCreature, List<(StatusType, int, bool, bool)>>();
        foreach (BattleCreature creature in board)
        {
            newBuffs[creature] = new();
            newStatusModifiers[creature] = new();
        }

        foreach (BattleCreature source in GetLivingCreatures(board))
        {
            foreach (Ability aura in source.Abilities.Where(ability => ability.Trigger == TriggerType.Aura))
            {
                foreach (Action action in aura.Actions)
                {
                    foreach (BattleCreature target in GetValidTargets(source, action.Target))
                    {
                        int? amount = GetConditionalAmount(action, source, target);

                        if (amount == null)
                            continue;

                        // e.g. Poisonous Ruin: "Poison deals double damage to all enemies"
                        if (action.Effect == EffectType.ModifyStatus)
                            newStatusModifiers[target].Add((action.Status, amount.Value, action.Incurable, action.Permanent));
                        else
                            newBuffs[target].Add(new AuraBuff(aura.Name, action.Stat, amount.Value, action.Modifier));
                    }
                }
            }
        }

        foreach (BattleCreature creature in board)
        {
            creature.SetAuraBuffs(newBuffs[creature]);
            creature.SetAuraStatusModifiers(newStatusModifiers[creature]);
        }
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public bool WeHaveAWinner()
    {
        return (EnemyPlayer.IsDead || UserPlayer.IsDead);
    }

    // The player whose opponent lost, or null for a draw (or if the game isn't over yet)
    public Player? GetWinner()
    {
        if (UserPlayer.IsDead == EnemyPlayer.IsDead)
            return null;

        return UserPlayer.IsDead ? EnemyPlayer : UserPlayer;
    }

    // The living creatures on a player's field (the ones that can choose a move)
    public List<BattleCreature> GetLivingCreatures(Player player)
    {
        return GetLivingCreatures(player.Creatures);
    }
//______________________________________________________________________________________________________
}
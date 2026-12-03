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

    public const int    OpeningHandSize     = 5;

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
    // Shuffles both decks and draws everyone's opening hand
    public void StartMatch()
    {
        foreach (Player player in new[] { UserPlayer, EnemyPlayer })
        {
            player.Deck.Shuffle();

            for (int i = 0; i < OpeningHandSize; i++)
                player.DrawCard();
        }

        Console.Write("Both players draw " + OpeningHandSize + " cards.\n");
    }

    public void ExecuteTurn()
    {
        //START TURN
        ExecuteDrawPhase();
        ExecuteCreatureSetPhase();
        if (WeHaveAWinner()) return; // someone ended the set phase with an empty field

        RecalculateAuras(); // picks up auras from creatures that were just set
        Console.Write(PrintGameState()); // both players now see each other's field
        ExecuteMoveSelectionPhase();
        ExecuteBattlePhase();
        ExecuteStatusEffects();
        TriggerEndOfTurnAbilities();
        Turn++;
        //END TURN
    }
//______________________________________________________________________________________________________
    
    
    
//******************************************************************************************************
// DRAW PHASE
//******************************************************************************************************
    public void ExecuteDrawPhase()
    {
        Console.Write("\n===== TURN " + Turn + ": DRAW PHASE =====\n");

        DrawCards(UserPlayer, 1);
        DrawCards(EnemyPlayer, 1);
    }

    // Draws cards one at a time for a player, explaining what happened to each.
    // Used by the Draw Phase and by DrawCards actions.
    public void DrawCards(Player player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            bool handWasFull = player.IsHandFull();
            CreatureCard? card = player.DrawCard();

            if (card == null)
            {
                Console.Write("  " + player.Name + "'s deck is empty, no card drawn.\n");
                return;
            }

            if (handWasFull)
                Console.Write("  " + player.Name + "'s hand is full! " + card.Name + " was burned.\n");
            else if (player == UserPlayer)
                Console.Write("  You drew: " + card.ToShortString() + "\n");
            else
                Console.Write("  " + player.Name + " drew a card.\n");
        }
    }

    // Discards random cards from a player's hand. Discarded cards are shown to both players.
    public void DiscardCards(Player player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            CreatureCard? card = player.DiscardRandomCard();

            if (card == null)
            {
                Console.Write("  " + player.Name + " has no cards left to discard.\n");
                return;
            }

            Console.Write("  " + player.Name + " discarded " + card.Name + ".\n");
        }
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// CREATURE SET PHASE
//******************************************************************************************************
    // Both players set creatures from their hand without seeing what the other is doing.
    // Nothing triggers here: setting a creature on an occupied zone sacrifices the old one,
    // which skips its death abilities and rebirths but still costs its prize.
    public void ExecuteCreatureSetPhase()
    {
        Console.Write("\n===== TURN " + Turn + ": CREATURE SET PHASE =====\n");
        Console.Write(PrintField(EnemyPlayer) + "\n");

        ExecuteUserSetPhase();
        ExecuteEnemySetPhase();

        // A player who ends the set phase with nothing on the field loses (no stalling)
        foreach (Player player in new[] { UserPlayer, EnemyPlayer })
        {
            if (player.NoMoreCreatures())
            {
                Console.Write(player.Name + " has no creatures on the field and loses!\n");
                player.Kill();
            }
        }
    }

    private void ExecuteUserSetPhase()
    {
        while (true)
        {
            Console.Write(PrintField(UserPlayer));
            Console.Write(PrintHand(UserPlayer));

            if (UserPlayer.Hand.Count == 0)
            {
                Console.Write("You have no cards left to set.\n");
                return;
            }

            Console.Write("Choose a card to set (1-" + UserPlayer.Hand.Count + "), or 0 to finish:\n");
            int cardChoice = ReadChoice(0, UserPlayer.Hand.Count);

            if (cardChoice == 0)
            {
                if (UserPlayer.NoMoreCreatures() && !UserConfirms("Your field is empty, so finishing now means you LOSE. Finish anyway?"))
                    continue;
                return;
            }

            CreatureCard card = UserPlayer.Hand[cardChoice - 1];
            Console.Write(card.ToCardString());

            int zone = AskUserForZone(card);
            if (zone != 0)
                UserSetCreature(card, zone);
        }
    }

    // Returns the zone (1-3) the user wants to set the card in, or 0 to cancel
    private int AskUserForZone(CreatureCard card)
    {
        Console.Write("Choose a zone for " + card.Name + ":\n");

        for (int zone = 1; zone <= 3; zone++)
        {
            BattleCreature current = UserPlayer.Creatures[zone - 1];

            if (current.IsEmpty)
                Console.Write("  " + zone + ") Empty\n");
            else if (UserPlayer.CanSetCreature(zone))
                Console.Write("  " + zone + ") " + current.Name + " (sacrifice it: -" + current.Prize + " life)\n");
            else
                Console.Write("  " + zone + ") " + current.Name + " (can't sacrifice: its prize of " + current.Prize + " would end the game)\n");
        }
        Console.Write("  0) Cancel\n");

        return ReadChoice(0, 3);
    }

    private void UserSetCreature(CreatureCard card, int zone)
    {
        BattleCreature current = UserPlayer.Creatures[zone - 1];

        if (!UserPlayer.CanSetCreature(zone))
        {
            Console.Write("You can't sacrifice " + current.Name + ", its prize would bring your life to 0.\n");
            return;
        }

        if (!current.IsEmpty)
            Console.Write("You sacrificed " + current.Name + " (-" + current.Prize + " life).\n");

        UserPlayer.SetCreature(card, zone);
        Console.Write("You set " + card.Name + " in zone " + zone + ".\n\n");
    }

    // Simple enemy AI: fills every empty zone with a random card, never sacrifices
    private void ExecuteEnemySetPhase()
    {
        for (int zone = 1; zone <= 3; zone++)
        {
            if (!EnemyPlayer.Creatures[zone - 1].IsEmpty || EnemyPlayer.Hand.Count == 0)
                continue;

            CreatureCard card = EnemyPlayer.Hand[GameRandom.Next(EnemyPlayer.Hand.Count)];
            EnemyPlayer.SetCreature(card, zone);
        }
    }

    private bool UserConfirms(string question)
    {
        Console.Write(question + "\n  1) Yes\n  2) No\n");
        return ReadChoice(1, 2) == 1;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// MOVE/TARGET SELECTIONS
//******************************************************************************************************
    public void ExecuteMoveSelectionPhase()
    {
        // The user picks a move and (if needed) a target for each of their creatures
        foreach (BattleCreature creature in UserPlayer.Creatures)
        {
            if (creature.IsEmpty || creature.IsDead)
                continue;
            
            List<CreatureMove> moves = creature.GetAvailableMoves();

            if (moves.Count == 0)
            {
                Console.Write(creature.Name + " has no moves to use.\n");
                creature.SetActiveMove(new CreatureMove());
                continue;
            }

            Console.Write("Select which move to use for " + creature.Name + "\n");
            for (int i = 0; i < moves.Count; i++)
                Console.Write((i + 1) + ") " + moves[i] + "\n");
            Console.Write((moves.Count + 1) + ") Skip\n");
                
            int moveSelection = ReadChoice(1, moves.Count + 1);
            if (moveSelection <= moves.Count)
                creature.SetActiveMove(moves[moveSelection - 1]);
            else
                creature.SetActiveMove(new CreatureMove());
                
            creature.SetChosenTarget(AskUserForTarget(creature));
        }
        
        // The enemy picks a random move and a random target for each of its creatures
        foreach (BattleCreature creature in EnemyPlayer.Creatures)
        {
            if (creature.IsEmpty || creature.IsDead) 
                continue;
            
            List<CreatureMove> moves = creature.GetAvailableMoves();

            if (moves.Count == 0)
                creature.SetActiveMove(new CreatureMove());
            else
                creature.SetActiveMove(moves[GameRandom.Next(moves.Count)]);
                
            creature.SetChosenTarget(PickRandomChosenTarget(creature));
        }
    }
    
    // Asks the user which creature their move should target.
    // Returns null if the move doesn't need a chosen target (or there is nothing valid to pick).
    public BattleCreature? AskUserForTarget(BattleCreature creature)
    {
        TargetType targetType = creature.ActiveMove.Target;

        if (!IsChosenTargetType(targetType))
            return null;

        List<BattleCreature> options = GetValidTargets(creature, targetType);

        if (options.Count == 0)
        {
            Console.Write("  There are no valid targets for " + creature.ActiveMove.Name + "\n");
            return null;
        }

        Console.Write("Select a target:\n");
        for (int i = 0; i < options.Count; i++)
            Console.Write("  " + (i + 1) + ") " + options[i].Name + " (" + GetOwner(options[i]).Name + ")\n");

        int selection = ReadChoice(1, options.Count);
        return options[selection - 1];
    }

    // Picks a random target for the move, the same way the user would choose one.
    // Returns null if the move doesn't need a chosen target (or there is nothing valid to pick).
    public BattleCreature? PickRandomChosenTarget(BattleCreature creature)
    {
        TargetType targetType = creature.ActiveMove.Target;

        if (!IsChosenTargetType(targetType))
            return null;

        return PickRandom(GetValidTargets(creature, targetType));
    }

    // Reads a number from the console, asking again until it is between min and max
    private int ReadChoice(int min, int max)
    {
        while (true)
        {
            string? input = Console.ReadLine();

            if (input == null)
                throw new InvalidOperationException("Console input ended unexpectedly.");

            if (int.TryParse(input, out int choice) && choice >= min && choice <= max)
                return choice;

            Console.Write("Please enter a number from " + min + " to " + max + ": ");
        }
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
            case TargetType.AllOtherAllies:
                return allies.Where(creature => creature != actor).ToList();

            case TargetType.SingleEnemy:
            case TargetType.RandomEnemy:
            case TargetType.AllEnemies:
                return enemies;

            case TargetType.Anyone:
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
            if (chosenTarget != null && validTargets.Contains(chosenTarget))
                return new() { chosenTarget };
            return new();
        }

        if (targetType is TargetType.RandomAlly or TargetType.RandomEnemy)
        {
            BattleCreature? randomTarget = PickRandom(validTargets);
            if (randomTarget == null)
                return new();
            return new() { randomTarget };
        }

        return validTargets;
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
    public void ExecuteBattlePhase()
    {
        while (true)
        {
            BattleCreature nextCreature = GetNextFastestCreature();
            if (nextCreature.IsEmpty || WeHaveAWinner()) break; //no more creatures with active moves or someone won

            CreatureMove move = nextCreature.ActiveMove;
            Console.Write(nextCreature.Name + " uses " + move.Name + "\n");
            ExecuteActionList(nextCreature, move.Actions, nextCreature.ChosenTarget);
            nextCreature.ClearActiveMove();

            ResolveDeathsAndTriggers();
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
    public void ExecuteActionList(BattleCreature actor, List<Action> actionList, BattleCreature? chosenTarget,
                                  BattleCreature? attacker = null, bool allowDeadActor = false)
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
                Console.Write("  But the target is no longer there!\n");

            for (int hit = 0; hit < action.HitCount; hit++)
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
            return;
        int amount = conditionalAmount.Value;

        // Calculate the stack bonus before subsequent actions can cure the status.
        if (action.Effect == EffectType.Damage && action.DamagePerStatusStack != 0
            && action.CondStatus != StatusType.None)
            amount += target.GetStatusStacks(action.CondStatus) * action.DamagePerStatusStack;

        switch (action.Effect)
        {
            case EffectType.Damage:
            {
                bool isSelfDamage = actor == target;

                int damage = (int)(
                    (long)actor.GetEffectiveAttack() * amount * GetCritMultiplier(action) * GetElementalModifier(action, target)
                    / 1_000_000);
                
                //account for target's armor if not self damage and damage isn't piercing
                if (!isSelfDamage && !action.IsPiercing)
                    damage -= target.GetEffectiveArmor();
                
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
            
            case EffectType.StatChange:
                target.ApplyStatChange(action.Stat, amount, action.Modifier);
                break;
            
            case EffectType.Heal:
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
                    DiscardCards(player, conditionalAmount.Value);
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
                    Console.Write("  " + player.Name + " gets a " + card.Name + " card in their hand.\n");
                else
                    Console.Write("  " + player.Name + "'s hand is full! The new " + card.Name + " card was burned.\n");
            }
            else
            {
                int zone = player.FindEmptyZone();

                if (zone == 0)
                {
                    Console.Write("  " + player.Name + " has no empty zone, so the " + card.Name + " fizzles.\n");
                    continue;
                }

                player.AddCreature(zone, card.GenerateBattleCreature());
                Console.Write("  A " + card.Name + " appears in " + player.Name + "'s zone " + zone + "!\n");
            }
        }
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
            action.CondElement == subject.Element;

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
            Console.Write("  CRIT!\n");
            return action.CritMultiplier;
        }
        else
            return 100;
    }
    
    public int GetElementalModifier(Action action, BattleCreature target)
    {
        bool superEffective = action.Element switch
        {
            ElementType.Fire =>
                target.Element is ElementType.Ice or ElementType.Forest,

            ElementType.Water =>
                target.Element is ElementType.Fire or ElementType.Earth,

            ElementType.Ice =>
                target.Element is ElementType.Earth or ElementType.Forest,

            ElementType.Earth =>
                target.Element is ElementType.Fire or ElementType.Electric,

            ElementType.Forest =>
                target.Element is ElementType.Water or ElementType.Electric,

            ElementType.Electric =>
                target.Element is ElementType.Water or ElementType.Ice,

            _ => false
        };

        if (superEffective)
        {
            Console.Write("  Super Effective!\n");
            return 125;
        }
        else
            return 100;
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
    public void ExecuteStatusEffects()
    {
        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures))
        {
            if (!creature.IsDead && !creature.IsEmpty)
            {
                creature.ApplyCurrentStatuses();
                RecalculateAuras();
            }
        }

        ResolveDeathsAndTriggers();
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

            default: // Attacked, EndOfTurn, OnOwnDeath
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
                Console.Write("WARNING: Abilities kept triggering each other, stopping the chain.\n");
                PendingAbilities.Clear();
                break;
            }

            // Take the current batch; anything these abilities trigger goes into the next batch
            List<TriggeredAbility> batch = SortBySpeed(PendingAbilities);
            PendingAbilities = new();

            foreach (TriggeredAbility triggered in batch)
                ExecuteTriggeredAbility(triggered);
        }

        RebirthOrRemoveDeadCreatures();
    }

    public void ExecuteTriggeredAbility(TriggeredAbility triggered)
    {
        BattleCreature owner = triggered.Owner;
        bool isDeathAbility = triggered.Ability.Trigger == TriggerType.OnOwnDeath;

        // The creature died before its ability could go off
        if (owner.IsDead && !isDeathAbility)
            return;

        Console.Write(owner.Name + "'s " + triggered.Ability.Name + " activates!\n");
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

    public void TriggerEndOfTurnAbilities()
    {
        if (WeHaveAWinner())
            return;

        foreach (BattleCreature creature in UserPlayer.Creatures.Concat(EnemyPlayer.Creatures))
        {
            if (!creature.IsEmpty && !creature.IsDead)
                QueueTrigger(TriggerType.EndOfTurn, creature);
        }

        ResolveDeathsAndTriggers();
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// AURAS
//******************************************************************************************************
    // Works out every aura buff from scratch: each living creature's Aura abilities give their
    // StatChange actions to whoever they currently target (conditions checked live).
    // Nothing is ever "removed": when an aura's creature dies it just isn't counted next time.
    // Called after every action, status tick and death, so auras are always up to date.
    public void RecalculateAuras()
    {
        List<BattleCreature> board = UserPlayer.Creatures.Concat(EnemyPlayer.Creatures)
            .Where(creature => !creature.IsEmpty)
            .ToList();

        Dictionary<BattleCreature, List<AuraBuff>> newBuffs = new();
        foreach (BattleCreature creature in board)
            newBuffs[creature] = new();

        foreach (BattleCreature source in GetLivingCreatures(board))
        {
            foreach (Ability aura in source.Abilities.Where(ability => ability.Trigger == TriggerType.Aura))
            {
                foreach (Action action in aura.Actions)
                {
                    foreach (BattleCreature target in GetValidTargets(source, action.Target))
                    {
                        int? amount = GetConditionalAmount(action, source, target);

                        if (amount != null)
                            newBuffs[target].Add(new AuraBuff(aura.Name, action.Stat, amount.Value, action.Modifier));
                    }
                }
            }
        }

        foreach (BattleCreature creature in board)
            creature.SetAuraBuffs(newBuffs[creature]);
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public bool WeHaveAWinner()
    {
        return (EnemyPlayer.IsDead || UserPlayer.IsDead);
    }
    
    public void AnnounceTheWinner()
    {
        Console.Write("\n");
        if (EnemyPlayer.IsDead && UserPlayer.IsDead)
        {
            Console.Write("THE GAME ENDED IN A DRAW!!!\n");
        }
        else if (EnemyPlayer.IsDead)
        {
            Console.Write(UserPlayer.Name + " WON!!!\n");
        }
        else
        {
            Console.Write(UserPlayer.Name + " LOST :(\n");
        }
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public string PrintGameState()
    {
        return
            "\n" +
            "===== TURN " + Turn + ": BATTLE ===================================================\n" +
            PrintField(EnemyPlayer) +
            "\n" +
            PrintField(UserPlayer) +
            "===========================================================================\n\n";
    }

    // A player's life, card counts and their three zones
    public string PrintField(Player player)
    {
        return
            player.Name + ": Life(" + player.Health + ") - Hand(" + player.Hand.Count + ") - Deck(" + player.Deck.Count + ")\n" +
            "  Zone 1: " + player.Creatures[0].ToShortString() + "\n" +
            "  Zone 2: " + player.Creatures[1].ToShortString() + "\n" +
            "  Zone 3: " + player.Creatures[2].ToShortString() + "\n";
    }

    // The cards in a player's hand, numbered for choosing
    public string PrintHand(Player player)
    {
        string text = "Your hand:\n";

        for (int i = 0; i < player.Hand.Count; i++)
            text += "  " + (i + 1) + ") " + player.Hand[i].ToShortString() + "\n";

        return text;
    }
}
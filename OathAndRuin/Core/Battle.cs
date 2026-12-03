public class Battle
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public Player       UserPlayer          { get; private set; } = new Player();
    public Player       EnemyPlayer         { get; private set; } = new Player();
    public int          Turn                { get; private set; } = 1;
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
    public void ExecuteTurn()
    {
        //START TURN
        Console.Write(PrintGameState());
        //---Draw Phase (TODO)
        //---Creature Set Phase (TODO)
        ExecuteMoveSelectionPhase();//---Move Selection Phase
        ExecuteBattlePhase();
        ExecuteStatusEffects();
        //---Apply Statuses Phase (TODO)
        Turn++;
        //END TURN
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
            
            Console.Write("Select which move to use for " + creature.Name + "\n");
            Console.Write("1) " + creature.MoveA + "\n");
            Console.Write("2) " + creature.MoveB + "\n");
            Console.Write("3) Skip\n");
                
            int moveSelection = ReadChoice(1, 3);
            if (moveSelection == 1)
                creature.SetActiveMove(creature.MoveA);
            else if (moveSelection == 2)
                creature.SetActiveMove(creature.MoveB);
            else
                creature.SetActiveMove(new CreatureMove());
                
            creature.SetChosenTarget(AskUserForTarget(creature));
        }
        
        // The enemy picks a random move and a random target for each of its creatures
        foreach (BattleCreature creature in EnemyPlayer.Creatures)
        {
            if (creature.IsEmpty || creature.IsDead) 
                continue;
            
            if (Random.Shared.Next(2) == 0)
                creature.SetActiveMove(creature.MoveA);
            else
                creature.SetActiveMove(creature.MoveB);
                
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
        return creatures[Random.Shared.Next(creatures.Count)];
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
            ExecuteActionList(nextCreature, move.Name, move.Actions, nextCreature.ChosenTarget);
            nextCreature.ClearActiveMove();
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

                    if (Random.Shared.Next(tiedCount) == 0)
                        fastest = creature;
                }
            }
        }
        return fastest;
    }
    
    // Runs a list of actions for a creature. Used for moves now, and later for triggered abilities.
    //  - sourceName:   what gets printed as being used (the move or ability name)
    //  - chosenTarget: the creature picked for Single*/Anyone targets (null if none)
    //  - attacker:     the creature that caused a trigger, for TargetType.Attacker (null if none)
    public void ExecuteActionList(BattleCreature actor, string sourceName, List<Action> actionList,
                                  BattleCreature? chosenTarget, BattleCreature? attacker = null)
    {
        Console.Write(actor.Name + " uses " + sourceName + "\n");
            
        foreach (Action action in actionList)
        {
            if (actor.IsDead) break;

            List<BattleCreature> targets = ResolveTargets(actor, action.Target, chosenTarget, attacker);

            if (targets.Count == 0 && IsChosenTargetType(action.Target))
                Console.Write("  But the target is no longer there!\n");

            for (int hit = 0; hit < action.HitCount; hit++)
            {
                // Pick new targets for every hit after the first (e.g. random targets)
                if (hit > 0 && action.RetargetEachHit)
                    targets = ResolveTargets(actor, action.Target, chosenTarget, attacker);

                foreach (BattleCreature target in targets)
                    ApplyAction(action, actor, target);
            }
        }
        CheckForDeaths();
    }

    public void ApplyAction (Action action, BattleCreature actor, BattleCreature target)
    {
        if (target.IsEmpty || target.IsDead || actor.IsDead)
            return;

        //We check if the action's conditions are passed. If they don't, then
        //check if there is a conditioned failed amount to use, if not then skip
        int amount = action.Amount;
        if (!ConditionsPassed(action, actor, target))
        {
            if (action.CondFailAmount == null)
                return;
            amount = action.CondFailAmount.Value;
        }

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
        return Random.Shared.Next(100) < statusChance;
    }
    
    public bool RollCritChance(int critChance)
    {
        return Random.Shared.Next(100) < critChance;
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
                creature.ApplyCurrentStatuses();
        }

        CheckForDeaths();
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public void CheckForDeaths()
    {
        for (int i = 0; i < UserPlayer.Creatures.Count; i++)
        {
            BattleCreature creature = UserPlayer.Creatures[i];

            if (creature.IsEmpty)
                continue;

            if (creature.IsDead)
            {
                UserPlayer.DealPrizeDamage(creature.Prize);
                UserPlayer.Creatures[i] = new BattleCreature();
            }
        }

        for (int i = 0; i < EnemyPlayer.Creatures.Count; i++)
        {
            BattleCreature creature = EnemyPlayer.Creatures[i];

            if (creature.IsEmpty)
                continue;

            if (creature.IsDead)
            {
                EnemyPlayer.DealPrizeDamage(creature.Prize);
                EnemyPlayer.Creatures[i] = new BattleCreature();
            }
        }
        
        if (UserPlayer.NoMoreCreatures())
            UserPlayer.Kill();
        if (EnemyPlayer.NoMoreCreatures())
            EnemyPlayer.Kill();
    }
    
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
            "===== TURN " + Turn + " ============================================================\n" +
            EnemyPlayer.Name + ": HP(" + EnemyPlayer.Health + ")" + "\n" +
            "  Creature 1: " + EnemyPlayer.Creatures[0].ToShortString() + "\n" +
            "  Creature 2: " + EnemyPlayer.Creatures[1].ToShortString() + "\n" +
            "  Creature 3: " + EnemyPlayer.Creatures[2].ToShortString() + "\n" +
            "\n" +
            UserPlayer.Name + ": HP(" + UserPlayer.Health + ")" + "\n" +
            "  Creature 1: " + UserPlayer.Creatures[0].ToShortString() + "\n" +
            "  Creature 2: " + UserPlayer.Creatures[1].ToShortString() + "\n" +
            "  Creature 3: " + UserPlayer.Creatures[2].ToShortString() + "\n" +
            "===========================================================================\n\n";
    }
}
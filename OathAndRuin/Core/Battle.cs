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
        //GET SELECTED MOVE
        foreach (BattleCreature creature in UserPlayer.Creatures)
        {
            if (creature.IsEmpty || creature.IsDead)
                continue;
            
            Console.Write("Select which move to use for " + creature.Name + "\n");
            Console.Write("1) " + creature.MoveA + "\n");
            Console.Write("2) " + creature.MoveB + "\n");
            Console.Write("3) Skip\n");
                
            int moveSelection = int.Parse(Console.ReadLine()!);
            if (moveSelection == 1)
                creature.SetActiveMove(creature.MoveA);
            else if (moveSelection == 2)
                creature.SetActiveMove(creature.MoveB);
            else
                creature.SetActiveMove(new CreatureMove());
                
            SetSelectedTarget(creature);
        }
        
        foreach (BattleCreature creature in EnemyPlayer.Creatures)
        {
            if (creature.IsEmpty || creature.IsDead) 
                continue;
            
            if (Random.Shared.Next(2) == 0)
                creature.SetActiveMove(creature.MoveA);
            else
                creature.SetActiveMove(creature.MoveB);
                
            creature.SetTargetZone(GetRandomTarget(creature, creature.ActiveMove.Target));
        }
    }
    
    public void SetSelectedTarget(BattleCreature creature)
    {
        switch (creature.ActiveMove.Target)
        {
            case TargetType.SingleAlly:
                Console.Write("Select target ally:\n");
                Console.Write("  1) " + UserPlayer.Creatures[0].Name + "\n");
                Console.Write("  2) " + UserPlayer.Creatures[1].Name + "\n");
                Console.Write("  3) " + UserPlayer.Creatures[2].Name + "\n");
                creature.SetTargetZone(int.Parse(Console.ReadLine()!));
                break;
            
            case TargetType.SingleOtherAlly:
                Console.Write("Select target ally (not itself):\n");
                Console.Write("  1) " + UserPlayer.Creatures[0].Name + "\n");
                Console.Write("  2) " + UserPlayer.Creatures[1].Name + "\n");
                Console.Write("  3) " + UserPlayer.Creatures[2].Name + "\n");
                creature.SetTargetZone(int.Parse(Console.ReadLine()!));
                break;
            
            case TargetType.SingleEnemy:
                Console.Write("Select target enemy:\n");
                Console.Write("  1) " + EnemyPlayer.Creatures[0].Name + "\n");
                Console.Write("  2) " + EnemyPlayer.Creatures[1].Name + "\n");
                Console.Write("  3) " + EnemyPlayer.Creatures[2].Name + "\n");
                creature.SetTargetZone(int.Parse(Console.ReadLine()!));
                break;
            
            case TargetType.Anyone:
                Console.Write("Select target:\n");
                Console.Write("  1) " + UserPlayer.Creatures[0].Name + "\n");
                Console.Write("  2) " + UserPlayer.Creatures[1].Name + "\n");
                Console.Write("  3) " + UserPlayer.Creatures[2].Name + "\n");
                Console.Write("  4) " + EnemyPlayer.Creatures[0].Name + "\n");
                Console.Write("  5) " + EnemyPlayer.Creatures[1].Name + "\n");
                Console.Write("  6) " + EnemyPlayer.Creatures[2].Name + "\n");
                creature.SetTargetZone(int.Parse(Console.ReadLine()!));
                break;

            case TargetType.RandomAlly:
            case TargetType.RandomEnemy:
                creature.SetTargetZone(GetRandomTarget(creature, creature.ActiveMove.Target));
                break;
        }
    }
    
    public int GetRandomTarget(BattleCreature creature, TargetType targetType)
    {
        bool isUserCreature = UserPlayer.Creatures.Contains(creature);

        List<BattleCreature> allies = isUserCreature
            ? UserPlayer.Creatures
            : EnemyPlayer.Creatures;

        List<BattleCreature> enemies = isUserCreature
            ? EnemyPlayer.Creatures
            : UserPlayer.Creatures;

        List<int> validZones = new();

        switch (targetType)
        {
            case TargetType.SingleAlly:
            case TargetType.RandomAlly:
            case TargetType.SingleOtherAlly:
                for (int i = 0; i < allies.Count; i++)
                {
                    BattleCreature target = allies[i];

                    if (target.IsEmpty || target.IsDead)
                        continue;

                    if (targetType == TargetType.SingleOtherAlly
                        && target == creature)
                        continue;

                    validZones.Add(i + 1);
                }
                break;

            case TargetType.SingleEnemy:
            case TargetType.RandomEnemy:
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (!enemies[i].IsEmpty && !enemies[i].IsDead)
                        validZones.Add(i + 1);
                }
                break;

            case TargetType.Anyone:
                for (int i = 0; i < allies.Count; i++)
                {
                    if (!allies[i].IsEmpty && !allies[i].IsDead)
                        validZones.Add(i + 1);
                }

                for (int i = 0; i < enemies.Count; i++)
                {
                    if (!enemies[i].IsEmpty && !enemies[i].IsDead)
                        validZones.Add(i + 4);
                }
                break;
        }

        if (validZones.Count == 0)
        {
            return 0;
        }

        int selectedZone = validZones[Random.Shared.Next(validZones.Count)];

        return selectedZone;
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
            ExecuteActionList(nextCreature, nextCreature.ActiveMove.Actions);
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
    
    public void ExecuteActionList(BattleCreature creature, List<Action> actionList, bool allowDeadActor = false)
    {
        Console.Write(creature.Name + " uses " + creature.ActiveMove.Name + "\n");
        
        bool isUserCreature = UserPlayer.Creatures.Contains(creature);

        List<BattleCreature> allies = isUserCreature
            ? UserPlayer.Creatures
            : EnemyPlayer.Creatures;

        List<BattleCreature> enemies = isUserCreature
            ? EnemyPlayer.Creatures
            : UserPlayer.Creatures;
            
        foreach (Action action in actionList)
        {
            if(creature.IsDead && !allowDeadActor) break;

            for (int hit = 0; hit < action.HitCount; hit++)
            {
                switch (action.Target)
                {
                    case TargetType.Self:
                        ApplyAction(action, creature, creature);
                        break;
                        
                    case TargetType.SingleAlly:
                    case TargetType.SingleOtherAlly:
                        ApplyAction(action, creature, allies[creature.TargetZone-1]);
                        break;

                    case TargetType.RandomAlly:
                    {
                            int targetZone = action.RetargetEachHit
                                ? GetRandomTarget(creature, action.Target)
                                : creature.TargetZone;

                            if (targetZone == 0)
                                break;

                            ApplyAction(action, creature, allies[targetZone - 1]);
                            break;
                    }
                        
                    case TargetType.SingleEnemy:
                        ApplyAction(action, creature, enemies[creature.TargetZone-1]);
                        break;

                    case TargetType.RandomEnemy:
                    {
                        int targetZone = action.RetargetEachHit
                            ? GetRandomTarget(creature, action.Target)
                            : creature.TargetZone;

                        if (targetZone == 0)
                            break;

                        ApplyAction(action, creature, enemies[targetZone - 1]);
                        break;
                    }
                        
                    case TargetType.Anyone:
                        if (creature.TargetZone < 4)
                            ApplyAction(action, creature, allies[creature.TargetZone-1]);
                        else
                            ApplyAction(action, creature, enemies[creature.TargetZone-4]);
                        break;
                        
                    case TargetType.AllAllies:
                        foreach (BattleCreature curCreature in allies)
                            ApplyAction(action, creature, curCreature);
                        break;
                    
                    case TargetType.AllOtherAllies:
                        foreach (BattleCreature curCreature in allies)
                        {
                            if (curCreature != creature)
                                ApplyAction(action, creature, curCreature);
                        }
                        break;
                        
                    case TargetType.AllEnemies:
                        foreach (BattleCreature curCreature in enemies)
                            ApplyAction(action, creature, curCreature);
                        break;
                        
                    case TargetType.AllOthers:
                        foreach (BattleCreature curCreature in allies.Concat(enemies))
                        {
                            if (curCreature != creature)
                                ApplyAction(action, creature, curCreature);
                        }
                        break;
                        
                    case TargetType.All:
                        foreach (BattleCreature curCreature in allies.Concat(enemies))
                            ApplyAction(action, creature, curCreature);
                        break;
                }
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
            if (action.CondFailAmount == null)
                return;
            else 
                amount = action.CondFailAmount.Value;

        // Calculate the stack bonus before subsequent actions can cure the status.
        if (action.Effect == EffectType.Damage && action.DamagePerStatusStack != 0
            && action.CondStatus != StatusType.None)
            amount += target.GetStatusStacks(action.CondStatus) * action.DamagePerStatusStack;

            switch (action.Effect)
            {
                case EffectType.Damage:
                    int damage = (int)(
                        (long)actor.GetEffectiveAttack() * amount * GetCritMultiplier(action) * GetElementalModifier(action, target)
                        / 1_000_000);
                    
                    //account for target's armor if not self damage and damage isn't piercing
                    if (actor != target && !action.IsPiercing)
                        damage -= target.GetEffectiveArmor();
                    
                    int thornsDamage = target.GetEffectiveThorns();
                    target.ApplyDamage(damage, DamageSource.Attack);
                    actor.ApplyDamage(thornsDamage, DamageSource.Thorns);
                
                    if (RollStatusChance(action.StatusChance))
                        target.ApplyStatus(action.Status, action.StatusStacks);
                    break;
                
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
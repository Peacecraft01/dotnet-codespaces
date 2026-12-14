using System;
using System.Collections.Generic;
using System.Linq;

public class BattleCreature
{
//******************************************************************************************************
// PROPERTIES
//******************************************************************************************************
    public string           Name                { get; private set; } = "Empty";
    public int              BaseMaxHealth       { get; private set; } = 0;
    public int              BaseAttack          { get; private set; } = 0;
    public int              BaseSpeed           { get; private set; } = 0;
    public int              BaseArmor           { get; private set; } = 0;
    public int              BaseThorns          { get; private set; } = 0;
    public int              RebirthsLeft        { get; private set; } = 0;
    public int              RebirthHealth       { get; private set; } = 0; // % of max health when reborn
    public int              Health              { get; private set; } = 0;
    public int              MaxHealth           { get; private set; } = 0;
    public int              Attack              { get; private set; } = 0;
    public int              Speed               { get; private set; } = 0;
    public int              Armor               { get; private set; } = 0;
    public int              Thorns              { get; private set; } = 0;
    public ElementType      Element             { get; private set; } = ElementType.Neutral;
    public ElementType      SecondElement       { get; private set; } = ElementType.None;     // for dual-element creatures
    public TribeType        Tribe               { get; private set; } = TribeType.None;
    public List<StatusType> Immunities          { get; private set; } = new();
    public int              Prize               { get; private set; } = 0;
    public CreatureMove     MoveA               { get; private set; } = new CreatureMove();
    public CreatureMove     MoveB               { get; private set; } = new CreatureMove();
    public List<Ability>    Abilities           { get; private set; } = new();
    public List<Status>     Statuses            { get; private set; } = StatusLibrary.GenerateStatusList();
    public bool             IsDead              { get; private set; } = false;
    public bool             IsEmpty             { get; private set; } = false;
    public CreatureMove     ActiveMove          { get; private set; } = new CreatureMove();
    public BattleCreature?  ChosenTarget        { get; private set; } = null;
    public List<AuraBuff>   AuraBuffs           { get; private set; } = new();
    public List<TimedBuff>  TimedBuffs          { get; private set; } = new();   // stat changes that only last a few turns
    public int              FirstTurn           { get; private set; } = 0;   // first turn it could pick a move

    // Move limits for this battle. The moves themselves belong to the card (and are shared with it),
    // so the counts are kept here and start fresh every time the card is set.
    private Dictionary<CreatureMove, int> usesLeft      = new(); // only moves with a use limit
    private Dictionary<CreatureMove, int> readyOnTurn   = new(); // the turn a move comes off cooldown
    private Dictionary<CreatureMove, int> extraHits     = new(); // hits gained (or lost) by moves, see ChangeHitCount
//______________________________________________________________________________________________________


//******************************************************************************************************
// CONSTRUCTORS AND GETTERS/SETTERS
//******************************************************************************************************
    public BattleCreature(string name, int health, int attack, int speed, int armor, int thorns, int rebirths, int rebirthHealth, ElementType element, ElementType secondElement, TribeType tribe, List<StatusType> immunities,
                          int prize, CreatureMove moveA, CreatureMove moveB,
                          List<Ability> abilities)
    {
        Name            = name;
        BaseMaxHealth   = health;
        BaseAttack      = attack;
        BaseSpeed       = speed;
        BaseArmor       = armor;
        BaseThorns      = thorns;
        RebirthsLeft    = rebirths;
        RebirthHealth   = rebirthHealth;
        Element         = element;
        SecondElement   = secondElement;
        Tribe           = tribe;
        Immunities      = immunities ?? new();
        Prize           = prize;
        MoveA           = moveA;
        MoveB           = moveB;
        Abilities       = abilities;

        foreach (CreatureMove move in GetMoves())
        {
            if (move.HasUseLimit)
                usesLeft[move] = move.Uses;
        }
        
        Reset();
    }
    
    public BattleCreature()
    {
        IsEmpty = true;
    }
    
    public void SetActiveMove (CreatureMove move)
    {
        ActiveMove = move;
    }
    
    public void SetChosenTarget (BattleCreature? target)
    {
        ChosenTarget = target;
    }
    
    public int GetEffectiveSpeed()  => GetEffectiveStat(StatType.Speed);
    public int GetEffectiveAttack() => GetEffectiveStat(StatType.Attack);
    public int GetEffectiveArmor()  => GetEffectiveStat(StatType.Armor);
    public int GetEffectiveThorns() => GetEffectiveStat(StatType.Thorns);
    public int GetEffectiveMaxHealth() => Math.Max(1, GetEffectiveStat(StatType.MaxHealth));

    // The stat's current value after applying buffs/debuffs from active statuses, auras and timed buffs
    public int GetEffectiveStat(StatType stat)
    {
        int currentValue = GetCurrentStat(stat);
        int flatModifier = 0;
        int percentModifier = 0;

        foreach (Status status in Statuses)
        {
            if (!status.IsActive())
                continue;

            int modifier = status.GetBuffPerStack(stat) * status.Stacks;

            if (status.Modifier == StatModifierType.Percentage)
                percentModifier += modifier;
            else
                flatModifier += modifier;
        }

        foreach (AuraBuff buff in AuraBuffs)
        {
            if (buff.Stat != stat)
                continue;

            if (buff.Modifier == StatModifierType.Percentage)
                percentModifier += buff.Amount;
            else
                flatModifier += buff.Amount;
        }

        foreach (TimedBuff buff in TimedBuffs)
        {
            if (buff.Stat == stat)
                flatModifier += buff.Amount;
        }

        int effectiveValue = currentValue
            + (currentValue * percentModifier / 100)
            + flatModifier;

        return Math.Max(0, effectiveValue);
    }

    // The stat's current value before statuses are applied
    public int GetCurrentStat(StatType stat)
    {
        switch (stat)
        {
            case StatType.MaxHealth:    return MaxHealth;
            case StatType.Attack:       return Attack;
            case StatType.Speed:        return Speed;
            case StatType.Armor:        return Armor;
            case StatType.Thorns:       return Thorns;
            default:                    return 0;
        }
    }

    public bool HasStatus(StatusType statusType)
    {
        foreach (Status status in Statuses)
        {
            if (status.Type == statusType)
                return status.IsActive();
        }
        return false;
    }

    public int GetStatusStacks(StatusType statusType)
    {
        foreach (Status status in Statuses)
            if (status.Type == statusType)
                return status.Stacks;

        return 0;
    }

    public bool IsInState(CreatureState state)
    {
        switch (state)
        {
            case CreatureState.FullHealth:
                return (Health == GetEffectiveMaxHealth());

            case CreatureState.BelowHalfHealth:
                return (Health < GetEffectiveMaxHealth()/2);

            default:
                return false;
        }
    }
//______________________________________________________________________________________________________

    
//******************************************************************************************************
// GENERAL FUNCTIONS
//******************************************************************************************************
    public void Reset()
    {
        Health = BaseMaxHealth;
        MaxHealth = BaseMaxHealth;
        Attack = BaseAttack;
        Speed = BaseSpeed;
        Armor = BaseArmor;
        Thorns = BaseThorns;
        TimedBuffs = new();
        extraHits.Clear();
        IsDead = false;
    }
    
    public void ApplyDamage(int damage, DamageSource damageSource, StatusType statusType = StatusType.None)
    {
        if (IsDead) return;

        if (damage <= 0)
        {
            if (damageSource == DamageSource.Attack)
                BattleLog.Write("  " + Name + " blocked all the damage!\n");
            return;
        }
            
        Health = Math.Max(0, Health - damage);
        
        switch (damageSource)
        {
            case DamageSource.Attack:
                BattleLog.Write("  " + Name + " took " + damage + " damage. Remaining HP: " + Health + "\n");
                break;

            case DamageSource.Status:
                BattleLog.Write("  " + Name + " took " + damage + " " + statusType + " damage. Remaining HP: " + Health + "\n");
                break;

            case DamageSource.Thorns:
                BattleLog.Write("  " + Name + " took " + damage + " thorns damage. Remaining HP: " + Health + "\n");
                break;
        }
        
        if (Health == 0)
            Kill();
    }
    
    // Changes a stat for good, or for a number of turns if duration is above 0 (see TimedBuff)
    public void ApplyStatChange(StatType stat, int amount, StatModifierType modifier, int duration = 0)
    {
        string direction = amount >= 0 ? "increased" : "decreased";
        string percentSign = modifier == StatModifierType.Percentage ? "%" : "";
        string forHowLong = duration == 1 ? " for this turn" : duration > 1 ? " for " + duration + " turns" : "";
        BattleLog.Write("  " + Name + "'s " + stat + " was " + direction + " by " + Math.Abs(amount) + percentSign + forHowLong + "\n");

        if (duration > 0)
        {
            AddTimedBuff(stat, CalculateStatChange(GetCurrentStat(stat), GetBaseStat(stat), amount, modifier), duration);
            return;
        }

        switch (stat)
        {
            case StatType.Attack:
            {
                int change = CalculateStatChange(Attack, BaseAttack, amount, modifier);
                Attack = Math.Max(0, Attack + change); //minimum 0 attack
                break;
            }

            case StatType.Speed:
            {
                int change = CalculateStatChange(Speed, BaseSpeed, amount, modifier);
                Speed = Math.Max(0, Speed + change); //minimum 0 speed
                break;
            }

            case StatType.MaxHealth:
            {
                int change = CalculateStatChange(MaxHealth, BaseMaxHealth, amount, modifier);

                MaxHealth = Math.Max(1, MaxHealth + change); //minimum 1 health
                Health = Math.Max(1, Health + change);
                Health = Math.Min(Health, GetEffectiveMaxHealth());
                break;
            }
            
            case StatType.Armor:
            {
                int change = CalculateStatChange(Armor, BaseArmor, amount, modifier);
                Armor = Math.Max(0, Armor + change); //minimum 0 armor
                break;
            }

            case StatType.Thorns:
            {
                int change = CalculateStatChange(Thorns, BaseThorns, amount, modifier);
                Thorns = Math.Max(0, Thorns + change); //minimum 0 thorns
                break;
            }
        }
    }
    
    // Heals up to max health. The log shows how much health was actually gained,
    // and says nothing if the creature was already full.
    public void ApplyHeal(int amount)
    {
        int oldHealth = Health;
        Health = Math.Min(Health + amount, GetEffectiveMaxHealth());
        int healed = Math.Max(0, Health - oldHealth);

        if (healed == 0)
            return;

        BattleLog.Write("  " + Name + " has been healed by " + healed + ", Health = " + Health + "\n");
    }

    private void AddTimedBuff(StatType stat, int change, int duration)
    {
        int oldMaxHealth = GetEffectiveMaxHealth();
        TimedBuffs.Add(new TimedBuff(stat, change, duration));

        // Like a permanent change: more max health also means more health, less can't kill
        if (stat == StatType.MaxHealth)
            Health = Math.Clamp(Health + GetEffectiveMaxHealth() - oldMaxHealth, 1, GetEffectiveMaxHealth());
    }

    // Counts down the timed buffs at the end of a turn and removes the ones that ran out.
    // Losing max health this way lowers health only if it's now above the max, and can never kill.
    public void CountDownTimedBuffs()
    {
        foreach (TimedBuff buff in TimedBuffs.ToList())
        {
            if (!buff.CountDown())
                continue;

            TimedBuffs.Remove(buff);
            string sign = buff.Amount >= 0 ? "+" : "";
            BattleLog.Write("  " + Name + "'s " + sign + buff.Amount + " " + buff.Stat + " wore off\n");
        }

        if (!IsDead)
            Health = Math.Clamp(Health, 1, GetEffectiveMaxHealth());
    }

    // Puts a stat back to the creature's original value: every change to it is undone, timed ones too.
    // Auras and statuses still count, since they come from somewhere else (e.g. Renew).
    public void ResetStat(StatType stat)
    {
        TimedBuffs.RemoveAll(buff => buff.Stat == stat);

        switch (stat)
        {
            case StatType.MaxHealth:    MaxHealth = BaseMaxHealth;  break;
            case StatType.Attack:       Attack = BaseAttack;        break;
            case StatType.Speed:        Speed = BaseSpeed;          break;
            case StatType.Armor:        Armor = BaseArmor;          break;
            case StatType.Thorns:       Thorns = BaseThorns;        break;
        }

        // Losing max health this way can't kill, like a timed buff wearing off
        if (stat == StatType.MaxHealth)
            Health = Math.Clamp(Health, 1, GetEffectiveMaxHealth());

        BattleLog.Write("  " + Name + "'s " + stat + " was reset to its original " + GetBaseStat(stat) + "\n");
    }

    // How much ResetStat would change the stat right now (positive if it had been lowered)
    public int GetResetChange(StatType stat)
    {
        int timedChange = TimedBuffs.Where(buff => buff.Stat == stat).Sum(buff => buff.Amount);
        return GetBaseStat(stat) - GetCurrentStat(stat) - timedChange;
    }

    private int GetBaseStat(StatType stat)
    {
        switch (stat)
        {
            case StatType.MaxHealth:    return BaseMaxHealth;
            case StatType.Attack:       return BaseAttack;
            case StatType.Speed:        return BaseSpeed;
            case StatType.Armor:        return BaseArmor;
            case StatType.Thorns:       return BaseThorns;
            default:                    return 0;
        }
    }

    private int CalculateStatChange(int currentStat, int baseStat, int amount, StatModifierType type)
    {
        if (type == StatModifierType.Percentage)
            return (int)(baseStat * (amount / 100f));

        return amount;
    }
    
    public void ApplyStatus(StatusType statusType, int stacks)
    {
        if (IsDead || Immunities.Contains(statusType) || statusType == StatusType.None)
            return;
            
        BattleLog.Write("  Applied " + statusType + "(" + stacks + ")" + " to " + Name + "\n");

        // Some statuses cancel others, e.g. Burn melts Frostbite (see StatusLibrary), unless they can't be cured
        foreach (Status removed in Statuses.Where(status => status.IsActive() && StatusLibrary.GetRemoves(statusType).Contains(status.Type)))
        {
            if (!removed.CanBeCured())
            {
                BattleLog.Write("  " + Name + "'s " + removed.Type + " can't be removed!\n");
                continue;
            }
            removed.Cure();
            BattleLog.Write("  The " + statusType + " removed " + Name + "'s " + removed.Type + "\n");
        }

        foreach (Status status in Statuses)
        {
            if (status.Type == statusType)
            {
                status.AddStacks(stacks);
            }
        }
    }
    
    public void CureStatus(StatusType statusType)
    {
        Status status = GetStatus(statusType);

        if (status.IsActive() && !status.CanBeCured())
        {
            BattleLog.Write("  " + Name + "'s " + statusType + " can't be cured!\n");
            return;
        }

        BattleLog.Write("  Cured " + Name + " of " + statusType + "\n");
        status.Cure();
    }

    // This creature's copy of a status (every creature has one of each, active or not)
    public Status GetStatus(StatusType statusType)
    {
        return Statuses.First(status => status.Type == statusType);
    }

    // A lasting change to how a status works on this creature (ModifyStatus, e.g. Lingering Poison)
    public void ModifyStatus(StatusType statusType, int extraDamagePercent, bool incurable, bool permanent)
    {
        GetStatus(statusType).Modify(extraDamagePercent, incurable, permanent);

        if (extraDamagePercent != 0)
            BattleLog.Write("  " + statusType + " now deals " + GetStatus(statusType).GetDamagePercent() + "% damage to " + Name + "\n");
        if (incurable)
            BattleLog.Write("  " + Name + " can no longer be cured of " + statusType + "\n");
        if (permanent)
            BattleLog.Write("  " + statusType + " will never wear off " + Name + "\n");
    }

    // Replaces the status changes this creature gets from auras (called by Battle.RecalculateAuras)
    public void SetAuraStatusModifiers(List<(StatusType Status, int ExtraDamagePercent, bool Incurable, bool Permanent)> modifiers)
    {
        foreach (Status status in Statuses)
        {
            var forThis = modifiers.Where(modifier => modifier.Status == status.Type).ToList();
            status.SetAuraModifiers(forThis.Sum(modifier => modifier.ExtraDamagePercent),
                                    forThis.Any(modifier => modifier.Incurable),
                                    forThis.Any(modifier => modifier.Permanent));
        }
    }
    
    public void ApplyCurrentStatuses()
    {
        foreach (Status status in Statuses)
        {
            if (status.IsActive())
            {
                ApplyDamage(status.GetDamage(), DamageSource.Status, status.Type);
                status.DecrementTurn();
            }
        }
    }
    
    // Comes back to life fresh: base stats, no statuses, and RebirthHealth % of max health.
    // Its move for this turn stays cleared (Kill already did that) so it can't act twice.
    public void Rebirth()
    {
        RebirthsLeft--;
        Reset();
        Statuses = StatusLibrary.GenerateStatusList();
        Health = Math.Max(1, MaxHealth * RebirthHealth / 100);

        BattleLog.Write("  " + Name + " is reborn with " + Health + " HP! (" + RebirthsLeft + " rebirths left)\n");
    }

    // Replaces the buffs this creature gets from auras (called by Battle.RecalculateAuras).
    // Gaining max health from an aura also heals by that much, like getting a real +20 HP.
    // Losing it lowers health only if it's now above the max, and can never kill.
    public void SetAuraBuffs(List<AuraBuff> buffs)
    {
        int oldMaxHealth = GetEffectiveMaxHealth();
        AuraBuffs = buffs;
        int newMaxHealth = GetEffectiveMaxHealth();

        if (IsDead)
            return;

        if (newMaxHealth > oldMaxHealth)
            Health += newMaxHealth - oldMaxHealth;

        Health = Math.Clamp(Health, 1, newMaxHealth);
    }

    // Kills the creature whatever its HP (the Kill effect). Death abilities and rebirths still happen.
    public void KillOutright()
    {
        if (IsDead) return;

        Health = 0;
        Kill();
    }

    public void Kill()
    {
        BattleLog.Write("  " + Name + " has been killed!\n");
        IsDead = true;
        ClearActiveMove();
    }
    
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

    // How many hits the move has gained on the field (negative if it lost some)
    public int GetExtraHits(CreatureMove move)
    {
        return extraHits.TryGetValue(move, out int hits) ? hits : 0;
    }

    // Every hit any of its moves has gained (used to spot a change, e.g. for animations)
    public int GetTotalExtraHits()
    {
        return extraHits.Values.Sum();
    }

    // How many times one of the move's actions hits right now. Extra hits only add to damage,
    // so a move like "deal damage, then +20 Attack to self" hits more but still buffs once.
    // A damaging action always hits at least once.
    public int GetHitCount(CreatureMove move, Action action)
    {
        if (action.Effect != EffectType.Damage)
            return action.HitCount;

        return Math.Max(1, action.HitCount + GetExtraHits(move));
    }

    // Gives a move more hits (or fewer, with a negative amount) for as long as the creature is on the field.
    // moveName "" means every move that deals damage. Rebirth starts the count over.
    public void ChangeHitCount(string moveName, int amount)
    {
        List<CreatureMove> moves = GetMoves()
            .Where(move => moveName == "" ? move.Actions.Any(action => action.Effect == EffectType.Damage)
                                          : move.Name == moveName)
            .ToList();

        if (moves.Count == 0)
        {
            BattleLog.Write("  " + Name + " has no " + (moveName == "" ? "attacks" : moveName) + " to change.\n");
            return;
        }

        foreach (CreatureMove move in moves)
        {
            extraHits[move] = GetExtraHits(move) + amount;

            Action? damage = move.Actions.FirstOrDefault(action => action.Effect == EffectType.Damage);
            int hits = damage == null ? 1 : GetHitCount(move, damage);
            BattleLog.Write("  " + Name + "'s " + move.Name + " now hits " + hits + (hits == 1 ? " time" : " times") + "\n");
        }
    }

    public void ClearActiveMove()
    {
        ActiveMove = new CreatureMove();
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

    // The moves this creature can pick this turn: not out of uses and not on cooldown
    public List<CreatureMove> GetUsableMoves(int turn)
    {
        return GetMoves()
            .Where(move => GetUnusableReason(move, turn) == "")
            .ToList();
    }

    // Why a move can't be picked this turn, e.g. "no uses left" or "on cooldown for 2 more turns".
    // Empty if it can be used.
    public string GetUnusableReason(CreatureMove move, int turn)
    {
        int? uses = GetUsesLeft(move);
        if (uses == 0)
            return "no uses left";

        int cooldown = GetCooldownTurnsLeft(move, turn);
        if (cooldown > 0)
            return "on cooldown for " + cooldown + (cooldown == 1 ? " more turn" : " more turns");

        return "";
    }

    // How many more times the move can be used this battle, or null if it has no limit
    public int? GetUsesLeft(CreatureMove move)
    {
        if (usesLeft.TryGetValue(move, out int uses))
            return uses;
        return null;
    }

    // How many more turns until the move can be used (0 = it can be used this turn)
    public int GetCooldownTurnsLeft(CreatureMove move, int turn)
    {
        if (readyOnTurn.TryGetValue(move, out int readyTurn))
            return Math.Max(0, readyTurn - turn);
        return 0;
    }

    // Called when the creature enters the field. firstTurnItCanAct is the first turn it gets to
    // pick a move (that turn's end is when EndOfFirstTurn abilities fire).
    // Also puts StartsOnCooldown moves on cooldown: a cooldown of 3 keeps the move locked for
    // 3 of the creature's turns, so it can first be used 3 turns later.
    public void EnterField(int firstTurnItCanAct)
    {
        FirstTurn = firstTurnItCanAct;

        foreach (CreatureMove move in GetMoves())
        {
            if (move.StartsOnCooldown)
                readyOnTurn[move] = firstTurnItCanAct + move.Cooldown;
        }
    }

    // Uses up one use of the move and starts its cooldown. A cooldown of 3 used on turn 1
    // means waiting out turns 2, 3 and 4, so it's ready again on turn 5.
    public void SpendMove(CreatureMove move, int turn)
    {
        if (usesLeft.ContainsKey(move))
            usesLeft[move]--;

        if (move.Cooldown > 0)
            readyOnTurn[move] = turn + move.Cooldown + 1;
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// PRINTING FUNCTIONS
//******************************************************************************************************
    public override string ToString()
    {
        return
        $"=== {Name} ===\n" +
        $"Health: {Health:N0} / {GetEffectiveMaxHealth():N0} (Base Max: {BaseMaxHealth:N0})\n" +
        $"Attack: {Attack:N0} (Base: {BaseAttack:N0})\n" +
        $"Speed:  {Speed:N0} (Base: {BaseSpeed:N0})\n" +
        $"Armor:  {Armor:N0} (Base: {BaseArmor:N0})\n" +
        $"Element: {GetElementText()}\n" +
        $"\n" +
        $"--- Move A ---\n" +
        $"{MoveA}\n" +
        $"--- Move B ---\n" +
        $"{MoveB}";
    }
    
    public string ToShortString()
    {
        if (IsEmpty)
            return Name;
            
        return Name + ": HP(" + Health + "/" + GetEffectiveMaxHealth() + ") - Atk(" + GetEffectiveAttack() +
         ") - Spd(" + GetEffectiveSpeed() + ") - Armor(" + GetEffectiveArmor() + ")" + " - Thorns(" + GetEffectiveThorns() + ")" + GetRebirthString() + GetStatusStrings() + GetAuraStrings() + GetTimedBuffStrings();
    }

    public string GetRebirthString()
    {
        if (RebirthsLeft == 0)
            return "";
        return " - Rebirths(" + RebirthsLeft + ")";
    }
    
    public string GetStatusStrings()
    {
        string statusesString = "\n     Statuses: ";
        bool hasStatuses = false;
        
        foreach (Status status in Statuses)
        {
            if(status.IsActive())
            {
                hasStatuses = true;
                statusesString += status.Type + "(" + status.Stacks
                    + (status.GetDamagePercent() != 100 ? ", " + status.GetDamagePercent() + "% damage" : "")
                    + (status.CanBeCured() ? "" : ", incurable")
                    + (status.NeverWearsOff() ? ", permanent" : "") + ") ";
            }
        }
        statusesString += "\n";
        
        if (hasStatuses)
            return statusesString;
        else
            return "";
    }

    public string GetAuraStrings()
    {
        if (AuraBuffs.Count == 0)
            return "";

        return "\n     Auras: " + string.Join(" ", AuraBuffs) + "\n";
    }

    public string GetTimedBuffStrings()
    {
        if (TimedBuffs.Count == 0)
            return "";

        return "\n     Buffs: " + string.Join(" ", TimedBuffs) + "\n";
    }
//______________________________________________________________________________________________________
}
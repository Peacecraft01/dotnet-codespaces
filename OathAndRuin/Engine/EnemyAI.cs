using System;
using System.Collections.Generic;
using System.Linq;

// The computer opponent's decisions. Very simple for now: random but always legal.
// It makes its choices through the same Battle methods the user does.
public static class EnemyAI
{
    // Fills every empty zone with a random card from the hand. Never sacrifices.
    public static void SetCreatures(Battle battle, Player player)
    {
        for (int zone = 1; zone <= Player.ZoneCount; zone++)
        {
            if (!player.Creatures[zone - 1].IsEmpty || player.Hand.Count == 0)
                continue;

            CreatureCard card = player.Hand[GameRandom.Next(player.Hand.Count)];
            battle.SetCreature(player, card, zone);
        }
    }

    // Every creature uses a random usable move on a random valid target. Never skips.
    public static void ChooseMoves(Battle battle, Player player)
    {
        foreach (BattleCreature creature in battle.GetLivingCreatures(player))
        {
            List<CreatureMove> moves = battle.GetUsableMoves(creature);

            if (moves.Count == 0)
                continue; // nothing it can use, so it does nothing this turn

            CreatureMove move = moves[GameRandom.Next(moves.Count)];
            battle.ChooseMove(creature, move, PickRandomTarget(battle, creature, move));
        }
    }

    // A random creature the move could be aimed at, or null if the move doesn't need one
    private static BattleCreature? PickRandomTarget(Battle battle, BattleCreature creature, CreatureMove move)
    {
        if (!Battle.IsChosenTargetType(move.Target))
            return null;

        List<BattleCreature> options = battle.GetValidTargets(creature, move.Target);

        if (options.Count == 0)
            return null;

        return options[GameRandom.Next(options.Count)];
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public class Program
{
    public static void Main()
    {
        // Load all six creature definitions
        List<CreatureDefinition> creatures = new()
        {
            CreatureLibrary.Load("StoneGolem.json"),
            CreatureLibrary.Load("AlexiaTheHuntress.json"),
            CreatureLibrary.Load("Hydra.json"),
            CreatureLibrary.Load("BlackKnight.json"),
            CreatureLibrary.Load("Kraken.json"),
            CreatureLibrary.Load("ThunderstormElemental.json")
        };

        // Shuffle the creature list
        Random.Shared.Shuffle(CollectionsMarshal.AsSpan(creatures));

        Player user = new Player("Sam", 10);
        Player enemy = new Player("Enemy", 10);

        // Assign the first three creatures to the user
        // and the remaining three to the enemy
        for (int i = 0; i < 3; i++)
        {
            user.AddCreature(
                i + 1,
                creatures[i].GenerateCreatureCard().GenerateBattleCreature()
            );

            enemy.AddCreature(
                i + 1,
                creatures[i + 3].GenerateCreatureCard().GenerateBattleCreature()
            );
        }

        Battle battle = new Battle(user, enemy);

        while (!battle.WeHaveAWinner())
        {
            battle.ExecuteTurn();
        }

        battle.AnnounceTheWinner();
    }
}
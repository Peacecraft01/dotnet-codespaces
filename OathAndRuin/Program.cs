using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

//TODOS: 
// Reflect damage for creatures
// End of turn action list for creatures
// On hit action list for creatures (not triggered by reflect damage, shouldn't apply any damage to avoid infinite loops)
// On death action list for creatures
// On ally death action list for creatures
// On enemy death action list for creatures
// Pheonix mechanic to come back to life with X amount of HP after death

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

        bool goRandom = false;

        if(goRandom) //want a random game
        {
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
        }
        else //manually assign creatures
        {
            user.AddCreature(1, CreatureLibrary.Load("Hydra.json").GenerateCreatureCard().GenerateBattleCreature());
            enemy.AddCreature(1, CreatureLibrary.Load("StoneGolem.json").GenerateCreatureCard().GenerateBattleCreature());
            enemy.AddCreature(2, CreatureLibrary.Load("AlexiaTheHuntress.json").GenerateCreatureCard().GenerateBattleCreature());
        }

        Battle battle = new Battle(user, enemy);

        while (!battle.WeHaveAWinner())
        {
            battle.ExecuteTurn();
        }

        battle.AnnounceTheWinner();
    }
}
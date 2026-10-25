using System;

public class Program
{
    public static void Main()
    {
        //Create Creature Definitions from Library
        CreatureDefinition StoneGolem = CreatureLibrary.Load("StoneGolem.json");
        CreatureDefinition Alexia = CreatureLibrary.Load("AlexiaTheHuntress.json");
        CreatureDefinition Hydra = CreatureLibrary.Load("Hydra.json");
        CreatureDefinition BlackKnight = CreatureLibrary.Load("BlackKnight.json");
        CreatureDefinition Kraken = CreatureLibrary.Load("Kraken.json");
        CreatureDefinition ThunderstormElemental = CreatureLibrary.Load("ThunderstormElemental.json");
        
        CreatureCard StoneGolem1 = StoneGolem.GenerateCreatureCard();
        CreatureCard Alexia1 = Alexia.GenerateCreatureCard();
        CreatureCard Hydra1 = Hydra.GenerateCreatureCard();
        CreatureCard BlackKnight1 = BlackKnight.GenerateCreatureCard();

        Player user = new Player("Sam", 10000);
        //user.AddCreature(1, StoneGolem1.GenerateBattleCreature());
        user.AddCreature(2, Alexia1.GenerateBattleCreature());
        //user.AddCreature(3, Hydra1.GenerateBattleCreature());
        
        Player enemy = new Player("Enemy", 10000);
        enemy.AddCreature(1, BlackKnight1.GenerateBattleCreature());
        //enemy.AddCreature(2, StoneGolem5.GenerateBattleCreature());
        //enemy.AddCreature(3, StoneGolem6.GenerateBattleCreature());
        Battle battle = new Battle(user, enemy);
        
        while(!battle.WeHaveAWinner())
        {
            battle.ExecuteTurn();
        }
        
        battle.AnnounceTheWinner();
        
    }
}
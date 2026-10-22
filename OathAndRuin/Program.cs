using System;

public class Program
{
    public static void Main()
    {
        //Create Creature Definitions from Library
        CreatureDefinition StoneGolem = CreatureLibrary.Load("StoneGolem.json");
        //CreatureDefinition Alexia = CreatureLibrary.Load("AlexiaTheHuntress.json");
        
        CreatureCard StoneGolem1 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem2 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem3 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem4 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem5 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem6 = StoneGolem.GenerateCreatureCard();
        //CreatureCard Alexia1 = Alexia.GenerateCreatureCard();

        Player user = new Player("Sam", 10000);
        user.AddCreature(1, StoneGolem1.GenerateBattleCreature());
        //user.AddCreature(2, Alexia1.GenerateBattleCreature());
        user.AddCreature(3, StoneGolem3.GenerateBattleCreature());
        
        Player enemy = new Player("Enemy", 10000);
        enemy.AddCreature(1, StoneGolem4.GenerateBattleCreature());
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
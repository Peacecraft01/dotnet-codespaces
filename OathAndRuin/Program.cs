using System;

public class Program
{
    public static void Main()
    {
        //Create Creature Library
        CreatureDefinition StoneGolem = new CreatureDefinition
                                            (
                                                "Stone Golem",
                                                new ValueRange(8000, 11000), //health
                                                new ValueRange(3000, 4500),  //attack
                                                new ValueRange(100, 150),    //speed
                                                new ValueRange(0, 0),        //armor
                                                ElementType.Earth,
                                                3000,                        //prize
                                                new List<CreatureMoveDefinition> //List of Move A possibilities
                                                {
                                                    new CreatureMoveDefinition
                                                    (
                                                        "Crushing Fist",
                                                        TargetType.SingleEnemy,
                                                        new List<ActionDefinition>
                                                        {
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.Damage,
                                                                Target = TargetType.SingleEnemy,
                                                                Element = ElementType.Earth,
                                                                Amount = new ValueRange(100, 130) //damage multiplier (%)
                                                            },
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.Damage,
                                                                Target = TargetType.Self,
                                                                Amount = new ValueRange(10, 20) //damage multiplier (%)
                                                            }
                                                        }
                                                    ),
                                                    new CreatureMoveDefinition
                                                    (
                                                        "Earthquake",
                                                        TargetType.AllEnemies,
                                                        new List<ActionDefinition>
                                                        {
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.Damage,
                                                                Target = TargetType.AllEnemies,
                                                                Element = ElementType.Earth,
                                                                Amount = new ValueRange(30, 50)
                                                            }
                                                        }
                                                    )
                                                },
                                                new List<CreatureMoveDefinition> //List of Move B possibilities
                                                {
                                                    new CreatureMoveDefinition
                                                    (
                                                        "Ancient Harden",
                                                        TargetType.Self,
                                                        new List<ActionDefinition>
                                                        {
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.Heal,
                                                                Target = TargetType.Self,
                                                                Amount = new ValueRange(800, 1500)
                                                            },
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.StatChange,
                                                                Target = TargetType.Self,
                                                                Amount = new ValueRange(100, 200),
                                                                Stat = StatType.Armor,
                                                                Modifier = StatModifierType.Flat
                                                            }
                                                        }
                                                    ),
                                                    new CreatureMoveDefinition
                                                    (
                                                        "Reckless Sharpen",
                                                        TargetType.Self,
                                                        new List<ActionDefinition>
                                                        {
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.Damage,
                                                                Target = TargetType.Self,
                                                                Amount = new ValueRange(15, 30)
                                                            },
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.StatChange,
                                                                Target = TargetType.Self,
                                                                Amount = new ValueRange(500, 800),
                                                                Stat = StatType.Attack,
                                                                Modifier = StatModifierType.Flat
                                                            },
                                                            new ActionDefinition()
                                                            {
                                                                Effect = EffectType.StatChange,
                                                                Target = TargetType.Self,
                                                                Amount = new ValueRange(20, 40),
                                                                Stat = StatType.Speed,
                                                                Modifier = StatModifierType.Flat
                                                            }
                                                        }
                                                    )
                                                }
                                            );
        
        CreatureCard StoneGolem1 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem2 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem3 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem4 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem5 = StoneGolem.GenerateCreatureCard();
        CreatureCard StoneGolem6 = StoneGolem.GenerateCreatureCard();

        Player user = new Player("Sam", 10000);
        user.AddCreature(1, StoneGolem1.GenerateBattleCreature());
        user.AddCreature(2, StoneGolem2.GenerateBattleCreature());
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
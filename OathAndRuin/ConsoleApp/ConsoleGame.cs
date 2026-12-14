// Plays a Battle in the console: shows the game as text and asks the user for their choices
// with numbered menus. All the game rules live in the engine (Battle); this class only
// displays things and passes the user's choices along.
public class ConsoleGame
{
    private readonly Battle battle;

    private Player User  => battle.UserPlayer;
    private Player Enemy => battle.EnemyPlayer;

    public ConsoleGame(Battle battle)
    {
        this.battle = battle;
    }

    // Plays the whole match, start to finish
    public void Run()
    {
        // Show every battle message as soon as it happens
        BattleLog.OnMessage += Console.Write;

        try
        {
            battle.StartMatch();

            while (battle.Phase != BattlePhase.GameOver)
            {
                // Set phase: the user sets in secret, then the enemy does
                Console.Write(PrintField(Enemy) + "\n");
                RunUserSetPhase();
                EnemyAI.PlaySetPhase(battle, Enemy);
                battle.FinishSetPhase();

                if (battle.Phase == BattlePhase.GameOver)
                    break;

                // Both players now see each other's field and pick moves in secret
                Console.Write(PrintGameState());
                RunUserMoveSelection();
                EnemyAI.ChooseMoves(battle, Enemy);
                battle.ResolveTurn();
            }

            AnnounceTheWinner();
        }
        finally
        {
            BattleLog.OnMessage -= Console.Write;
        }
    }
//______________________________________________________________________________________________________


//******************************************************************************************************
// CREATURE SET PHASE
//******************************************************************************************************
    private void RunUserSetPhase()
    {
        while (true)
        {
            Console.Write(PrintField(User));
            Console.Write(PrintHand(User));

            if (User.Hand.Count == 0)
            {
                Console.Write("You have no cards left to set.\n");
                return;
            }

            Console.Write("Choose a card to play (1-" + User.Hand.Count + "), or 0 to finish:\n");
            int cardChoice = ReadChoice(0, User.Hand.Count);

            if (cardChoice == 0)
            {
                if (User.NoMoreCreatures() && !UserConfirms("Your field is empty, so finishing now means you LOSE. Finish anyway?"))
                    continue;
                return;
            }

            Card chosen = User.Hand[cardChoice - 1];
            Console.Write(chosen.ToCardString());

            if (chosen is CreatureCard card)
            {
                int zone = AskUserForZone(card);
                if (zone != 0)
                    battle.SetCreature(User, card, zone);
            }
            else if (chosen is ActionCard actionCard)
            {
                PlayUserActionCard(actionCard);
            }
        }
    }

    // Asks which creature an Action Card goes on (if it needs one), then plays it
    private void PlayUserActionCard(ActionCard card)
    {
        List<BattleCreature> creatures = battle.GetLivingCreatures(User);

        if (creatures.Count == 0)
        {
            Console.Write("You have no creatures on the field to play " + card.Name + " on.\n");
            return;
        }

        if (!card.NeedsTarget())
        {
            if (UserConfirms("Play " + card.Name + " on all your creatures?"))
                battle.PlayActionCard(User, card, null);
            return;
        }

        Console.Write("Choose a creature for " + card.Name + ":\n");
        for (int i = 0; i < creatures.Count; i++)
            Console.Write("  " + (i + 1) + ") " + creatures[i].Name + "\n");
        Console.Write("  0) Cancel\n");

        int choice = ReadChoice(0, creatures.Count);
        if (choice != 0)
            battle.PlayActionCard(User, card, creatures[choice - 1]);
    }

    // Returns the zone (1 to Player.ZoneCount) the user wants to set the card in, or 0 to cancel
    private int AskUserForZone(CreatureCard card)
    {
        Console.Write("Choose a zone for " + card.Name + ":\n");

        for (int zone = 1; zone <= Player.ZoneCount; zone++)
        {
            BattleCreature current = User.Creatures[zone - 1];

            if (current.IsEmpty)
                Console.Write("  " + zone + ") Empty\n");
            else if (User.CanSetCreature(zone))
                Console.Write("  " + zone + ") " + current.Name + " (sacrifice it: -" + current.Prize + " life)\n");
            else
                Console.Write("  " + zone + ") " + current.Name + " (can't sacrifice: its prize of " + current.Prize + " would end the game)\n");
        }
        Console.Write("  0) Cancel\n");

        return ReadChoice(0, Player.ZoneCount);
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
    // The user picks a move and (if needed) a target for each of their creatures
    private void RunUserMoveSelection()
    {
        foreach (BattleCreature creature in battle.GetLivingCreatures(User))
        {
            List<CreatureMove> moves = battle.GetUsableMoves(creature);

            if (creature.GetMoves().Count == 0)
            {
                Console.Write(creature.Name + " has no moves to use.\n");
                continue;
            }

            Console.Write("Select which move to use for " + creature.Name + "\n");
            for (int i = 0; i < moves.Count; i++)
            {
                Console.Write((i + 1) + ") " + moves[i].Describe(creature.GetEffectiveAttack(), creature.GetExtraHits(moves[i])));

                int? usesLeft = creature.GetUsesLeft(moves[i]);
                if (usesLeft != null)
                    Console.Write("  Uses left: " + usesLeft + "\n");
                Console.Write(DescribeMatchups(moves[i]));
                Console.Write("\n");
            }
            Console.Write((moves.Count + 1) + ") Skip\n");

            // Moves it has but can't pick right now, so the user knows why they're missing
            foreach (CreatureMove lockedMove in creature.GetMoves().Where(m => !moves.Contains(m)))
                Console.Write("   Can't use " + lockedMove.Name + ": " + battle.GetUnusableReason(creature, lockedMove) + "\n");

            int moveSelection = ReadChoice(1, moves.Count + 1);
            if (moveSelection > moves.Count)
                continue; // skipped: the creature does nothing this turn

            CreatureMove move = moves[moveSelection - 1];
            battle.ChooseMove(creature, move, AskUserForTarget(creature, move));
        }
    }

    // Asks the user which creature their move should target.
    // Returns null if the move doesn't need a chosen target (or there is nothing valid to pick).
    private BattleCreature? AskUserForTarget(BattleCreature creature, CreatureMove move)
    {
        if (!Battle.IsChosenTargetType(move.Target))
            return null;

        List<BattleCreature> options = battle.GetValidTargets(creature, move.Target);

        if (options.Count == 0)
        {
            Console.Write("  There are no valid targets for " + move.Name + "\n");
            return null;
        }

        Console.Write("Select a target:\n");
        for (int i = 0; i < options.Count; i++)
            Console.Write("  " + (i + 1) + ") " + options[i].Name + " (" + battle.GetOwner(options[i]).Name + ")\n");

        int selection = ReadChoice(1, options.Count);
        return options[selection - 1];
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
// PRINTING FUNCTIONS
//******************************************************************************************************
    private void AnnounceTheWinner()
    {
        Console.Write("\n");
        Player? winner = battle.GetWinner();

        if (winner == null)
            Console.Write("THE GAME ENDED IN A DRAW!!!\n");
        else if (winner == User)
            Console.Write(User.Name + " WON!!!\n");
        else
            Console.Write(User.Name + " LOST :(\n");
    }

    private string PrintGameState()
    {
        return
            "\n" +
            "===== TURN " + battle.Turn + ": BATTLE ===================================================\n" +
            PrintField(Enemy) +
            "\n" +
            PrintField(User) +
            "===========================================================================\n\n";
    }

    // How the move's element lines up against each enemy, e.g. "  Super effective vs Kraken"
    // (one line per enemy that doesn't take normal damage)
    private string DescribeMatchups(CreatureMove move)
    {
        Action? damage = move.Actions.FirstOrDefault(action => action.Effect == EffectType.Damage);
        if (damage == null)
            return "";

        return string.Concat(battle.GetLivingCreatures(Enemy)
            .Select(enemy => (enemy, text: TypeChart.Describe(Battle.GetElementalPercent(damage, enemy))))
            .Where(matchup => matchup.text != "")
            .Select(matchup => "  " + matchup.text + " vs " + matchup.enemy.Name + "\n"));
    }

    // A player's life, card counts and their three zones
    private string PrintField(Player player)
    {
        return
            player.Name + ": Life(" + player.Health + ") - Hand(" + player.Hand.Count + ") - Deck(" + player.Deck.Count + ")\n" +
            string.Concat(player.Creatures.Select((creature, i) => "  Zone " + (i + 1) + ": " + creature.ToShortString() + "\n"));
    }

    // The cards in a player's hand, numbered for choosing
    private string PrintHand(Player player)
    {
        string text = "Your hand:\n";

        for (int i = 0; i < player.Hand.Count; i++)
            text += "  " + (i + 1) + ") " + player.Hand[i].ToShortString() + "\n";

        return text;
    }
}

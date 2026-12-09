using System;
using System.Collections.Generic;
using System.Linq;

// Anything that can be in a deck or a hand: a CreatureCard (set on the field) or an
// ActionCard (played once on your own creatures, then gone).
public abstract class Card
{
    public string               Name            { get; protected set; } = "Empty";

    // One line for hand listings
    public abstract string ToShortString();

    // The full card as a text box, for the console
    public abstract string ToCardString();
}

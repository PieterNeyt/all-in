using System;
using System.Collections.Generic;

public enum VisitorKind : byte { None, Nobody, Teller, Photographer }

// Waits: somebody comes this evening, but has not knocked yet. From Enters on the door of the bedroom is his, until it is shut behind him.
public enum VisitorStep : byte { None, Waits, Knocks, Enters, Stands, Leaves, Shuts }

public enum VisitorCard { None = -1, Feather, Cat, Duck, Fiddlers, Candle, Eyes, Head, Chip }

[Serializable]
public class VisitorState
{
    // The evening that is over or going on, as the number of the night before it.
    public int Evening;
    public VisitorKind Kind, Last;
    public VisitorStep Step;
    public bool IsOffended;
    // Who draws a card now, or on whose shoulder the hand lies.
    public int Chosen = -1;
    // What lies on the tray, -1 where nothing lies, and which of the three was turned.
    public int[] Cards = { -1, -1, -1 };
    public int Pick = -1;
    // Who drew this evening, a bit for every body. Draws only goes up: every deal follows from it.
    public int Drew, Draws;
    // The card of every body, and the night for which they count. As it is in the book, see Know.
    public int[] Held = { -1, -1, -1, -1 };
    public int CardNight;
    // Who still has a house chip, and who was given every card there is: a bit for every body.
    public int Chips, Full;
    // Only goes up: how often a portrait gave somebody away, and whom the last time.
    public int Told, ToldOf;
    // How far the wet shoes came, and since which evening. Below 0 there are none.
    public int Shoes = -1, ShoesSince;
    public int Photos;

    public static bool Has(int bits, int which) => (bits >> which & 1) != 0;
}

// Of one person, whatever body he has: what he was given in this game, a bit for every card, and his last card with the night for which it counts.
[Serializable]
public class VisitorPage
{
    public string Person;
    public int Given, Card, Night;
    public bool HasChip;
}

// Only where it is decided: who somebody is stays there.
[Serializable]
public class VisitorBook
{
    public List<VisitorPage> Pages = new List<VisitorPage>();

    public VisitorPage Of(string person) => Pages.Find(p => p.Person == person);
    public bool HasCardsFor(int night) => Pages.Exists(p => p.Night == night);
    // Everybody draws once a visit.
    public bool SawHer(int times) => Pages.Exists(p => CardsOf(p) >= times);

    static int CardsOf(VisitorPage page)
    {
        int cards = 0;
        for (int left = page.Given; left != 0; left &= left - 1) cards++;
        return cards;
    }
}

[Serializable]
public class VisitorKept
{
    public VisitorState State = new VisitorState();
    public VisitorBook Book = new VisitorBook();
}

// Who knocks on the door between two nights, when, and what the cards of the fortune teller do. All times in seconds.
public static class VisitorRules
{
    public const int From = 2, Steps = 9, TellerComes = 2;
    public const float First = 12f, Again = 8f, Bangs = 15f, Breaks = 20f;
    // Of one card: they are laid, somebody chooses, and everybody sees all three. With four players she is there for about 67 seconds.
    public const float Dark = 4.5f, Comes = 3.2f, Goes = 3.2f, Deals = 1.4f, ChooseFor = 11.2f, Shows = 3.9f, Sweeps = 0.5f;
    public const float PoseFrom = 1.5f, FlashAt = 11.5f, PackAt = 14.5f, GivesUp = 8f;

    // Does: said to whoever has it. Others: said about him, after his name.
    static readonly (string name, string does, string others)[] cards =
    {
        ("THE FEATHER", "nothing you carry weighs anything", "carries without weight"),
        ("THE CAT", "one life more", "has one life more"),
        ("THE DUCK", "every step you take quacks", "quacks"),
        ("THE FIDDLERS", "music plays when you run", "runs to music"),
        ("THE DEAD CANDLE", "your torch goes out when he is near", "has a torch that fears the demon"),
        ("THE EYES", "the portraits tell him where you are", "is watched by the portraits"),
        ("THE BIG HEAD", "your head is twice as large", "has a big head"),
        ("THE HOUSE CHIP", "one spin of the pit boss's wheel is on the house", "has a house chip"),
    };
    static readonly VisitorCard[][] kinds = { new[] { VisitorCard.Feather, VisitorCard.Cat, VisitorCard.Chip }, new[] { VisitorCard.Duck, VisitorCard.Fiddlers, VisitorCard.Head }, new[] { VisitorCard.Candle, VisitorCard.Eyes } };

    public static int Count => cards.Length;
    public static string NameOf(VisitorCard card) => cards[(int)card].name;
    public static string Does(VisitorCard card) => cards[(int)card].does;
    public static string Others(VisitorCard card) => cards[(int)card].others;

    public static int All => (1 << Count) - 1;

    // Not twice in one evening, and not once he has had them all.
    public static bool MayDraw(VisitorBook book, string person, int night) => book.Of(person) is not VisitorPage page || page.Night != night + 1 && page.Given != All;

    // About two of three evenings, the teller most often, and never the same one twice in a row. MayDraw: whether anybody here still may.
    public static VisitorKind WhoComes(uint gameSeed, int night, VisitorKind last, VisitorBook book, bool mayDraw)
    {
        // She was here already when the game was left: only for who did not draw yet.
        if (book.HasCardsFor(night + 1)) return mayDraw ? VisitorKind.Teller : VisitorKind.None;
        uint chance = EventRules.Mixed(gameSeed + (uint)night * 7919u + 13u);
        if (night < From || chance % 3 == 0) return VisitorKind.None;
        var may = new List<VisitorKind> { VisitorKind.Nobody, VisitorKind.Teller, VisitorKind.Teller, VisitorKind.Photographer };
        may.RemoveAll(who => who == last || who == VisitorKind.Teller && (!mayDraw || book.SawHer(TellerComes)));
        return may[(int)(chance / 3 % (uint)may.Count)];
    }

    public static void Begin(VisitorState state, VisitorBook book, int night, VisitorKind kind)
    {
        if (book.HasCardsFor(night + 1)) state.Last = VisitorKind.Teller;
        (state.Evening, state.Kind, state.IsOffended, state.Chosen, state.Pick, state.Drew, state.CardNight) = (night, kind, false, -1, -1, 0, night + 1);
        Array.Fill(state.Cards, -1);
        Array.Fill(state.Held, -1);
    }

    // Three cards that he never had: one good, one that is only funny and one bad, as long as there are any.
    public static void Draw(VisitorState state, VisitorBook book, uint gameSeed, int body, string person)
    {
        int given = book.Of(person)?.Given ?? 0;
        (state.Chosen, state.Pick, state.Drew, state.Draws) = (body, -1, state.Drew | 1 << body, state.Draws + 1);
        uint chance = EventRules.Mixed(gameSeed + (uint)state.Draws * 104729u + 5u);
        int Take(List<int> from)
        {
            chance = EventRules.Mixed(chance + 77u);
            int card = from[(int)(chance % (uint)from.Count)];
            from.Remove(card);
            return card;
        }
        var left = new List<int>();
        for (int card = 0; card < Count; card++) if (!VisitorState.Has(given, card)) left.Add(card);
        var dealt = new List<int>();
        foreach (VisitorCard[] kind in kinds)
        {
            List<int> own = left.FindAll(card => Array.IndexOf(kind, (VisitorCard)card) >= 0);
            if (own.Count == 0) continue;
            dealt.Add(Take(own));
            left.Remove(dealt[^1]);
        }
        while (dealt.Count < 3 && left.Count > 0) dealt.Add(Take(left));
        // Two lie left and right, one in the middle.
        Array.Fill(state.Cards, -1);
        foreach (int place in dealt.Count == 1 ? new[] { 1 } : dealt.Count == 2 ? new[] { 0, 2 } : new[] { 0, 1, 2 }) state.Cards[place] = Take(dealt);
    }

    public static void Give(VisitorState state, VisitorBook book, string person, int which)
    {
        VisitorPage page = book.Of(person);
        if (page == null) book.Pages.Add(page = new VisitorPage { Person = person });
        (state.Pick, page.Card, page.Night) = (which, state.Cards[which], state.CardNight);
        page.Given |= 1 << page.Card;
        page.HasChip |= page.Card == (int)VisitorCard.Chip;
        Know(state, book, state.Chosen, person);
    }

    // What the book says about whoever has this body now. Gives whether that is new.
    public static bool Know(VisitorState state, VisitorBook book, int body, string person)
    {
        VisitorPage page = book.Of(person);
        (int held, int chips, int full) before = (state.Held[body], state.Chips, state.Full);
        state.Held[body] = page != null && page.Night == state.CardNight ? page.Card : -1;
        state.Chips = With(state.Chips, body, page != null && page.HasChip);
        state.Full = With(state.Full, body, page != null && page.Given == All);
        return before != (state.Held[body], state.Chips, state.Full);
    }

    static int With(int bits, int which, bool isOn) => isOn ? bits | 1 << which : bits & ~(1 << which);

    // For the kept game while somebody is still here: he knocks again. Who drew keeps his card.
    public static void Undo(VisitorState state)
    {
        if (state.Step != VisitorStep.None) (state.Step, state.Evening) = (VisitorStep.None, state.Evening - 1);
    }
}

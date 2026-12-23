using System;

// What the players write down when they have looked at something long enough: the name of the model, and what each of the two makes of it.
public static class BookThings
{
    public static readonly (string model, string nerd, string driver)[] All =
    {
        ("Key board", "Twelve hooks, eleven keys. Of course.", "One key is gone. Not me."),
        ("Reception desk", "Desk without a computer. Suspicious.", "Desk. No sweets in the drawer."),
        ("Desk bell", "Bell. Rang by itself? Unproven.", "Bell. It goes ding."),
        ("Grandfather clock", "This clock is always at twenty to twelve.", "Clock is slow. So am I."),
        ("Great clock", "The clock has a face. I mean a face.", "The big clock looks hungry too."),
        ("Portrait 1", "Portrait. The eyes are on hinges.", "Painting. He looks like he ate well."),
        ("Portrait 2", "Portrait 2. It blinked or I did.", "Lady in a frame. Followed me to the sofa."),
        ("Portrait 3", "Portrait 3. No name. No date. No ears?", "This one would not share his soup."),
        ("Portrait 4", "Portrait 4. The paint is still wet.", "Small painting. Smells of gravy."),
        ("Armchair", "Armchair. Warm. We just got here.", "Good chair. It hugged back."),
        ("Sofa", "Sofa. Something is between the cushions.", "Found a tooth in the sofa. Not mine."),
        ("Coat rack", "Coats of other guests. Many.", "One of these coats fits me. Weird."),
        ("Luggage pile", "Suitcases. Nobody travels home without one.", "Somebody packed sandwiches. Too old."),
        ("Umbrella stand", "Umbrellas, all wet. It is not raining.", "One umbrella is dripping. Red."),
        ("Shoe row", "Shoes in a row. They point at the door.", "Shoes. No feet in them, I checked."),
        ("Cellar hatch", "A hatch. Locked from below.", "Little door in the floor. It smells of dinner."),
        ("Dust sheet", "Something under a sheet. We leave it.", "The sheet breathes. Probably wind."),
        ("Bedroom bed", "One bed. Two of us. The pillow is warm.", "Big bed. Somebody kept it warm. Nice."),
        ("Bedroom wardrobe", "Eleven uniforms, all one size.", "Wardrobe. No snacks."),
        ("Bedroom shoe", "One shoe. Where is the rest?", "A shoe. My size, sadly."),
        ("Entrance corridor coat hooks", "Hooks in the wall. Too high for coats.", "Meat hooks? Coat hooks. Coat hooks."),
        ("Corridor crack door", "A door on a chain. The eye was not mine.", "Somebody said hello in there. With a spoon."),
        ("Arched corridor drain", "A drain, in a corridor. Why.", "The hole in the floor burped."),
    };

    // Only when both saw it, each with their own eyes. In the order of BookSeen.
    public static readonly string[] Seen =
    {
        "A man on the gallery. We both saw him. Then it was a gallery.",
        "He does not blink. We took turns to check.",
        "He stood further away. Nobody saw him walk.",
        "That chair was not looking at the door before.",
        "A room is not where we left it.",
    };

    static readonly string[] Pens = { "The hungry one", "The tall one" };

    public static string NameOf(Speaker who) => who == Speaker.Nerd ? Pens[1] : Pens[0];
}

public enum BookSeen { Figure, Host, Closer, Chair, Moved }

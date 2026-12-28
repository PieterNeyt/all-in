using System;
using System.Globalization;
using UnityEngine;

// The five signs of the drug room: on the vats, the bottles, the rack and the card. Every one is a few strokes between -1 and 1.
public static class BrewSigns
{
    public static readonly Vector2[][][] All = Array.ConvertAll(new[]
    {
        "-.7 .7,-.1 .9,.4 .5,.5 0,.4 -.5,-.1 -.9,-.7 -.7,0 -.35,.12 0,0 .35,-.7 .7",
        "0 .95,-.55 -.15,-.4 -.7,0 -.9,.4 -.7,.55 -.15,0 .95|-.2 -.35,0 -.6",
        "0 .9,0 -.9|-.6 .35,.6 .35|-.35 -.9,.35 -.9",
        "-.8 0,-.4 .5,0 0,.4 -.5,.8 0|-.8 -.55,-.4 -.05,0 -.55,.4 -1,.8 -.55",
        "0 .9,.8 -.7,-.8 -.7,0 .9|0 .1,0 -.35",
    }, sign => Array.ConvertAll(sign.Split('|'), stroke => Array.ConvertAll(stroke.Split(','), Point)));

    static Vector2 Point(string words)
    {
        float[] two = Array.ConvertAll(words.Split(' '), n => float.Parse(n, CultureInfo.InvariantCulture));
        return new Vector2(two[0], two[1]);
    }
}

using System.Linq;
using UnityEngine;
using static Stonework;

public static class ShopTools
{
    // Letters nobody taught anybody. Also for the seal on the door: strokes in a square of 1 by 1.
    public static readonly Vector2[][][] Signs = new[]
    {
        "0 1,0 0,.6 -.2|0 .5,.6 .7", "0 0,.5 1,1 0|.5 1,.5 -.3", "0 1,1 .6,0 .3,1 0", ".5 0,.5 1|0 .8,1 .8|.2 .35,.8 .5", "0 0,.2 1,.8 1,1 0|.5 .5,.5 -.2", "0 1,1 1,.3 0|.1 .5,.9 .4", ".1 0,.1 1,.9 .5,.1 .4|.6 .2,1 -.2", "0 .5,.5 1,1 .5,.5 0,0 .5|.5 .5,.5 .45",
    }.Select(sign => sign.Split('|').Select(line => line.Split(',').Select(p => { float[] n = p.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return H(n[0] - 0.5f, n[1] - 0.5f); }).ToArray()).ToArray()).ToArray();
}

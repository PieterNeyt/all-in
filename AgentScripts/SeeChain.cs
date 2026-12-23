using System.Threading.Tasks;
using UnityEngine;

public static class SeeChain
{
    public static async Task<string> All()
    {
        var partner = Object.FindAnyObjectByType<Partner>();
        partner.enabled = false;
        Player me = partner.Bodies[partner.Me], other = partner.Bodies[1 - partner.Me];
        me.HasControl = false;
        me.Place(new Vector3(-1f, 0f, 4f), 90f, -12f);
        other.Place(new Vector3(0.7f, 0f, 4f), 270f, 0f);
        partner.Chain.Attach();
        await Task.Delay(1500);
        ScreenCapture.CaptureScreenshot("Temp/Shots/chain0.png");
        await Task.Delay(400);
        me.Place(new Vector3(-1f, 0f, 4f), 90f, -50f);
        await Task.Delay(700);
        ScreenCapture.CaptureScreenshot("Temp/Shots/chain1.png");
        await Task.Delay(400);
        partner.enabled = me.HasControl = true;
        return $"me {me.Who}, chain {partner.Chain.IsOn}, apart {Vector3.Distance(me.transform.position, other.transform.position):0.00}";
    }
}

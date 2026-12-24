using System.Collections.Generic;
using UnityEngine;

// The names and the bill at the end. What nobody played is not on it.
public static class Bill
{
    const string Big = "OTTO", Thin = "DESMOND", Gap = "<size=12> </size>";

    public static string Of(Stay.Page stay)
    {
        var lines = new List<string> { "<size=64>ALL IN</size>", "", "" };
        void Item(string what, string much, string remark = "")
        {
            lines.Add($"{what}   <b>{much}</b>");
            if (remark != "") lines.Add($"<size=19><i>{remark}</i></size>");
            lines.Add(Gap);
        }
        Item("The IT nerd", Thin);
        Item("The big one", Big);
        Item("The gym bro", "BARNABY", "still holding the door");
        Item("The photographer", "PIP", "still holding very still");
        lines.AddRange(new[] { "", "<size=40>YOUR STAY</size>", "" });
        Item("One night", Time(stay.Seconds), "longer than most");
        if (stay.HadDinner) Item("Wrong cards at dinner", stay.WrongCards == 0 ? "NONE" : stay.WrongCards.ToString(), stay.WrongCards == 0 ? "he had hoped for one" : "he kept count too");
        if (stay.HadComfort) Hanging(Mathf.RoundToInt(stay.BigHung), Mathf.RoundToInt(stay.ThinHung));
        if (stay.HadCamera) Item("Photos taken", stay.Photos == 0 ? "NONE" : stay.Photos.ToString(), stay.Photos == 0 ? "Pip would have" : "he blinked in none of them");
        if (stay.HadYard) Item("Waved back", stay.BigWaves > 0 && stay.ThinWaves > 0 ? "BOTH" : stay.BigWaves > 0 ? Big : stay.ThinWaves > 0 ? Thin : "NOBODY", stay.BigWaves + stay.ThinWaves > 0 ? "it meant a lot to him" : "he noticed");
        if (stay.HadYard) Item("Sandwich for Barnaby", stay.HasSandwich ? "DELIVERED" : "STILL IN A POCKET", stay.HasSandwich ? "extra egg" : "");
        Item("Breakfast", "INCLUDED", "not eaten, not refunded");
        Item("Checked in", "4");
        Item("Checked out", "3", "please count again");
        lines.Add("");
        Item("The host", "POSITION OPEN");
        // Asked by CC BY 4.0, for the demon and the friends. The wolf is free, and only polite.
        Item("Movement", "IAN MASON", "The 100STYLE Dataset, retargeted by Daniel Holden, CC BY 4.0, adapted");
        Item("Running on four legs", "QUATERNIUS", "a wolf");
        return string.Join("\n", lines).TrimEnd('\n');

        void Hanging(int big, int thin)
        {
            if (big == 0 && thin == 0) Item("Hung around longest", "NOBODY", "the hooks were ready");
            else if (big == thin) Item("Hung around longest", $"BOTH, {Time(big)}", "how polite");
            else Item("Hung around longest", $"{(big > thin ? Big : Thin)}, {Time(Mathf.Max(big, thin))}", Mathf.Min(big, thin) > 0 ? $"the other one {Time(Mathf.Min(big, thin))}" : "the other one was busy");
        }
    }

    static string Time(float seconds)
    {
        int all = Mathf.RoundToInt(seconds), hours = all / 3600, minutes = all / 60 % 60;
        return hours > 0 ? $"{hours} H {minutes} MIN" : minutes > 0 ? $"{minutes} MIN {all % 60} S" : $"{all} S";
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

// Behind the plus of an empty place: what a friend has to type, and a click copies it.
public class InvitePage : Sheet
{
    static readonly Vector2 Size = new Vector2(560f, 400f);

    RectTransform card;

    public static InvitePage Open(Action closed) => Open<InvitePage>("Invite", closed);

    void Update()
    {
        if (NetPlayer.Mine == null) Close();
    }

    protected override void Write()
    {
        card = Paper.Card(transform, Size, "INVITE");
        Session session = Session.Now;
        if (!NetPlayer.Mine.IsServer) Address(Session.KnockedLast, "what you typed yourself", 60f);
        else if (session.Near != "" && session.Far != "")
        {
            Address(session.Near, "on the same Wi-Fi", 84f);
            Address(session.Far, "from another house, with Tailscale", 6f);
        }
        else Address(session.Invitation, "your friends type this", 60f);
        if (NetPlayer.Mine.IsServer) Paper.Write(card, "Windows may ask about the network: choose Allow, or nobody can come in. It can be behind the game: Alt+Tab.", 16, new Vector2(0f, -84f), new Vector2(Size.x - 80f, 50f), TextAnchor.MiddleCenter, Paper.Faded);
        PaperButton done = Paper.Button(card, "DONE", new Vector2(0f, -152f), new Vector2(220f, 44f), Close);
        if (card.GetComponentInChildren<PaperLine>() == done) done.Select();
    }

    void Address(string address, string where, float high)
    {
        if (address == "")
        {
            Paper.Write(card, "No network. Connect this computer and make a lobby again.", 19, new Vector2(0f, high), new Vector2(Size.x - 80f, 50f), TextAnchor.MiddleCenter, Paper.Red);
            return;
        }
        Text below = Paper.Write(card, where, 16, new Vector2(0f, high - 30f), new Vector2(Size.x - 80f, 26f), TextAnchor.MiddleCenter, Paper.Faded);
        PaperButton button = Paper.Button(card, address, new Vector2(0f, high), new Vector2(380f, 44f), () => (GUIUtility.systemCopyBuffer, below.text) = (address, "copied"));
        button.GetComponentInChildren<Text>().color = Paper.Red;
        button.Select();
    }
}

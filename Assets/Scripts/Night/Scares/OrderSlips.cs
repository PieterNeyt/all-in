using System.Linq;
using UnityEngine;

// The orders of tonight above the kitchen hatch: you. Everybody works out the same, so nothing of it is sent.
public class OrderSlips : MonoBehaviour
{
    const float Every = 1f;
    static readonly string[] How = { "rare", "well done", "on the bone", "no onions" };

    // One for every body, and where the words go on it: read from the -z of that place.
    public Transform[] Slips, Words;
    public Material Clay;
    public float Wide, Size;

    readonly string[] shown = new string[Crew.Most];
    float untilNext;

    void Update()
    {
        if ((untilNext -= Time.deltaTime) > 0f) return;
        untilNext = Every;
        for (int i = 0; i < Crew.Most; i++)
        {
            bool isServed = Night.Now.IsDead(i);
            string order = !Crew.Now.IsPlaying(i) ? "" : $"1 {NameOf(i)}, {(isServed ? "SERVED" : How[(i + Night.Now.State.Number) % How.Length])}";
            if (order != shown[i]) Write(i, shown[i] = order, isServed);
        }
    }

    // As far as somebody can write it.
    static string NameOf(int body) => string.Concat(NetPlayer.NameOf(body).Where(l => l == ' ' || Ink.Knows(l)));

    void Write(int i, string order, bool isServed)
    {
        if (Words[i].childCount > 0) Destroy(Words[i].GetChild(0).gameObject);
        Slips[i].gameObject.SetActive(order != "");
        if (order == "") return;
        // Written makes its ink in Awake.
        var paper = new GameObject("Order");
        paper.SetActive(false);
        paper.transform.SetParent(Words[i], false);
        var ink = paper.AddComponent<Written>();
        (ink.What, ink.By, ink.Words, ink.Size, ink.Wide, ink.Clay) = (Drawing.Words, isServed ? Written.Hand.Host : Written.Hand.Round, order, Size, Wide, Clay);
        paper.SetActive(true);
    }
}

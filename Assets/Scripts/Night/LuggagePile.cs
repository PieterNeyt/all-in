using System.Collections.Generic;
using UnityEngine;

// The luggage that the porter has got back, on the trolley beside his desk and later also against the wall behind it. What he has: ChoresState.Luggage, so it is kept and whoever comes later sees it too.
// When it is complete all of it opens once by itself. When the front door is open his guests are gone, and so is everything they had.
public class LuggagePile : MonoBehaviour
{
    // Seconds that all of it stays open, that one case falls on its place, and how far.
    const float Lasts = 6f, Opens = 0.14f, Drops = 0.09f, High = 0.04f, Apart = 0.04f;
    const int Coins = 40;
    // Degrees that the lid of every kind has room for, where it stands. What has none only shakes.
    static readonly float[] Wide = { 24f, 65f, 28f, 0f, 10f, 0f, 60f };

    public static LuggagePile Now { get; private set; }

    // By the scene builder: the prefab of every kind, and every kind on its place, and then all of them again.
    public GameObject[] Kinds, Cases;

    readonly bool[] stands = new bool[LuggageKinds.Most];
    Vector3[] places;
    Transform[] lids;
    Quaternion[] shut;
    bool isHeard, hadSprung, hasSlammed;
    float sprung = 99f, fell = 99f;
    int newest = -1, count = -1;

    void Awake()
    {
        Now = this;
        (places, lids, shut) = (new Vector3[Cases.Length], new Transform[Cases.Length], new Quaternion[Cases.Length]);
        for (int i = 0; i < Cases.Length; i++)
        {
            (places[i], lids[i]) = (Cases[i].transform.localPosition, Cases[i].transform.Find("Lid"));
            if (lids[i] != null) shut[i] = lids[i].localRotation;
            Cases[i].SetActive(false);
        }
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void Update()
    {
        if (!Chores.Now.IsKnown) return;
        List<int> all = Chores.Now.State.Luggage;
        // The last one is still in his hands.
        int has = GreatDoor.IsBlown ? 0 : all.Count - (NightPorter.Now.IsBringing ? 1 : 0);
        if (has != count) Place(all, has);
        if (Session.Decides && !Chores.Now.State.HasSprung && fell > 1f && has >= ChoreRules.LuggageFor(Crew.Now.Playing.Count)) Chores.Now.Spring(Coins);
        if (!isHeard) (isHeard, hadSprung) = (true, Chores.Now.State.HasSprung);
        if (hadSprung != Chores.Now.State.HasSprung) Spring();
        fell += Time.deltaTime;
        if (newest >= 0) Fall();
        if (sprung < Lasts + 1f) Shake();
    }

    void Place(List<int> all, int has)
    {
        System.Array.Clear(stands, 0, stands.Length);
        int last = -1;
        for (int i = 0; i < has; i++)
        {
            int at = all[i] < LuggageKinds.All.Length && stands[all[i]] ? all[i] + LuggageKinds.All.Length : all[i];
            if (!stands[at]) last = at;
            stands[at] = true;
        }
        for (int i = 0; i < Cases.Length; i++) Cases[i].SetActive(stands[i]);
        if (count >= 0 && has == count + 1 && last >= 0) (newest, fell) = (last, 0f);
        count = has;
    }

    void Fall()
    {
        float left = 1f - Mathf.Clamp01(fell / Drops);
        Cases[newest].transform.localPosition = places[newest] + Vector3.up * (High * (1f - (1f - left) * (1f - left)));
        if (left > 0f) return;
        Mixer.Here.Play("Loot thuds", Cases[newest].transform.position, 1f);
        newest = -1;
    }

    void Spring()
    {
        (hadSprung, sprung, hasSlammed) = (true, 0f, false);
        if (House.Now.IsPlaced(NightRing.Hall)) Mixer.Here.Play("Luggage springs open", transform.position + Vector3.up, 1f);
        NightPorter.Now.Says("All of them have packed. Now they wait for the door", Lasts);
    }

    void Shake()
    {
        sprung += Time.deltaTime;
        bool isOver = sprung > Lasts;
        if (isOver && !hasSlammed)
        {
            hasSlammed = true;
            if (House.Now.IsPlaced(NightRing.Hall)) Mixer.Here.Play("Luggage slams shut", transform.position + Vector3.up, 1f);
        }
        for (int i = 0; i < Cases.Length; i++)
        {
            float own = sprung - i % LuggageKinds.All.Length * Apart, open = isOver ? 1f - Mathf.Clamp01((sprung - Lasts) / Opens) : Mathf.Clamp01(own / Opens), trembles = open * Mathf.Sin(sprung * 61f + i * 2f);
            if (lids[i] != null) lids[i].localRotation = shut[i] * Quaternion.Euler(-(Wide[i % LuggageKinds.All.Length] * open + 1.5f * (trembles + open)), 0f, 0f);
            if (i != newest) Cases[i].transform.localPosition = places[i] + Vector3.up * (0.002f * (open + trembles));
        }
    }
}

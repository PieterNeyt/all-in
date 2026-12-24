# polish

After all of parts3.txt, repair1 and untie. Code only: nothing has to be made again.

## 1. No hands and nothing in them during the scare

Assets/Scripts/Night/Hunter.cs
OLD
```
    bool isOut, isDrawn, isTaken, isScaring;
```
NEW
```
    bool isOut, isDrawn, isTaken, isScaring;
    Renderer[] unseen;
```
OLD
```
            Look.Scare(Crew.Now.View, () => isScaring = false);
        }
```
NEW
```
            Look.Scare(Crew.Now.View, () => { isScaring = false; ShowMine(true); });
            ShowMine(false);
        }
```
OLD
```
    // He has somebody else: one scream, out of the doorway
```
NEW
```
    // Only the drawing: what he holds falls out of his hands as always.
    void ShowMine(bool isSeen)
    {
        if (!isSeen)
        {
            Transform thing = Bags.Now.InHand(Crew.Now.Me);
            Renderer[] all = Mine.GetComponentsInChildren<Renderer>(true).Concat(walkers[Crew.Now.Me].GetComponentsInChildren<Renderer>(true)).Concat(thing == null ? new Renderer[0] : thing.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
            unseen = Array.FindAll(all, part => !part.forceRenderingOff);
        }
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = !isSeen;
    }

    // He has somebody else: one scream, out of the doorway
```
OLD
```
using System;
using UnityEngine;
```
NEW
```
using System;
using System.Linq;
using UnityEngine;
```

## 2. The titles: higher, on a soft dark band, 5 seconds, not over a face

Assets/Scripts/Night/NightWords.cs
OLD
```
    const float NumberTime = 7f, Fading = 0.8f;
```
NEW
```
    const float NumberTime = 5f, Fading = 0.8f;
    // The band behind it: how high, how much wider than the words, and how dark.
    const float BandHigh = 190f, BandWider = 1.4f, BandDark = 0.75f;
```
OLD
```
    Image box;
```
NEW
```
    Image box, band;
```
OLD
```
        number = Paper.Write(page, "", 44, new Vector2(0f, 150f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, Bone);
```
NEW
```
        band = Paper.Block("Band", page, new Vector2(0f, 203f), Vector2.zero, Color.clear);
        band.sprite = Soft();
        number = Paper.Write(page, "", 44, new Vector2(0f, 236f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, Bone);
```
OLD
```
        below = Paper.Write(page, "", 22, new Vector2(0f, 88f), new Vector2(Widest, 60f), TextAnchor.MiddleCenter, Bone);
    }
```
NEW
```
        below = Paper.Write(page, "", 22, new Vector2(0f, 174f), new Vector2(Widest, 60f), TextAnchor.MiddleCenter, Bone);
    }

    // Even in the middle, and without an edge.
    static Sprite Soft()
    {
        const int Size = 64;
        var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float Edge(int at) => Mathf.SmoothStep(0f, 1f, Mathf.Min(at + 0.5f, Size - at - 0.5f) / (Size * 0.2f));
        var pixels = new Color32[Size * Size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, (byte)(255f * Edge(i % Size) * Edge(i / Size)));
        picture.SetPixels32(pixels);
        picture.Apply(false, true);
        return Sprite.Create(picture, new Rect(0f, 0f, Size, Size), Vector2.one / 2f);
    }
```
OLD
```
        // Not during the film of his change.
        if (!Passage.IsShut && !state.IsDue && !Night.Now.IsTurning) sinceNumber += Time.deltaTime;
        number.enabled = below.enabled = sinceNumber < NumberTime;
        number.color = below.color = new Color(Bone.r, Bone.g, Bone.b, Mathf.Clamp01(Mathf.Min(sinceNumber, NumberTime - sinceNumber) / Fading));
```
NEW
```
        // It waits for the film of his change, for the scare, and as long as he leans over you.
        bool isFree = !Passage.IsShut && !state.IsDue && !Night.Now.IsTurning && !Hunter.Now.Look.IsScaring && !NightEyes.HasHim;
        if (isFree) sinceNumber += Time.deltaTime;
        number.enabled = below.enabled = band.enabled = isFree && sinceNumber < NumberTime;
        if (!number.enabled) return;
        float seen = Mathf.Clamp01(Mathf.Min(sinceNumber, NumberTime - sinceNumber) / Fading);
        number.color = below.color = new Color(Bone.r, Bone.g, Bone.b, seen);
        band.color = new Color(0f, 0f, 0f, BandDark * seen);
        band.rectTransform.sizeDelta = new Vector2(BandWider * Mathf.Max(number.preferredWidth, Mathf.Min(Widest, below.preferredWidth)), BandHigh);
```

## 3. While somebody is at a lock the door says so

Assets/Scripts/Night/RoomLock.cs
OLD
```
        House.Now.DoorOf(Room, Port).Waits = now < 0 ? "" : Why(Locks.All[now]);
```
NEW
```
        House.Now.DoorOf(Room, Port).Waits = now < 0 ? "" : IsBusy ? "It is giving way" : Why(Locks.All[now]);
```

## 4. A little moon on the front door for whoever stands near, with the lamp of the bang

Assets/Scripts/Night/GreatDoor.cs
OLD
```
    static readonly Vector3 MoonAt = new Vector3(0f, 2.6f, -1.6f);
```
NEW
```
    static readonly Vector3 MoonAt = new Vector3(0f, 2.6f, -1.6f);
    // Before the bang, inside and above it: from how far it begins and where it is whole, in metres.
    static readonly Vector3 GlowAt = new Vector3(0f, 3.2f, 1.4f);
    const float GlowFrom = 8f, GlowWhole = 4f, GlowRange = 7f, GlowBright = 6f;
```
OLD
```
    Transform[] pieces;
```
NEW
```
    (Color color, float range, Vector3 at) flash;
    Transform[] pieces;
```
OLD
```
        Now = this;
        pieces = new Transform[Ties.childCount];
```
NEW
```
        Now = this;
        flash = (Flash.color, Flash.range, Flash.transform.localPosition);
        pieces = new Transform[Ties.childCount];
```
OLD
```
        (flown, sinceBang) = (0f, 0f);
```
NEW
```
        (flown, sinceBang) = (0f, 0f);
        (Flash.color, Flash.range, Flash.transform.localPosition) = flash;
```
OLD
```
        Flash.enabled = flown < 0.5f || isMoon;
```
NEW
```
        float glow = State.IsOpen || House.Now.Here != NightRing.Hall ? 0f : Mathf.InverseLerp(GlowFrom, GlowWhole, Vector3.Distance(Crew.Now.Mine.transform.position, transform.position));
        Flash.enabled = flown < 0.5f || isMoon || glow > 0f;
        if (glow > 0f) (Flash.color, Flash.range, Flash.intensity, Flash.transform.localPosition) = (Moon, GlowRange, GlowBright * glow, GlowAt);
```

## 5. Whoever comes in later does not hear the last line of Gerald again

Assets/Scripts/Night/Shop.cs
OLD
```
    void Speak()
    {
```
NEW
```
    // Whoever comes in later does not hear what is over.
    protected override void Heard(ShopState before)
    {
        if (before == null) (saidBefore, pokesBefore) = (State.Said, State.Pokes);
    }

    void Speak()
    {
```

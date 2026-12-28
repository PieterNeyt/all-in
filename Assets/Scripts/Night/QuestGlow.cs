using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// While focus is held in the night: everything of an open task in this room glows cool blue, also behind furniture, and so do a part of the bomb that lies here
// and, for whoever carries one, the bomb. A small sign above each says the same without a colour. After LootGlow, which knows how strong.
[DefaultExecutionOrder(45)]
public class QuestGlow : MonoBehaviour
{
    const float LookEvery = 0.25f, Power = 1.5f, Behind = 0.6f, SignSize = 24f, SignHigh = 20f, Apart = 46f, Edge = 30f;
    const int Queue = 3903, Signs = 10;
    static readonly Color Cool = new Color(0.22f, 0.56f, 1f);
    public static readonly Color Sky = new Color32(120, 190, 255, 255);

    class Thing
    {
        public Handle Handle;
        public Focus.Part[] Parts;
        public Bounds Box;
    }

    readonly List<Thing> all = new List<Thing>(), lit = new List<Thing>();
    readonly List<Vector2> placed = new List<Vector2>();
    readonly Sign[] signs = new Sign[Signs];
    Material seen, hidden;
    CanvasGroup page;
    Room room;
    float untilLook;

    void Start()
    {
        (seen, hidden) = (LootGlow.Glow(Cool, Power, 0f, CompareFunction.LessEqual, Queue), LootGlow.Glow(Cool, Power * Behind, 0f, CompareFunction.Greater, Queue + 1));
        Canvas canvas = Paper.Screen("Quest signs", Hud.Order - 1);
        canvas.transform.SetParent(transform, false);
        page = canvas.gameObject.AddComponent<CanvasGroup>();
        page.blocksRaycasts = false;
        for (int i = 0; i < Signs; i++) signs[i] = Sign.Add(canvas.transform, SignKind.Diamond, Vector2.zero, SignSize, Sky);
    }

    void OnDestroy()
    {
        Destroy(seen);
        Destroy(hidden);
    }

    void LateUpdate()
    {
        page.alpha = LootGlow.Strength;
        if (LootGlow.Strength == 0f)
        {
            (room, untilLook) = (null, 0f);
            return;
        }
        Room here = House.Now.Rooms[House.Now.Here];
        if (here != room) Find(here);
        if ((untilLook -= Time.unscaledDeltaTime) <= 0f)
        {
            untilLook = LookEvery;
            lit.Clear();
            lit.AddRange(all.Where(t => t.Handle.isActiveAndEnabled && t.Handle.Owner is ITonight { IsOpen: true } && t.Handle.Prompt != ""));
        }
        Camera view = Crew.Now.View;
        placed.Clear();
        foreach (Thing thing in lit)
        {
            foreach (Focus.Part part in thing.Parts) Draw(part, view);
            Mark(thing.Handle.TryGetComponent(out Collider solid) ? solid.bounds : thing.Box, view);
        }
        foreach (BagThing part in Bags.Now.State.Things)
        {
            if (part.What is not (Good.BombPart or Good.Proof) || part.IsCarried || part.At.Room != House.Now.Here || Bags.Now.ThingOf(part.Id) is not LootThing lies) continue;
            lies.Glow(seen, view);
            lies.Glow(hidden, view);
            Mark(lies.Box, view);
        }
        if (House.Now.Here == NightRing.Hall && NightPorter.Now.IsWanted) Mark(NightPorter.Now.Desk.bounds, view);
        if (House.Now.Here == Night.Now.Bedroom && Bags.Now.Held(Crew.Now.Me) == Good.BombPart) ShowBomb(view);
        for (int i = 0; i < Signs; i++) signs[i].enabled = i < placed.Count;
    }

    // The solid of a handle is often empty air around what is touched.
    void Find(Room here)
    {
        (room, untilLook) = (here, 0f);
        all.Clear();
        Handle[] handles = here.GetComponentsInChildren<Handle>(true).Where(h => h.Owner is ITonight { IsOpen: true }).ToArray();
        if (handles.Length == 0) return;
        Focus.Part[] around = Focus.PartsIn(here.GetComponentsInChildren<MeshRenderer>());
        Bounds[] boxes = Array.ConvertAll(around, p => p.Look.bounds);
        foreach (Handle handle in handles)
        {
            Focus.Part[] own = Focus.PartsIn(handle.GetComponentsInChildren<MeshRenderer>());
            bool hasSolid = handle.TryGetComponent(out Collider solid);
            Bounds box = hasSolid ? solid.bounds : new Bounds(handle.transform.position, Vector3.one * 0.2f);
            if (own.Length == 0) own = Array.ConvertAll(FocusRules.PartsOf(box, boxes), i => around[i]);
            all.Add(new Thing { Handle = handle, Parts = own, Box = box });
        }
    }

    void Draw(Focus.Part part, Camera view)
    {
        Focus.Draw(part, seen, view);
        Focus.Draw(part, hidden, view);
    }

    void ShowBomb(Camera view)
    {
        BombLook bomb = Chores.Now.Bomb.Look;
        foreach (Focus.Part part in Focus.PartsIn(bomb.Bomb.GetComponentsInChildren<MeshRenderer>())) Draw(part, view);
        Mark(bomb.Solid.bounds, view);
    }

    // Above it. Of many close together only one has a sign.
    void Mark(Bounds box, Camera view)
    {
        Vector3 at = view.WorldToViewportPoint(StrangeHall.Seen(new Vector3(box.center.x, box.max.y, box.center.z)));
        if (at.z <= 0f || placed.Count == Signs) return;
        float wide = HudRules.High * view.aspect / 2f - Edge, high = HudRules.High / 2f - Edge;
        var place = new Vector2((at.x - 0.5f) * HudRules.High * view.aspect, (at.y - 0.5f) * HudRules.High + SignHigh);
        if (Mathf.Abs(place.x) > wide || Mathf.Abs(place.y) > high || placed.Exists(p => (p - place).sqrMagnitude < Apart * Apart)) return;
        signs[placed.Count].rectTransform.anchoredPosition = place;
        placed.Add(place);
    }
}

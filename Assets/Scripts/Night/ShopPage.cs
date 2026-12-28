using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The shop of Gerald as a sheet of paper. Nothing stands still behind it: whoever reads can be caught, and then it shuts.
public class ShopPage : Sheet
{
    // Fits beside the money on a screen of 4 by 3. Up is so far that what he says can be read below it.
    const float Wide = 940f, High = 556f, Up = 50f;
    const float RowWide = 326f, RowHigh = 67f, FirstRow = 158f, TileWide = 72f, TileHigh = 57f, FirstTile = 143f, SellAt = 339f;
    const int Rows = 6, Across = 3, Down = 5;
    static readonly Color Pale = new Color32(122, 106, 96, 120), Dim = new Color(1f, 1f, 1f, 0.35f);

    static ShopPage now;
    public static bool IsOpen => now != null;

    class Row
    {
        public Ware Ware;
        public RawImage Picture;
        public Text Name, Price, About, Buy;
    }

    // One kind of loot; a click sells one of them.
    class Tile
    {
        public PaperButton Line;
        public RawImage Picture;
        public Text Worth, Count;
        public string Name;
        public int Id;
    }

    readonly List<Row> rows = new List<Row>();
    readonly List<Tile> tiles = new List<Tile>();
    RectTransform card;
    Text money, door, marked, all;
    int seen = -1;
    GameObject lastMarked;

    static Player Mine => Crew.Now.Mine;
    static bool Takes(BagThing thing) => TradeRules.Takes(thing, Crew.Now.Me, Night.Now.Bedroom);

    public static void Open() => now = Open<ShopPage>("Shop of Gerald", () => { });

    protected override void Write()
    {
        card = Paper.Card(Paper.Block("Middle", transform, Vector2.up * Up, Vector2.zero, Color.clear).transform, new Vector2(Wide, High), "GERALD");
        Paper.Write(card, "YOUR MONEY", 15, new Vector2(SellAt, 252f), new Vector2(200f, 24f), TextAnchor.MiddleRight, Paper.Faded);
        money = Paper.Write(card, "", 30, new Vector2(SellAt, 226f), new Vector2(200f, 40f), TextAnchor.MiddleRight, Paper.Red);
        Ware[] wares = Shop.Now.Wares.OrderBy(w => Goods.Of(w.Good).Coins).ToArray();
        for (int i = 0; i < wares.Length; i++) rows.Add(NewRow(wares[i], new Vector2(i / Rows == 0 ? -287f : 47f, FirstRow - i % Rows * RowHigh)));
        Paper.Block("Between", card, new Vector2(222f, -4f), new Vector2(2f, 380f), Paper.Edge);
        Paper.Write(card, "HE BUYS YOUR LOOT", 17, new Vector2(SellAt, 183f), new Vector2(230f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
        for (int i = 0; i < Across * Down; i++) tiles.Add(NewTile(new Vector2(SellAt + (i % Across - 1) * TileWide, FirstTile - i / Across * TileHigh)));
        marked = Paper.Write(card, "", 16, new Vector2(SellAt, -127f), new Vector2(230f, 24f), TextAnchor.MiddleCenter, Paper.Ink);
        all = Button("", new Vector2(SellAt, -164f), new Vector2(214f, 40f), Shop.Now.SellAll);
        door = Paper.Write(card, "", 18, new Vector2(-120f, -238f), new Vector2(620f, 30f), TextAnchor.MiddleLeft, Paper.Red);
        Button("DONE", new Vector2(SellAt, -238f), new Vector2(120f, 38f), Close);
        rows[0].Buy.GetComponentInParent<PaperButton>().Select();
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
        Mixer.Here.Play("Paper rustles", Mine.Eye.position, 0.5f);
    }

    Text Button(string words, Vector2 place, Vector2 size, Action use)
    {
        Paper.Block("Rim", card, place, size, Paper.Edge);
        Paper.Block("Inside", card, place, size - Vector2.one * 3f, Paper.Sheet);
        Text text = Paper.Button(card, words, place, size, use).GetComponentInChildren<Text>();
        text.fontSize = 20;
        return text;
    }

    RawImage Picture(Transform parent, Vector2 place, float size)
    {
        var picture = new GameObject("Picture").AddComponent<RawImage>();
        picture.rectTransform.SetParent(parent, false);
        (picture.rectTransform.anchoredPosition, picture.rectTransform.sizeDelta) = (place, Vector2.one * size);
        (picture.texture, picture.raycastTarget) = (Shop.Now.Pictures, false);
        return picture;
    }

    Row NewRow(Ware ware, Vector2 at)
    {
        float left = -RowWide / 2f;
        Goods goods = Goods.Of(ware.Good);
        RawImage picture = Picture(card, at + new Vector2(left + 38f, 0f), 74f);
        picture.uvRect = Shop.PictureOf(ware.Good);
        return new Row
        {
            Ware = ware, Picture = picture,
            Name = Paper.Write(card, goods.Name, 20, at + new Vector2(left + 158f, 25f), new Vector2(156f, 26f), TextAnchor.MiddleLeft, Paper.Ink),
            Price = Paper.Write(card, Purse.Coins(goods.Coins), 18, at + new Vector2(left + 270f, 25f), new Vector2(100f, 26f), TextAnchor.MiddleRight, Paper.Red),
            About = Paper.Write(card, "", 15, at + new Vector2(left + 158f, -12f), new Vector2(156f, 50f), TextAnchor.UpperLeft, Paper.Ink),
            Buy = Button("BUY", at + new Vector2(left + 282f, -10f), new Vector2(76f, 34f), () => Shop.Now.Buy(ware.Good)),
        };
    }

    Tile NewTile(Vector2 at)
    {
        var tile = new Tile { Line = Paper.Line<PaperButton>(card, at, new Vector2(TileWide - 2f, TileHigh - 2f)) };
        tile.Line.Used = () => Shop.Now.Sell(tile.Id);
        tile.Picture = Picture(tile.Line.transform, new Vector2(-8f, 0f), 52f);
        tile.Count = Paper.Write(tile.Line.transform, "", 14, new Vector2(18f, 16f), new Vector2(34f, 20f), TextAnchor.MiddleRight, Paper.Faded);
        tile.Worth = Paper.Write(tile.Line.transform, "", 18, new Vector2(18f, -15f), new Vector2(34f, 22f), TextAnchor.MiddleRight, Paper.Red);
        return tile;
    }

    static bool IsOver => Passage.IsShut || GreatDoor.IsEnd || Night.Now.IsTurning || Night.Now.State.Phase == NightPhase.Stare || Hunter.Now.HoldsMe || !Night.Now.IsLoose(Crew.Now.Me) || House.Now.Here != Night.Now.Bedroom || !Shop.Now.IsHere;

    void Update()
    {
        if (IsOver || Press.Back)
        {
            Close();
            return;
        }
        // Others give the keyboard back behind the paper. The body still falls and is pushed by a door.
        Mine.HasControl = false;
        Mine.Move(Vector2.zero, false, Mine.Crouched > 0.5f, Time.deltaTime);
        int now = Look();
        if (now != seen) Fill();
        seen = now;
        GameObject mark = EventSystem.current.currentSelectedGameObject;
        if (mark != lastMarked) Tell(mark);
        // He looks at it with you.
        foreach (Row row in rows) if (mark != null && row.Buy.transform.IsChildOf(mark.transform)) Shop.Now.Gerald.LooksAt(row.Ware.transform.position);
    }

    // At the end of the frame, so that the key that shuts this does nothing else.
    void OnDestroy()
    {
        now = null;
        if (Crew.Now == null || Hunter.Now == null) return;
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
        if (!Hunter.Now.HoldsMe && !GreatDoor.IsEnd && Night.Now.State.Phase != NightPhase.Stare) Mine.HasControl = true;
    }

    // Another number when something on the page has to change.
    int Look()
    {
        unchecked
        {
            int look = Night.Now.State.Money * 2 + (Shop.Now.IsTrading ? 1 : 0);
            foreach (Row row in rows) look = look * 3 + (Shop.Now.IsSold(row.Ware) ? 2 : Shop.Now.IsWaiting(row.Ware) ? 1 : 0) + Shop.PriceOf(row.Ware.Good) + (Shop.Now.IsKeptBack(row.Ware.Good) ? 5 + GeraldGrowth.Count(Shop.Now.State.Parts) : 0);
            foreach (BagThing thing in Bags.Now.State.Things) if (Takes(thing)) look = look * 31 + thing.Id * 64 + thing.Extra;
            return look & int.MaxValue;
        }
    }

    void Fill()
    {
        int coins = Night.Now.State.Money;
        bool isTrading = Shop.Now.IsTrading;
        money.text = Purse.Coins(coins);
        door.text = isTrading ? "" : "The door is open. Shut it, then he trades.";
        foreach (Row row in rows)
        {
            bool isSold = Shop.Now.IsSold(row.Ware), isWaiting = Shop.Now.IsWaiting(row.Ware), isKept = Shop.Now.IsKeptBack(row.Ware.Good), can = isTrading && !isSold && !isWaiting && !isKept && coins >= Shop.PriceOf(row.Ware.Good);
            row.Price.text = Purse.Coins(Shop.PriceOf(row.Ware.Good));
            row.About.text = isSold ? "That door is open already." : isWaiting ? "One still lies on his plank. Take it first." : isKept ? GeraldGrowth.Count(Shop.Now.State.Parts) < 2 ? "Not with these hands. Look at them shake." : "Not yet." : TradeRules.About(row.Ware.Good);
            row.Name.color = row.About.color = row.Buy.color = can ? Paper.Ink : Pale;
            row.Price.color = can ? Paper.Red : Pale;
            row.Picture.color = can ? Color.white : Dim;
        }
        FillLoot(isTrading);
        lastMarked = null;
    }

    void FillLoot(bool isTrading)
    {
        BagThing[] mine = Bags.Now.State.Things.Where(Takes).ToArray();
        // The dearest first.
        BagThing[][] kinds = mine.GroupBy(t => (t.What, BagRules.WorthOf(t))).OrderByDescending(g => g.Key.Item2).ThenBy(g => g.Key.What).Select(g => g.ToArray()).ToArray();
        GameObject mark = EventSystem.current.currentSelectedGameObject;
        for (int i = 0; i < tiles.Count; i++)
        {
            Tile tile = tiles[i];
            bool isUsed = i < kinds.Length;
            tile.Line.gameObject.SetActive(isUsed);
            if (!isUsed) continue;
            BagThing one = kinds[i][0];
            (tile.Id, tile.Name) = (one.Id, Goods.Of(one.What).Name);
            tile.Picture.uvRect = Shop.PictureOf(one.What);
            tile.Picture.color = isTrading ? Color.white : Dim;
            tile.Worth.text = "" + BagRules.WorthOf(one);
            tile.Worth.color = isTrading ? Paper.Red : Pale;
            tile.Count.text = kinds[i].Length == 1 ? "" : "x" + kinds[i].Length;
        }
        all.text = mine.Length == 0 ? "NOTHING TO SELL" : $"SELL ALL: {mine.Sum(BagRules.WorthOf)}";
        all.color = isTrading && mine.Length > 0 ? Paper.Ink : Pale;
        // The keyboard and the gamepad need a line to go on from.
        if (mark != null && !mark.activeSelf) (kinds.Length > 0 ? tiles[Mathf.Min(kinds.Length, tiles.Count) - 1].Line : all.GetComponentInParent<PaperButton>()).Select();
    }

    void Tell(GameObject mark)
    {
        lastMarked = mark;
        Tile tile = tiles.Find(t => t.Line.gameObject == mark);
        marked.text = tile == null ? "" : "Sell: " + tile.Name;
    }
}

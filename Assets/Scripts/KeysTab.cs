using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Two keys and a button of the gamepad for everything you can do. Choose a cap, then press what it has to be.
public class KeysTab : MonoBehaviour
{
    const float Highest = 32f, CellWide = 134f, Under = -228f;

    readonly List<KeyCell> cells = new List<KeyCell>();
    Text note;
    KeyCell asked;
    // A mouse button that is chosen presses nothing on the page.
    GameObject glass;
    bool isNew;

    public static void Write(Transform sheet, Do first, Do last, float top)
    {
        var tab = sheet.gameObject.AddComponent<KeysTab>();
        var rows = new List<Do>();
        for (Do what = first; what <= last; what++) if (Keys.IsUsed(what)) rows.Add(what);
        // Down to the note.
        float rowHigh = Mathf.Min(Highest, (top - 14f - Under - 24f) / rows.Count);
        for (int slot = 0; slot < Keys.Slots; slot++) Paper.Write(sheet, new[] { "key", "or", "gamepad" }[slot], 16, new Vector2(X(slot), top + 14f), new Vector2(CellWide, 24f), TextAnchor.MiddleCenter, Paper.Faded);
        foreach (Do what in rows)
        {
            float high = top - 14f - rows.IndexOf(what) * rowHigh;
            Paper.Write(sheet, Keys.NameOf(what), Mathf.RoundToInt(rowHigh * 0.66f), new Vector2(-205f, high), new Vector2(230f, rowHigh), TextAnchor.MiddleLeft, Paper.Ink);
            for (int slot = 0; slot < Keys.Slots; slot++)
            {
                if (what <= Do.Right && slot == Keys.Pad)
                {
                    Paper.Write(sheet, "Left stick", 18, new Vector2(X(slot), high), new Vector2(CellWide, rowHigh), TextAnchor.MiddleCenter, Paper.Faded);
                    continue;
                }
                KeyCell cell = Paper.Line<KeyCell>(sheet, new Vector2(X(slot), high), new Vector2(CellWide, rowHigh - 3f));
                cell.Fill(tab, what, slot);
                tab.cells.Add(cell);
            }
        }
        tab.note = Paper.Write(sheet, "", 16, new Vector2(-90f, Under), new Vector2(440f, 48f), TextAnchor.MiddleLeft, Paper.Faded);
        Paper.Button(sheet, "AS IT WAS", new Vector2(225f, Under), new Vector2(160f, 34f), tab.Reset).GetComponentInChildren<Text>().fontSize = 19;
        Image glass = Paper.Block("Glass", sheet, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
        glass.raycastTarget = true;
        tab.glass = glass.gameObject;
        tab.glass.SetActive(false);
        tab.cells[0].Select();
        tab.Show();
    }

    static float X(int slot) => -25f + slot * (CellWide + 6f);

    void Reset()
    {
        Keys.Reset();
        Show();
    }

    public void Ask(KeyCell cell)
    {
        if (cell.Slot == Keys.Pad && !Keys.HasPad)
        {
            Tell("There is no gamepad here now.", Paper.Red);
            return;
        }
        (asked, isNew, Keys.IsChoosing) = (cell, true, true);
        EventSystem.current.sendNavigationEvents = false;
        cell.Show("...", false);
        Tell($"{Keys.NameOf(cell.What)}: press the new one.\nEscape: never mind.  Backspace: none.", Paper.Ink);
    }

    void Update()
    {
        glass.SetActive(Keys.IsChoosing);
        if (asked == null)
        {
            // Only now: the chosen key would otherwise also walk over the page.
            if (!Keys.IsChoosing) EventSystem.current.sendNavigationEvents = true;
            return;
        }
        // The press that chose the cap is still going on.
        if (isNew)
        {
            isNew = false;
            return;
        }
        string pressed = Keys.WantsNone ? "" : Keys.Pressed(asked.Slot == Keys.Pad);
        if (pressed == null && !Keys.ChangedMind) return;
        if (!Keys.ChangedMind) Keys.Choose(asked.What, asked.Slot, pressed);
        (asked, Keys.IsChoosing) = (null, false);
        Show();
    }

    void OnDisable()
    {
        Keys.IsChoosing = false;
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
    }

    // Caps in red do two things at once.
    void Show()
    {
        KeyCell first = null;
        foreach (KeyCell cell in cells)
        {
            bool isDouble = Keys.Conflict(cell.What, cell.Slot) != null;
            cell.Show(Keys.Cap(cell.What, cell.Slot), isDouble);
            if (isDouble && first == null) first = cell;
        }
        if (first == null) Tell("Choose a key to change it.", Paper.Faded);
        else Tell($"{Keys.Cap(first.What, first.Slot)} does two things:\n{Keys.NameOf(first.What)}, and {Keys.Conflict(first.What, first.Slot)}.", Paper.Red);
    }

    void Tell(string words, Color color) => (note.text, note.color) = (words, color);
}

public class KeyCell : PaperLine, IPointerClickHandler, ISubmitHandler
{
    public Do What { get; private set; }
    public int Slot { get; private set; }

    KeysTab tab;
    Text words;

    public void Fill(KeysTab on, Do what, int slot)
    {
        (tab, What, Slot) = (on, what, slot);
        Vector2 size = ((RectTransform)transform).sizeDelta - new Vector2(8f, 5f);
        Paper.Block("Rim", transform, Vector2.zero, size, Paper.Edge);
        Paper.Block("Cap", transform, Vector2.zero, size - Vector2.one * 3f, Color.white);
        words = Paper.Write(transform, "", 18, Vector2.zero, size - new Vector2(6f, 0f), TextAnchor.MiddleCenter, Paper.Ink);
        (words.resizeTextForBestFit, words.resizeTextMinSize, words.resizeTextMaxSize) = (true, 10, 18);
    }

    public void Show(string name, bool isDouble) => (words.text, words.color) = (isDouble ? $"! {name} !" : name, isDouble ? Paper.Red : Paper.Ink);

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && !Keys.IsChoosing) tab.Ask(this);
    }

    public void OnSubmit(BaseEventData data)
    {
        if (!Keys.IsChoosing) tab.Ask(this);
    }
}

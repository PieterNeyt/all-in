using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// F1: everything in Tune, in tabs. Shut it does nothing: no Update, no canvas.
[DefaultExecutionOrder(1000)]
public class DevMenu : MonoBehaviour
{
    const float Wide = 480f, High = 700f, Left = 92f, Top = 46f, Foot = 40f, RowHigh = 25f;
    // More rows than this in one tab: the groups start folded.
    const int Many = 14;
    static readonly string[] Order = { "Player", "Light", "Friends", "Host", "Time", "Rooms", "Network", "Look" };

    class Row
    {
        public Tune.Entry Entry;
        public GameObject Mark, Reset;
        public Action<string> Show;
        public Func<bool> IsTyping = () => false;
        public string Shown;
    }

    static DevMenu me;
    public static bool IsOpen => me != null && me.enabled;

    readonly List<Row> rows = new List<Row>();
    readonly Dictionary<string, bool> unfolded = new Dictionary<string, bool>();
    InputAction key;
    GameObject paper, events;
    RectTransform tabs, sheet;
    ScrollRect scroll;
    InputField search;
    Text count, resetHere, resetAll;
    // The rows of this tab, or what was found.
    List<Tune.Entry> here = new List<Tune.Entry>();
    string tab = "Player";
    int version;
    float untilLook, untilSave, sureUntil;
    CursorLockMode cursorWas;
    bool wasVisible;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Load() => Tune.Load(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tuning", "tuning.json")));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        // A file that cannot be read has said so already, and must not be written over.
        if (!Tune.IsLoaded) return;
        var menu = new GameObject("Dev menu", typeof(DevMenu), typeof(DevTools));
        DontDestroyOnLoad(menu);
    }
#endif

    void Awake()
    {
        me = this;
        enabled = false;
        key = new InputAction("Dev menu", binding: "<Keyboard>/f1");
        key.performed += Turn;
        key.Enable();
        Application.quitting += End;
    }

    void OnDestroy()
    {
        key.Dispose();
        Application.quitting -= End;
    }

    void End()
    {
        Tune.Save();
        Tune.PutBack();
    }

    void Turn(InputAction.CallbackContext _)
    {
        if (enabled) Close();
        else Open();
    }

    void Open()
    {
        if (paper == null) Draw();
        paper.SetActive(true);
        // A scene with its own menu has one already.
        if (EventSystem.current == null)
        {
            if (events == null)
            {
                events = new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            events.SetActive(true);
        }
        (cursorWas, wasVisible) = (Cursor.lockState, Cursor.visible);
        enabled = true;
        GetComponent<DevTools>().Scan();
        DevHold.Refresh();
        Fill();
    }

    void Close()
    {
        Tune.Save();
        enabled = false;
        paper.SetActive(false);
        if (events != null) events.SetActive(false);
        (Cursor.lockState, Cursor.visible) = (cursorWas, wasVisible);
        DevHold.Refresh();
    }

    public static void Hide(bool isHidden)
    {
        if (me.paper != null) me.paper.GetComponent<Canvas>().enabled = !isHidden;
    }

    // After everybody else who wants something of the cursor.
    void LateUpdate()
    {
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
        Tune.Clean();
        if (version != Tune.Version) Fill();
        untilLook -= Time.unscaledDeltaTime;
        if (untilLook < 0f) Look();
        untilSave = Tune.IsDirty ? untilSave - Time.unscaledDeltaTime : 1f;
        if (untilSave < 0f) Tune.Save();
    }

    void Look()
    {
        untilLook = 0.1f;
        foreach (Row row in rows)
        {
            if (row.Mark != null && row.Mark.activeSelf != row.Entry.IsChanged)
            {
                row.Mark.SetActive(row.Entry.IsChanged);
                row.Reset.SetActive(row.Entry.IsChanged);
            }
            if (row.IsTyping()) continue;
            string now = row.Entry.Get();
            if (now == row.Shown) continue;
            row.Shown = now;
            row.Show(now);
        }
        count.text = Tune.Changed == 0 ? "" : $"{Tune.Changed} changed";
        resetAll.text = Time.unscaledTime < sureUntil ? "Really all?" : "Reset all";
    }

    void Change(Tune.Entry entry, string value)
    {
        Tune.Change(entry, value);
        Look();
    }

    void Draw()
    {
        Canvas canvas = DevPaper.Canvas("Menu", transform, 30000);
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        paper = canvas.gameObject;
        Image back = DevPaper.Box(canvas.transform, 0f, 0f, Wide, High, DevPaper.Back);
        back.rectTransform.anchorMin = back.rectTransform.anchorMax = back.rectTransform.pivot = Vector2.one;
        back.rectTransform.anchoredPosition = new Vector2(-10f, -10f);
        Transform on = back.transform;
        search = DevPaper.Field(on, Left, 10f, 270f, 26f, "Search everything");
        search.onValueChanged.AddListener(_ => Fill(true));
        DevPaper.Write(on, 12f, 10f, 80f, 26f, "Dev menu", DevPaper.Gold);
        DevPaper.Write(on, Wide - 100f, 10f, 88f, 26f, "F1 closes", DevPaper.Soft, TextAnchor.MiddleRight);

        tabs = DevPaper.Box(on, 0f, Top, Left - 6f, High - Top - Foot, Color.clear).rectTransform;
        Image window = DevPaper.Box(on, Left, Top, Wide - Left - 14f, High - Top - Foot, Color.clear);
        window.raycastTarget = true;
        window.gameObject.AddComponent<RectMask2D>();
        sheet = DevPaper.Box(window.transform, 0f, 0f, Wide - Left - 14f, 100f, Color.clear).rectTransform;
        scroll = window.gameObject.AddComponent<ScrollRect>();
        (scroll.content, scroll.viewport, scroll.horizontal, scroll.movementType, scroll.scrollSensitivity) = (sheet, window.rectTransform, false, ScrollRect.MovementType.Clamped, 30f);
        Image rail = DevPaper.Box(on, Wide - 10f, Top, 5f, High - Top - Foot, DevPaper.Line);
        rail.raycastTarget = true;
        var bar = rail.gameObject.AddComponent<Scrollbar>();
        Image grip = DevPaper.Box(rail.transform, 0f, 0f, 0f, 0f, DevPaper.Soft);
        grip.raycastTarget = true;
        (grip.rectTransform.offsetMin, grip.rectTransform.offsetMax) = (Vector2.zero, Vector2.zero);
        (bar.handleRect, bar.targetGraphic, bar.direction) = (grip.rectTransform, grip, Scrollbar.Direction.BottomToTop);
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        float y = High - Foot + 8f;
        count = DevPaper.Write(on, 12f, y, 80f, 24f, "", DevPaper.Gold);
        DevPaper.Press(on, Left, y, 116f, 24f, "Copy changes", () => GUIUtility.systemCopyBuffer = Tune.Words());
        resetHere = DevPaper.Press(on, Left + 122f, y, 116f, 24f, "Reset this tab", () =>
        {
            foreach (Tune.Entry entry in here.Where(e => e.IsChanged).Reverse()) Tune.Reset(entry);
            Look();
        });
        resetAll = DevPaper.Press(on, Left + 244f, y, 116f, 24f, "Reset all", () =>
        {
            bool isSure = Time.unscaledTime < sureUntil;
            if (isSure) Tune.ResetAll();
            sureUntil = isSure ? 0f : Time.unscaledTime + 3f;
            Look();
        });
    }

    // Makes all rows again.
    void Fill(bool fromTop = false)
    {
        version = Tune.Version;
        Clear(tabs);
        Clear(sheet);
        rows.Clear();
        string[] names = Tune.Entries.Select(e => e.Tab).Distinct().OrderBy(t => Array.IndexOf(Order, t) is int i && i >= 0 ? i : 99).ToArray();
        if (!names.Contains(tab)) tab = names[0];
        string[] wanted = search.text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        bool isSearching = wanted.Length > 0;
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            bool isHere = name == tab && !isSearching;
            DevPaper.Press(tabs, 6f, i * 28f, Left - 14f, 26f, name, () =>
            {
                tab = name;
                search.SetTextWithoutNotify("");
                Fill(true);
            }, isHere ? DevPaper.Gold : DevPaper.Ink, isHere ? DevPaper.Line : Color.clear);
        }

        resetHere.text = isSearching ? "Reset found" : "Reset this tab";
        here = Tune.Entries.Where(e => isSearching ? wanted.All(w => e.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) : e.Tab == tab).ToList();
        float y = 0f;
        foreach (var group in here.GroupBy(e => isSearching ? $"{e.Tab}  {e.Group}" : e.Group).OrderBy(g => g.Key == "" ? 0 : 1))
        {
            bool isUnfolded = true;
            if (group.Key != "")
            {
                string name = $"{tab}/{group.Key}";
                if (!isSearching && !unfolded.TryGetValue(name, out isUnfolded)) isUnfolded = here.Count <= Many;
                bool willUnfold = !isUnfolded;
                int changed = group.Count(e => e.IsChanged);
                Text title = DevPaper.Press(sheet, 0f, y + 4f, sheet.sizeDelta.x - 4f, 22f, $"{(isUnfolded ? "-" : "+")}  {group.Key}{(changed > 0 && !isUnfolded ? $"   {changed} changed" : "")}", () =>
                {
                    if (isSearching) return;
                    unfolded[name] = willUnfold;
                    Fill();
                }, DevPaper.Gold, DevPaper.Line);
                title.alignment = TextAnchor.MiddleLeft;
                y += 30f;
            }
            if (!isUnfolded) continue;
            foreach (Tune.Entry entry in group.Where(e => e.Kind != Tune.Kind.Button))
            {
                Add(entry, y);
                y += RowHigh;
            }
            // Buttons in two columns.
            int buttons = 0;
            foreach (Tune.Entry entry in group.Where(e => e.Kind == Tune.Kind.Button))
            {
                DevPaper.Press(sheet, 8f + buttons % 2 * 180f, y + buttons / 2 * 28f + 2f, 174f, 24f, entry.Label, () => entry.Press());
                buttons++;
            }
            y += (buttons + 1) / 2 * 28f + 4f;
        }
        if (here.Count == 0) DevPaper.Write(sheet, 8f, 0f, 340f, 26f, "Nothing with that name.", DevPaper.Soft);
        sheet.sizeDelta = new Vector2(sheet.sizeDelta.x, y + 10f);
        if (fromTop) sheet.anchoredPosition = Vector2.zero;
        Look();
    }

    static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            parent.GetChild(i).gameObject.SetActive(false);
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    void Add(Tune.Entry entry, float y)
    {
        var row = new Row { Entry = entry };
        rows.Add(row);
        DevPaper.Write(sheet, 8f, y, 148f, RowHigh, entry.Label, DevPaper.Ink);
        const float from = 160f;
        if (entry.Kind == Tune.Kind.Text)
        {
            Text words = DevPaper.Write(sheet, from, y, 208f, RowHigh, "", DevPaper.Ink);
            row.Show = t => words.text = t;
            return;
        }
        row.Mark = DevPaper.Box(sheet, 0f, y + 4f, 3f, RowHigh - 8f, DevPaper.Gold).gameObject;
        row.Reset = DevPaper.Press(sheet, 332f, y + 3f, 36f, RowHigh - 6f, "reset", () =>
        {
            Tune.Reset(entry);
            Look();
        }, DevPaper.Gold).transform.parent.gameObject;
        row.Mark.SetActive(false);
        row.Reset.SetActive(false);
        switch (entry.Kind)
        {
            case Tune.Kind.Slider: AddSlider(row, from, y); break;
            case Tune.Kind.Color: AddColor(row, from, y); break;
            case Tune.Kind.Toggle:
                Text state = DevPaper.Press(sheet, from, y + 2f, 46f, RowHigh - 4f, "", () => Change(entry, entry.Get() == "on" ? "off" : "on"));
                row.Show = t => (state.text, state.color) = (t, t == "on" ? DevPaper.Gold : DevPaper.Soft);
                break;
            case Tune.Kind.Choice:
                Text chosen = DevPaper.Write(sheet, from + 28f, y, 110f, RowHigh, "", DevPaper.Ink, TextAnchor.MiddleCenter);
                void Next(int step) => Change(entry, entry.Choices[(Array.IndexOf(entry.Choices, entry.Get()) + step + entry.Choices.Length) % entry.Choices.Length]);
                DevPaper.Press(sheet, from, y + 2f, 24f, RowHigh - 4f, "<", () => Next(-1));
                DevPaper.Press(sheet, from + 142f, y + 2f, 24f, RowHigh - 4f, ">", () => Next(1));
                row.Show = t => chosen.text = t;
                break;
        }
    }

    void AddSlider(Row row, float x, float y)
    {
        Tune.Entry entry = row.Entry;
        float step = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(entry.Max - entry.Min)) - 2f);
        Slider slider = DevPaper.Slide(sheet, x, y, 110f, RowHigh, entry.Min, entry.Max, v => Change(entry, Tune.Write(Mathf.Round(v / step) * step)));
        // Where the code has it.
        DevPaper.Box(slider.transform, Mathf.InverseLerp(entry.Min, entry.Max, Tune.Read(Tune.Default(entry))) * 110f - 1f, 5f, 2f, RowHigh - 10f, DevPaper.Soft).transform.SetAsFirstSibling();
        InputField number = DevPaper.Field(sheet, x + 118f, y + 2f, 50f, RowHigh - 4f, "");
        number.onEndEdit.AddListener(t =>
        {
            row.Shown = null;
            // A comma is a point on a Belgian keyboard.
            if (float.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && Tune.Write(v) != entry.Get()) Change(entry, Tune.Write(v));
        });
        row.IsTyping = () => number.isFocused;
        row.Show = t =>
        {
            slider.SetValueWithoutNotify(Tune.Read(t));
            number.SetTextWithoutNotify(t);
        };
    }

    // Hue, saturation and value. Grey has no hue, so they are remembered here.
    void AddColor(Row row, float x, float y)
    {
        Tune.Entry entry = row.Entry;
        var parts = new float[3];
        var slides = new Slider[3];
        string own = null;
        Image sample = DevPaper.Box(sheet, x, y + 4f, 16f, RowHigh - 8f, Color.white);
        for (int i = 0; i < 3; i++)
        {
            int part = i;
            slides[i] = DevPaper.Slide(sheet, x + 25f + i * 31f, y, 24f, RowHigh, 0f, 1f, v =>
            {
                parts[part] = v;
                own = Tune.Write(Color.HSVToRGB(parts[0], parts[1], parts[2]));
                Change(entry, own);
            });
        }
        InputField code = DevPaper.Field(sheet, x + 116f, y + 2f, 54f, RowHigh - 4f, "");
        code.textComponent.fontSize = 11;
        code.onEndEdit.AddListener(t =>
        {
            row.Shown = null;
            if (!t.StartsWith("#")) t = "#" + t;
            if (ColorUtility.TryParseHtmlString(t, out Color color) && Tune.Write(color) != entry.Get()) Change(entry, Tune.Write(color));
        });
        row.IsTyping = () => code.isFocused;
        row.Show = t =>
        {
            Color color = Tune.ReadColor(t);
            if (t != own) Color.RGBToHSV(color, out parts[0], out parts[1], out parts[2]);
            for (int i = 0; i < 3; i++) slides[i].SetValueWithoutNotify(parts[i]);
            sample.color = color;
            code.SetTextWithoutNotify(t);
        };
    }
}

// Boxes and letters. Places are from the left top corner of what they lie on.
public static class DevPaper
{
    public static readonly Color Back = new Color(0.055f, 0.05f, 0.06f, 0.95f), Line = new Color(0.17f, 0.155f, 0.165f), Ink = new Color(0.93f, 0.91f, 0.86f), Soft = new Color(0.62f, 0.59f, 0.56f), Gold = new Color(0.88f, 0.7f, 0.36f);

    public static Canvas Canvas(string name, Transform parent, int order)
    {
        var canvas = new GameObject(name).AddComponent<Canvas>();
        canvas.transform.SetParent(parent, false);
        (canvas.renderMode, canvas.sortingOrder) = (RenderMode.ScreenSpaceOverlay, order);
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        (scaler.uiScaleMode, scaler.referenceResolution, scaler.matchWidthOrHeight) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new Vector2(1280f, 720f), 1f);
        return canvas;
    }

    public static void Lay(RectTransform item, Transform parent, float x, float y, float wide, float high)
    {
        item.SetParent(parent, false);
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = new Vector2(x, -y);
        item.sizeDelta = new Vector2(wide, high);
    }

    public static Image Box(Transform parent, float x, float y, float wide, float high, Color color)
    {
        var box = new GameObject("Box").AddComponent<Image>();
        Lay(box.rectTransform, parent, x, y, wide, high);
        (box.color, box.raycastTarget) = (color, false);
        return box;
    }

    public static Text Write(Transform parent, float x, float y, float wide, float high, string words, Color color, TextAnchor side = TextAnchor.MiddleLeft)
    {
        var text = new GameObject("Words").AddComponent<Text>();
        Lay(text.rectTransform, parent, x, y, wide, high);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        (text.fontSize, text.color, text.alignment, text.text, text.raycastTarget, text.supportRichText) = (13, color, side, words, false, false);
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    public static Text Press(Transform parent, float x, float y, float wide, float high, string words, Action press, Color? ink = null, Color? back = null)
    {
        Image box = Box(parent, x, y, wide, high, back ?? Line);
        box.raycastTarget = true;
        var button = box.gameObject.AddComponent<Button>();
        (button.targetGraphic, button.navigation) = (box, new Navigation { mode = Navigation.Mode.None });
        button.onClick.AddListener(() => press());
        return Write(box.transform, 3f, 0f, wide - 6f, high, words, ink ?? Ink, TextAnchor.MiddleCenter);
    }

    public static InputField Field(Transform parent, float x, float y, float wide, float high, string hint)
    {
        Image box = Box(parent, x, y, wide, high, Line);
        box.raycastTarget = true;
        var field = box.gameObject.AddComponent<InputField>();
        field.textComponent = Write(box.transform, 5f, 0f, wide - 8f, high, "", Ink);
        field.placeholder = Write(box.transform, 5f, 0f, wide - 8f, high, hint, Soft);
        (field.targetGraphic, field.navigation, field.selectionColor) = (box, new Navigation { mode = Navigation.Mode.None }, new Color(0.88f, 0.7f, 0.36f, 0.4f));
        return field;
    }

    public static Slider Slide(Transform parent, float x, float y, float wide, float high, float min, float max, Action<float> change)
    {
        // The whole height can be grabbed, not only the thin line.
        Image area = Box(parent, x, y, wide, high, Color.clear);
        area.raycastTarget = true;
        Box(area.transform, 0f, high / 2f - 2f, wide, 4f, Line);
        Image grip = Box(area.transform, 0f, 0f, 0f, 0f, Ink);
        grip.raycastTarget = true;
        var slider = area.gameObject.AddComponent<Slider>();
        (slider.minValue, slider.maxValue) = (min, max);
        (slider.handleRect, slider.targetGraphic, slider.navigation) = (grip.rectTransform, grip, new Navigation { mode = Navigation.Mode.None });
        // The slider moves only the anchors.
        grip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        grip.rectTransform.sizeDelta = new Vector2(7f, -8f);
        grip.rectTransform.anchoredPosition = Vector2.zero;
        slider.onValueChanged.AddListener(v => change(v));
        return slider;
    }
}

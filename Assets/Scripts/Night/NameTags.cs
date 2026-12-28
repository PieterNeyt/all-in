using UnityEngine;
using UnityEngine.UI;

// The name above everybody else who plays, only when you could see their head. Whoever hides is not given away.
// After House, Bags and Hunter have put everybody in place.
[DefaultExecutionOrder(46)]
public class NameTags : MonoBehaviour
{
    const float LookEvery = 0.05f, Above = 0.46f, Below = 0.7f, HeadWide = 0.3f, Comes = 0.25f, Goes = 0.1f, Edge = 16f;
    // Metres: from here it gets smaller and softer, and here it is as small as it gets.
    const float Near = 4f, Far = 18f, SmallFar = 0.72f, BrightNear = 0.7f, BrightFar = 0.5f;

    class Tag
    {
        public Text Words;
        public Transform Head;
        public bool IsSeen;
        public float Shown;
    }

    readonly Tag[] tags = new Tag[Crew.Most];
    Canvas canvas;
    float untilLook;
    int next;

    void Start()
    {
        canvas = Paper.Screen("Names", Hud.Order - 2);
        canvas.transform.SetParent(transform, false);
        foreach (OwnBody own in FindObjectsByType<OwnBody>(FindObjectsInactive.Include))
        {
            int body = System.Array.IndexOf(Crew.Now.Bodies, own.Player);
            if (body == Crew.Now.Me) continue;
            Text words = Paper.Write(canvas.transform, "", 18, Vector2.zero, new Vector2(300f, 26f), TextAnchor.LowerCenter, Paper.Sheet);
            words.gameObject.AddComponent<NameRainbow>().enabled = false;
            words.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            words.rectTransform.pivot = new Vector2(0.5f, 0f);
            words.gameObject.SetActive(false);
            tags[body] = new Tag { Words = words, Head = own.Gait.Walker.Head };
        }
    }

    void LateUpdate()
    {
        // One of them at a time.
        if ((untilLook -= Time.unscaledDeltaTime) <= 0f)
        {
            untilLook = LookEvery;
            next = (next + 1) % tags.Length;
            if (tags[next] != null) tags[next].IsSeen = IsSeen(next, tags[next].Head.position);
        }
        for (int i = 0; i < tags.Length; i++) if (tags[i] != null) Show(i, tags[i]);
    }

    static bool MayShow(int body) => !Tripping.Now.IsOn && Crew.Now.Mine.HasControl && Crew.Now.IsPlaying(body) && Crew.Now.Bodies[body].gameObject.activeInHierarchy && !Hunter.Now.IsHidden(body);

    static bool IsSeen(int body, Vector3 head)
    {
        if (!MayShow(body) || !House.Now.Rooms[Crew.Now.At(body).Room].IsShown) return false;
        // Under a bed or a table.
        if (Crew.Now.Bodies[body].Crouched > 0.5f && Bags.Hits(head, Vector3.up, Below, out _)) return false;
        Vector3 eye = Crew.Now.View.transform.position, way = head - eye;
        return !Bags.Hits(eye, way.normalized, way.magnitude - HeadWide, out _);
    }

    void Show(int body, Tag tag)
    {
        bool isSeen = tag.IsSeen && MayShow(body);
        Camera view = Crew.Now.View;
        Vector3 seen = view.WorldToViewportPoint(tag.Head.position + Vector3.up * Above);
        tag.Shown = seen.z <= 0f ? 0f : Mathf.MoveTowards(tag.Shown, isSeen ? 1f : 0f, Time.unscaledDeltaTime / (isSeen ? Comes : Goes));
        bool isOn = tag.Shown > 0f;
        if (tag.Words.gameObject.activeSelf != isOn)
        {
            tag.Words.gameObject.SetActive(isOn);
            if (isOn)
            {
                NetPlayer who = NetPlayer.Of((Speaker)body);
                tag.Words.text = who.Called;
                NameColour.Show(tag.Words, who.Colour);
            }
        }
        if (!isOn) return;
        float far = Mathf.InverseLerp(Near, Far, seen.z);
        RectTransform place = tag.Words.rectTransform;
        place.anchoredPosition = new Vector2((seen.x - 0.5f) * HudRules.High * view.aspect, Mathf.Min((seen.y - 0.5f) * HudRules.High, HudRules.High / 2f - Edge * 2f));
        place.localScale = Vector3.one * Mathf.Lerp(1f, SmallFar, far);
        tag.Words.canvasRenderer.SetAlpha(tag.Shown * Mathf.Lerp(BrightNear, BrightFar, far));
    }
}

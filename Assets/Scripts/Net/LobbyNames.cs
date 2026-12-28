using UnityEngine;
using UnityEngine.UI;

// The names above the heads before the front door.
public class LobbyNames : MonoBehaviour
{
    LobbyStage stage;
    Camera eye;
    RectTransform page;
    readonly Text[] names = new Text[Crew.Most];

    public static void Add(Transform canvas, LobbyStage stage)
    {
        var made = new GameObject("Names", typeof(RectTransform)).AddComponent<LobbyNames>();
        made.transform.SetParent(canvas, false);
        (made.stage, made.eye, made.page) = (stage, Camera.main, (RectTransform)canvas);
        for (int i = 0; i < made.names.Length; i++)
        {
            Text name = made.names[i] = Paper.Write(made.transform, "", 22, Vector2.zero, new Vector2(300f, 32f), TextAnchor.MiddleCenter, Paper.Sheet);
            name.supportRichText = false;
            name.gameObject.AddComponent<NameRainbow>().enabled = false;
            var edge = name.gameObject.AddComponent<Outline>();
            (edge.effectColor, edge.effectDistance) = (new Color(0.05f, 0.02f, 0.03f, 0.85f), new Vector2(1.4f, -1.4f));
        }
        made.LateUpdate();
    }

    void LateUpdate()
    {
        for (int i = 0; i < names.Length; i++)
        {
            NetPlayer who = stage.At(i, out Vector3 at);
            if (names[i].enabled != (who != null)) names[i].enabled = who != null;
            if (who == null) continue;
            if (names[i].text != who.Called) names[i].text = who.Called;
            NameColour.Show(names[i], who.Colour);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page, eye.WorldToScreenPoint(at), null, out Vector2 place);
            names[i].rectTransform.anchoredPosition = place;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A sheet of paper on the screen. A sheet that is opened from another one covers it, and going back shows that one again.
public abstract class Sheet : MonoBehaviour
{
    Action closed;
    Sheet above;

    protected static T Open<T>(string name, Action closed) where T : Sheet
    {
        var sheet = Paper.Screen(name, 20).gameObject.AddComponent<T>();
        sheet.closed = closed;
        sheet.Write();
        return sheet;
    }

    protected abstract void Write();

    protected void Cover(Func<Action, Sheet> open)
    {
        GameObject marked = EventSystem.current.currentSelectedGameObject;
        gameObject.SetActive(false);
        above = open(() =>
        {
            above = null;
            gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(marked);
        });
    }

    // The game can begin while something lies on top of this one.
    void OnDestroy()
    {
        if (above != null) Destroy(above.gameObject);
    }

    // One step back: the sheet on top first.
    public void Back()
    {
        if (above != null) above.Back();
        else Close();
    }

    protected void Close()
    {
        PlayerPrefs.Save();
        Destroy(gameObject);
        closed();
    }

    // The cap of a key, as wide as its name asks for. Gives how wide.
    public static float Cap(Transform parent, string words, Vector2 left, float high)
    {
        Text text = Paper.Write(null, words, Mathf.RoundToInt(high * 0.5f), Vector2.zero, new Vector2(400f, high), TextAnchor.MiddleCenter, Paper.Ink);
        float wide = Mathf.Max(high, text.preferredWidth + high * 0.6f);
        Vector2 middle = left + new Vector2(wide / 2f, 0f);
        Paper.Block("Side", parent, middle + new Vector2(0f, -3f), new Vector2(wide, high), Paper.Edge);
        Paper.Block("Rim", parent, middle, new Vector2(wide, high), Paper.Ink);
        Paper.Block("Cap", parent, middle, new Vector2(wide - 3f, high - 3f), Color.white);
        text.transform.SetParent(parent, false);
        text.rectTransform.anchoredPosition = middle;
        return wide;
    }
}

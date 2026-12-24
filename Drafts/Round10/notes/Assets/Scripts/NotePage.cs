using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The last page of the evening: what one was asked on the left, and on the right what the other was asked in the same moment.
public static class NotePage
{
    const float Beside = 226f, CellWide = 436f, CellHigh = 92f, Step = 104f, Top = 178f, Fades = 1f, Reads = 1.7f, Stamped = 1.2f, Lingers = 6f, Leaves = 0.8f;

    public static IEnumerator Show(NoteState state, string first, string second)
    {
        GameObject canvas = Paper.Screen("What you did not tell", 810).gameObject;
        var group = canvas.AddComponent<CanvasGroup>();
        (group.interactable, group.blocksRaycasts, group.alpha) = (false, false, 0f);
        Transform page = canvas.transform;
        Paper.Block("Dark", page, Vector2.zero, new Vector2(4000f, 2000f), Color.black);
        Paper.Write(page, "WHAT YOU DID NOT TELL EACH OTHER", 38, new Vector2(0f, 306f), new Vector2(940f, 56f), TextAnchor.MiddleCenter, Paper.Sheet).font = Fonts.Title;
        Paper.Write(page, first, 20, new Vector2(-Beside, 248f), new Vector2(CellWide, 28f), TextAnchor.MiddleCenter, Paper.Edge);
        Paper.Write(page, second, 20, new Vector2(Beside, 248f), new Vector2(CellWide, 28f), TextAnchor.MiddleCenter, Paper.Edge);
        for (float t = 0f; t < Fades; t += Time.deltaTime)
        {
            group.alpha = t / Fades;
            yield return null;
        }
        group.alpha = 1f;
        for (int row = 0; row < state.Piles[0].Slips.Count; row++)
        {
            float high = Top - row * Step;
            for (int i = 0; i < 2; i++) Cell(page, new Vector2(i == 0 ? -Beside : Beside, high), state.Piles[i].Slips[row].Note.Words);
            Knock("Step carpet", 1.5f);
            yield return new WaitForSeconds(Reads);
            for (int i = 0; i < 2; i++) NoteSheet.Stamp(page, new Vector2((i == 0 ? -Beside : Beside) + 146f, high - 22f), state.Piles[i].Slips[row].End, 18);
            Knock("Wood knock", 1f);
            yield return new WaitForSeconds(Stamped);
        }
        Paper.Write(page, NoteRules.Verdict(state), 24, new Vector2(0f, -304f), new Vector2(900f, 40f), TextAnchor.MiddleCenter, Paper.Sheet);
        yield return new WaitForSeconds(Lingers);
        for (float t = 0f; t < Leaves; t += Time.deltaTime)
        {
            group.alpha = 1f - t / Leaves;
            yield return null;
        }
        Object.Destroy(canvas);
    }

    static void Knock(string sound, float pitch)
    {
        Transform view = NetStage.Now.View.transform;
        Mixer.Here.Play(sound, view.position + view.forward, 0.5f).pitch = pitch;
    }

    static void Cell(Transform page, Vector2 at, string words)
    {
        Paper.Block("Edge", page, at, new Vector2(CellWide, CellHigh), Paper.Edge);
        Paper.Block("Paper", page, at, new Vector2(CellWide - 4f, CellHigh - 4f), Paper.Sheet);
        // The stamp gets the corner below on the right.
        Text text = Paper.Write(page, words, 19, at + new Vector2(0f, 14f), new Vector2(CellWide - 32f, CellHigh - 42f), TextAnchor.UpperLeft, Paper.Ink);
        (text.resizeTextForBestFit, text.resizeTextMinSize, text.resizeTextMaxSize) = (true, 14, 19);
    }
}

using UnityEngine;
using UnityEngine.UI;

// Shows that you are in a text box before you type: a dark edge, and a black bar that blinks, which Unity leaves out while the box is empty.
[DefaultExecutionOrder(100)]
public class FieldMark : MonoBehaviour
{
    const float Blinks = 1.1f, Width = 3f;

    InputField field;
    Image edge, bar;
    bool wasIn;
    float since;

    public static void Add(InputField field, Image edge)
    {
        var mark = edge.gameObject.AddComponent<FieldMark>();
        (mark.field, mark.edge) = (field, edge);
        mark.bar = Paper.Block("Bar", edge.transform, Vector2.zero, new Vector2(Width, 28f), Color.black);
        mark.bar.enabled = false;
        (field.customCaretColor, field.caretColor, field.caretWidth, field.caretBlinkRate) = (true, Color.black, (int)Width, Blinks);
    }

    void LateUpdate()
    {
        bool isIn = field.isFocused;
        if (isIn != wasIn)
        {
            (wasIn, since) = (isIn, 0f);
            edge.color = isIn ? Color.black : Paper.Edge;
            // Behind the words that are there, instead of all of them marked.
            if (isIn) field.MoveTextEnd(false);
        }
        since += Time.unscaledDeltaTime;
        bar.enabled = isIn && field.text == "" && since * Blinks % 1f < 0.5f;
    }
}

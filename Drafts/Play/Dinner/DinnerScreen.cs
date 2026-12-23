using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Everything between the eyes and the hall: the beginning out of the dark, being dragged, heavy eyelids, and the last pictures before the cellar.
public class DinnerScreen : MonoBehaviour
{
    const float Darkness = 1.2f, Fade = 2.6f, Dragging = 3.4f, Beside = 0.45f, FlashAt = 2.4f, FlashTime = 0.7f, Falls = 4.5f, StairTime = 0.62f;
    // Of the last pictures: how long each can be seen. The decider goes on by itself, see Dinner.
    public static readonly float[] SceneTimes = { 5.4f, 5.2f, 6f, 8f, 7f, 7f };

    public Player Player;
    public Dinner Story;
    public DinnerTable Table;
    public Image Black, Top, Bottom, Flash;
    public Text Keys;
    // Blur and dark edges.
    public Volume Drowsy;
    // Where the drag begins and ends, heads first; and the same for the stairs in the last pictures.
    public Transform DragFrom, DragTo, StairsFrom, StairsTo;
    public Transform[] Pillows;

    int fetch, scene = -1;
    float since, shut, stairs;

    DinnerState State => Table.State;
    static Transform View => NetStage.Now.View.transform;

    // On their back, and somebody else decides where.
    public bool IsCarried => State.Fetch > 0 || State.Scene >= 0;
    // The last pictures put the host where they need him.
    public bool HasHost => IsCarried;

    IEnumerator Start()
    {
        (Black.enabled, Black.color) = (true, Color.black);
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
        Player.HasControl = false;
        Transform start = Story.Starts[0];
        Player.Place(start.position, start.eulerAngles.y, 0f);
        // The first frame after loading is slow and would eat a part of the darkness.
        yield return null;
        yield return new WaitForSeconds(Darkness);
        NetStage.Now.Me.HasControl = true;
        // The other computer gets told.
        if (Session.Decides) Story.Begin();
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
        Keyboard keys = Keyboard.current;
        Keys.text = $"{keys.wKey.displayName} {keys.aKey.displayName} {keys.sKey.displayName} {keys.dKey.displayName}  walk      Space  jump      Ctrl / C  crouch      E  use".ToUpper();
        yield return new WaitForSeconds(7f);
        Keys.text = "";
    }

    void Update()
    {
        since += Time.deltaTime;
        if (State.Fetch != fetch || State.Scene != scene)
        {
            (fetch, scene, since, stairs) = (State.Fetch, State.Scene, 0f, 0f);
            if (fetch == 2 || scene == 3) Mixer.Here.Play("Body dragged", View.position);
        }
        Drowsy.weight = scene >= 0 ? 1f : Mathf.Max(State.Weary, shut);
        Eyelids(Open());
        bool isFlash = scene == 4 && since > FlashAt;
        if (isFlash && !Flash.enabled && since < FlashAt + FlashTime) Mixer.Here.Play("Camera flash", View.position + View.forward);
        Flash.enabled = isFlash && since < FlashAt + FlashTime;
        Flash.color = new Color(0.9f, 0.95f, 1f, 1f - (since - FlashAt) / FlashTime);
        if (scene != 3 || since < stairs + StairTime) return;
        stairs += StairTime;
        Mixer.Here.Play("Wood knock", View.position + View.forward * 1.5f, 0.4f);
    }

    // From 0 to 1.
    float Open()
    {
        if (scene >= 0)
        {
            if (scene > 3) return 0f;
            float left = SceneTimes[scene] - since, wide = Mathf.Clamp01(Mathf.Min((since - 0.7f) / 1.1f, left / 0.7f));
            return wide * (0.34f + 0.3f * Mathf.PerlinNoise(Time.time * 0.8f, 4f));
        }
        bool isFalling = State.Step == DinnerStep.Sleep && State.Seats[System.Array.IndexOf(NetStage.Now.Bodies, NetStage.Now.Me)] >= DinnerState.BedLeft;
        shut = Mathf.MoveTowards(shut, isFalling ? 1f : 0f, Time.deltaTime / Falls);
        float heavy = Mathf.Clamp01(State.Weary * 1.4f - 0.4f) * (0.3f + 0.45f * Mathf.PerlinNoise(Time.time * 0.5f, 9f));
        return Mathf.Min(1f - shut, 1f - heavy);
    }

    void Eyelids(float open)
    {
        Top.enabled = Bottom.enabled = open < 0.999f;
        // A little past the edge, because the lids are soft there.
        float edge = open * 0.56f;
        Top.rectTransform.anchorMin = new Vector2(-0.1f, 0.5f + edge);
        Top.rectTransform.anchorMax = new Vector2(1.1f, 1.5f + edge);
        Bottom.rectTransform.anchorMin = new Vector2(-0.1f, -0.5f - edge);
        Bottom.rectTransform.anchorMax = new Vector2(1.1f, 0.5f - edge);
    }

    // Where the head of a body lies now, to where the feet point, and how far up it looks.
    public (Vector3 head, float turn, float up) Carried(int body)
    {
        bool isStairs = State.Scene == 3;
        if (State.Fetch > 0 || isStairs)
        {
            Transform from = isStairs ? StairsFrom : DragFrom, to = isStairs ? StairsTo : DragTo;
            float gone = isStairs ? since / SceneTimes[3] : State.Fetch == 2 && fetch == 2 ? since / Dragging : 0f;
            Vector3 way = (to.position - from.position).normalized, side = Vector3.Cross(Vector3.up, way) * (body == 0 ? -Beside : Beside);
            float shake = Settings.CalmCamera.IsOn ? 0f : 1f, step = isStairs ? since % StairTime / StairTime : 0f;
            float bump = isStairs ? Mathf.Exp(-7f * step) * 0.11f * shake : gone > 0f ? Mathf.PerlinNoise(since * 7f, body) * 0.05f * shake : 0f;
            return (Vector3.Lerp(from.position, to.position, gone) + side + Vector3.up * (0.34f + bump), Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg, isStairs ? 34f : State.Fetch == 1 ? 40f : 68f);
        }
        Transform pillow = Pillows[State.Seats[body] - DinnerState.BedLeft];
        return (pillow.position + Vector3.up * 0.34f, pillow.eulerAngles.y, 6f);
    }

    // The faces that are too close and the hands on somebody. After all other poses.
    public void PoseLast(Walker host, Walker bro)
    {
        if (State.Fetch == 1 && host.gameObject.activeInHierarchy) Bend(host, 0.52f, 0f);
        if (State.Scene == 0) Bend(bro, 0.55f, Settings.CalmCamera.IsOn ? 0f : 0.012f);
        if (State.Scene != 1 && State.Scene != 2) return;
        // Between you and whatever comes out of the wardrobe.
        for (int i = 0; i < 2; i++) bro.Hand(i, bro.Arms[i].Upper.position + bro.transform.right * (i == 0 ? -0.62f : 0.62f) - Vector3.up * 0.08f, 0.3f);
        if (State.Scene != 2 || !host.gameObject.activeInHierarchy) return;
        for (int i = 0; i < 2; i++) host.Hand(i, bro.Arms[1 - i].Upper.position + Vector3.up * 0.09f, 0.4f);
    }

    // The head right in front of the eyes of whoever plays here, wherever the rest of the body then is.
    static void Bend(Walker walker, float far, float trembles)
    {
        Vector3 ahead = View.forward * far;
        walker.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-ahead, Vector3.up));
        Vector3 shake = new Vector3(Mathf.PerlinNoise(Time.time * 13f, 1f) - 0.5f, Mathf.PerlinNoise(Time.time * 13f, 5f) - 0.5f, 0f) * trembles;
        walker.transform.position += View.position + ahead + shake - walker.Head.position;
        walker.Head.rotation = Quaternion.LookRotation(-ahead);
    }
}

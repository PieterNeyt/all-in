using System.Linq;
using UnityEngine;

// The storm: a cold flash in every room, and a moment later the thunder. When follows from the clock, so it is the same moment for everybody.
[DefaultExecutionOrder(41)]
public class NightThunder : MonoBehaviour
{
    const float Lasts = 0.6f, High = 6f;
    // The softer one is for whoever wants fewer scares.
    const float Bright = 2.5f, Soft = 0.8f;
    static readonly Color Cold = new Color(0.62f, 0.78f, 1f);

    (RoomLight light, Color least)[] rooms;
    int heard;
    bool isLit;

    void Start() => rooms = House.Now.Rooms.Where(room => room != null).Select(room => room.GetComponent<RoomLight>()).Select(light => (light, light.Least)).ToArray();

    void LateUpdate()
    {
        float since = float.PositiveInfinity;
        bool isStorm = Night.Now.IsNow(NightEvent.Thunder);
        int count = isStorm ? EventRules.Flashes(Night.Now.State.Seed, Night.Now.State.Left, out since) : 0;
        Flash(since);
        if (!isStorm) heard = 0;
        // What the host says can put the clock back a little; that is no new thunder. Nor is one that was over before you came.
        if (count <= heard || since < EventRules.RollsFrom) return;
        heard = count;
        if (since < EventRules.RollsFrom + 1f) Mixer.Here.Play("Thunder", Crew.Now.View.transform.position + Vector3.up * High);
    }

    void Flash(float since)
    {
        float now = Mathf.Clamp01(1f - since / Lasts);
        if (now == 0f && !isLit) return;
        isLit = now > 0f;
        foreach ((RoomLight light, Color least) in rooms) light.Least = least + Cold * (now * now * (Settings.JumpScares.IsOn ? Bright : Soft));
    }
}

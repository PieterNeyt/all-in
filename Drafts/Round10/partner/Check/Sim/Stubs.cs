using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The parts of the game that walking does not need.
public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
public enum Do { Jump, Crouch, Run, Tug, Use, Body }
public class Switch { public bool IsOn; }
public static class Comforts { public static readonly Switch CrouchToggles = new Switch(), RunToggles = new Switch(); }
public static class Settings { public static readonly Switch CalmCamera = new Switch(); public static void Apply() { } }
public static class Keys
{
    public static Vector2 Walk => Vector2.zero;
    public static Vector2 Turn(float s, float d) => Vector2.zero;
    public static bool Down(Do what) => false;
    public static bool Held(Do what) => false;
    public static bool Latch(bool was, Do what, bool toggles) => false;
}
public static class Tune { public static void Slider(string n, Func<float> g, Action<float> s, float a, float b, object o = null) { } }
public class Mixer
{
    public static readonly Mixer Here = new Mixer();
    static readonly AudioSource voice = new AudioSource();
    public void Step(Vector3 at, float loud) { }
    public AudioSource Play(string what, Vector3 at, float loud) => voice;
}
public class Hurt { public bool CanStand => true; public void Slow(ref Vector2 steer, ref bool sprint) { } }
public class Shoulders { public bool Sits(Player who, ref Vector2 wish, ref bool sprint, ref bool crouch, float delta, out float fits) { fits = 0f; return false; } }
public static class Prompts
{
    public static string No(string why) => "!" + why;
    public static bool IsRefusal(string p) => p != "" && p[0] == '!';
    public static string Words(string p) => p;
    public static string Line(string p, bool h, bool c) => p;
    public static string Key(Do what) => "";
}
public class ShutDoor : MonoBehaviour, IUsable { public string Prompt => ""; public void Use(Player p) { } }
public class RemoteBody : MonoBehaviour { public Ghost Ghost; }
public class Ghost { public Vector3 Place, Speed; public void Step(float t, float d, Vector3 p) { } }
public class OwnBody : MonoBehaviour { public Player Player; public Gait Gait; }
public class Gait { public Vector3[] Drawn = new Vector3[2]; public Walker Walker; }
public class Walker
{
    public class Limb { public Transform End, Lower; }
    public Limb[] Arms;
    public Transform Body, transform;
    public Vector3 Hanging(int hand) => Arms[hand].End.position;
}
public class StoryState { public bool IsHostHere; public Vector3 HostAt; }
public class Teller { public StoryState State = new StoryState(); }
public class NetStage
{
    public static NetStage Now;
    public Player[] Bodies;
    public Partner Partner;
    public Chain Chain;
    public Teller Story = new Teller();
    public Player Me => Bodies[Partner.Me];
    public Player Other => Bodies[1 - Partner.Me];
}
public static class Pointing { public static int Count; public static void Hear(Vector3 place) => Count++; }
public class CuriosState { public int[] Used; }
public class Curios : MonoBehaviour { public class Curio { public Transform At; } public Curio[] All; public CuriosState State = new CuriosState(); }

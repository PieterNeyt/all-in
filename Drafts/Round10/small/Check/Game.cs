// The parts of the game that the setup and the rules of the small rooms ask for, without a screen and with a line that the test holds in its hands.
using System;
using System.Collections.Generic;
using UnityEngine;

public class Room : MonoBehaviour { public Bounds Bounds; public string Name; }
public class Body { public float Radius, Tall; public bool IsStrong; }
public class Player : MonoBehaviour { public Transform Eye; public Body Physique; }
public class PartnerStub { public bool enabled; }
public class NetStage { public Player[] Bodies; public PartnerStub Partner = new PartnerStub(); }
public class DevTools { public static void GoTo(Vector3 a, float b) { } }
public static class Tune { public static void Button(string name, Action press, object owner = null) { } }
public enum Drawing { Words, Map, Soles }
public class Written : MonoBehaviour { public enum Hand { Neat, Round, Host, Nobody, Faded } public Drawing What; public Hand By; public string Words; public float Size, Wide; public Material Clay; }
public class Mixer
{
    public static Mixer Here = new Mixer();
    public static readonly List<string> Heard = new List<string>();
    public AudioSource Play(string name, Vector3 place, float loud = 1f) { Heard.Add(name); return new AudioSource(); }
    public void Keep(string name, Transform on, float loud, float pitch = 1f) => Humming = Time.time;
    public float Humming = -9f;
}
public abstract class Post<TState, TAsk> : MonoBehaviour where TState : class, new() where TAsk : struct
{
    public TState State = new TState();
    public static NetStage Set;
    public bool IsHost = true, HasChanged, HasHeard;
    public Action<TAsk, int> Line2;
    public int MeIs;
    protected abstract string Line { get; }
    protected abstract void Judge(TAsk ask, int body);
    protected virtual void Heard(TState before) { }
    protected static NetStage Stage => Set;
    protected bool Decides => IsHost;
    protected bool KnowsAll => IsHost || HasHeard;
    protected void Changed() => HasChanged = true;
    protected void Ask(TAsk ask) { if (IsHost) Judge(ask, MeIs); else Line2(ask, MeIs); }
    public void Hear(TAsk ask, int body) => Judge(ask, body);
    public void Frame() => Update();
    protected virtual void Update() { }
    protected virtual void OnDestroy() { }
}
public static class Prompts { public static string No(string why) => "!" + why; }
public interface IUsable { string Prompt { get; } bool IsHeld => false; void Use(Player player); void LetGo(Player player) { } }
public interface IHandled { string PromptOf(int handle); bool IsHeldAt(int handle); void Use(int handle); void LetGo(int handle); }

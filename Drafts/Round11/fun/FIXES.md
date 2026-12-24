# fun: three small things for friends
Against Drafts/Round11/Merged of 24-12, 13:12. Last in parts.txt. Only code: no model, sound or scene has to be made again. No price, speed or time changes.

1. The end of a night says whom he got, what the loot is worth and, after a catch, one thing to do better.
2. The bell on the desk of the hall is heard by everybody, wherever they are. He already came to it (part prompt); the friends did not know.
3. When he takes a friend, the others read whom, where, and what makes him let go. In the 8 seconds, not afterwards.

## Assets/Scripts/Night/Night.cs

OLD
```
    // Somebody was outside tonight.
    public bool WentOut;
```
NEW
```
    // Somebody was outside tonight.
    public bool WentOut;
    // A bit for every body he took tonight, also when it was untied again.
    public int Caught;
    // Only goes up: how often the bell on the desk rang.
    public int Rings;
```

OLD
```
public enum NightWhat { Look, TakeKey, Skip, Untie }
```
NEW
```
public enum NightWhat { Look, TakeKey, Skip, Untie, Ring }
```

OLD
```
    public event Action<NightPhase> Turned;
```
NEW
```
    public event Action<NightPhase> Turned;
    // On every computer, when somebody rings the bell on the desk.
    public event Action Rang;
```

OLD
```
            case NightWhat.Untie: if (!IsTied(body)) rules.Untie(ask.Which); break;
        }
        Changed();
    }
```
NEW
```
            case NightWhat.Untie: if (!IsTied(body)) rules.Untie(ask.Which); break;
            case NightWhat.Ring:
                State.Rings++;
                Rang?.Invoke();
                break;
        }
        Changed();
    }

    protected override void Heard(NightState before)
    {
        if (before != null && before.Rings != State.Rings) Rang?.Invoke();
    }
```

OLD
```
    public void Skip() => Ask(NightWhat.Skip, 0);
```
NEW
```
    public void Skip() => Ask(NightWhat.Skip, 0);
    public void RingBell() => Ask(NightWhat.Ring, 0);
```

## Assets/Scripts/Night/NightRules.cs

OLD
```
                else if (wasShut) (state.Phase, state.Number) = (NightPhase.Out, state.Number + 1);
```
NEW
```
                else if (wasShut) (state.Phase, state.Number, state.Caught) = (NightPhase.Out, state.Number + 1, 0);
```

OLD
```
        if (IsRunning) state.Tied |= 1 << body;
```
NEW
```
        if (!IsRunning) return;
        state.Tied |= 1 << body;
        state.Caught |= 1 << body;
```

## Assets/Scripts/Night/Bags.cs

OLD
```
    // Both arms full: no running, jumping, cupboard or torch.
```
NEW
```
    // What all loot in a room is worth, also what somebody there carries.
    public int WorthIn(int room) => State.Things.Where(t => Goods.IsLoot(t.What) && (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == room).Sum(t => Goods.Of(t.What).Coins);
    // Both arms full: no running, jumping, cupboard or torch.
```

## Assets/Scripts/Night/NightWords.cs

OLD
```
using UnityEngine;
using UnityEngine.UI;
```
NEW
```
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
```

OLD
```
    static readonly Color Bone = new Color32(236, 226, 203, 255);
```
NEW
```
    static readonly Color Bone = new Color32(236, 226, 203, 255);
    // After a catch, another one every night.
    static readonly string[] Lessons =
    {
        "He hears you run from ten metres. Crouched, from one.",
        "He stands still when he first sees you. Go then, and shut the door behind you.",
        "A cupboard only helps when he did not see you go in.",
        "He hears your voice too. Whisper.",
    };
```

OLD
```
        else if (phase == NightPhase.Home) (number.text, below.text) = ("The night is over", "Gerald buys what you bring him.\nThe next night begins when you open the door.");
        else return;
        sinceNumber = 0f;
    }
```
NEW
```
        else if (phase != NightPhase.Home) return;
        sinceNumber = 0f;
    }

    static (string title, string words) Over(NightState state)
    {
        int worth = Bags.Now.WorthIn(Night.Now.Bedroom);
        string loot = worth == 0 ? "No loot in your room." : $"Loot in your room: {worth} coins.";
        int[] caught = Crew.Now.Playing.Where(body => NightRules.Has(state.Caught, body)).ToArray();
        if (caught.Length == 0) return ("The night is over", $"{loot} {(worth == 0 ? "Gerald has nothing to buy." : "Gerald buys it.")}\nThe next night begins when you open the door.");
        string lesson = Lessons[state.Number % Lessons.Length];
        if (caught.Length == Crew.Now.Playing.Count) return (caught.Length == 1 ? "He got you" : "He got everybody", $"{loot}\n{lesson}");
        string names = string.Join(" and ", caught.Select(body => body == Crew.Now.Me ? "you" : Plan.Names[body]));
        return ("The night is over", $"He got {names}. {loot}\n{lesson}");
    }
```

What lies where can be heard a moment later than that the night is over, so it is looked up until the words are there.

OLD
```
        if (!Passage.IsShut) sinceNumber += Time.deltaTime;
```
NEW
```
        if (state.Phase == NightPhase.Home && sinceNumber < Fading) (number.text, below.text) = Over(state);
        if (!Passage.IsShut) sinceNumber += Time.deltaTime;
```

## Assets/Scripts/Night/Hunter.cs

OLD
```
    // He has somebody else: one scream, out of the doorway that leads there.
    void HearTaking()
    {
        bool isTaking = State.Mood == HunterMood.Drags && !HoldsMe;
```
NEW
```
    // He has somebody else: one scream, out of the doorway that leads there, and who and where, as long as a friend can still do something.
    void HearTaking()
    {
        bool isTaking = State.Mood == HunterMood.Drags && !HoldsMe;
        if (isTaking && !wasTaking) NetNotice.Show($"He has {Plan.Names[State.Prey]} in the {House.Now.Rooms[State.At.Room].Name.ToLowerInvariant()}! A horn or a broom makes him let go.");
```

## Assets/Scripts/Bell.cs

OLD
```
    const float Heard = 20f;
```
NEW
```
    const float Heard = 20f;
    // How loud it is out of a doorway, for whoever is too far from the hall to have it standing there.
    const float Elsewhere = 0.5f;
```

OLD
```
    public void Use(Player player)
    {
        pressed = 1f;
        Sound.PlayOneShot(Sound.clip);
        StoryLinks.Did(Act.RangBell);
        if (Hunter.Now != null) Hunter.Now.Noise(House.Now.SpotOf(player.transform.position), Heard);
    }
```
NEW
```
    void Start()
    {
        if (Night.Now != null) Night.Now.Rang += RingInNight;
    }

    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Rang -= RingInNight;
    }

    public void Use(Player player)
    {
        StoryLinks.Did(Act.RangBell);
        if (Night.Now == null)
        {
            Ring();
            return;
        }
        Night.Now.RingBell();
        Hunter.Now.Noise(House.Now.SpotOf(player.transform.position), Heard);
    }

    void Ring()
    {
        pressed = 1f;
        Sound.PlayOneShot(Sound.clip);
    }

    void RingInNight()
    {
        if (House.Now.IsPlaced(NightRing.Hall)) Ring();
        else if (House.Now.Hear(new RoomSpot(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position)), out Vector3 from, out _, out _))
            Mixer.Here.Play("Bell", from, Elsewhere).minDistance = 4f;
    }
```

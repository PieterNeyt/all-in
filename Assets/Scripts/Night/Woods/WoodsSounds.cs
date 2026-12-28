using System.Collections.Generic;
using UnityEngine;

// Plays what WoodsSoundScore says, for whoever is in the woods. The castle is silent as long as that lasts; people are always heard.
public class WoodsSounds : WoodsPart
{
    // Metres in which something with a place is as loud as it can be.
    const float Wide = 5f, Huge = 14f;
    // The heart in the hands of whoever has it, and of somebody else.
    const float Mine = 0.5f, Others = 0.22f;
    const string Heart = "Woods heart beats";

    readonly WoodsSoundScore score = new WoodsSoundScore();
    readonly List<AudioSource> heads = new List<AudioSource>();
    AudioSource[] loops;
    Transform[] places;
    string word;
    float breathed;
    bool isIn;
    Transform him;

    // For the rest of the night, asked in every frame: the body that has the heart, and whether that is who plays here.
    public static void Beat(Transform body, bool isMine) => Mixer.Here.Keep(Heart, body, (isMine ? Mine : Others) * Mixer.Here.UnderTalk);

    public override void Show(WoodsMoment now)
    {
        if (loops == null) Begin();
        isIn = true;
        score.Step(now);
        Mixer.Here.Hold(0.5f);
        Mixer.Here.Things = score.Things;
        Stand(now.Stage switch { WoodsStage.Throat => "Gullet", _ => "Yard" });
        float under = Mixer.Here.UnderTalk;
        if (score.Loud[(int)WoodsLoop.Ring] > 0f && !loops[(int)WoodsLoop.Ring].isPlaying) Sing();
        for (int i = 0; i < loops.Length; i++)
        {
            AudioSource loop = loops[i];
            loop.volume = score.Loud[i] * under;
            if (IsSong(i)) loop.panStereo = Side(now, i == (int)WoodsLoop.Man ? WoodsMap.Trunk : WoodsMap.Altar);
            else if (loop.volume > 0f != loop.isPlaying) Turn(loop);
        }
        for (int i = 0; i < places.Length; i++)
        {
            float loud = score.Loud[WoodsSoundScore.Placed + i];
            if (loud > 0f) Mixer.Here.Keep(WoodsSoundScore.Names[WoodsSoundScore.Placed + i], places[i], loud * under);
        }
        heads.RemoveAll(h => h == null);
        if (now.Stage == WoodsStage.Hush) foreach (AudioSource head in heads) head.volume = Mathf.MoveTowards(head.volume, 0f, now.Delta * 16f);
        Breathe(now);
        Follow(now, under);
        foreach (WoodsSaid said in score.Said) Say(said, Mathf.Lerp(under, 1f, 0.5f));
    }

    public override void Leave()
    {
        if (!isIn) return;
        isIn = false;
        foreach (AudioSource loop in loops) loop.Stop();
        Mixer.Here.Things = 1f;
        Stand(null);
    }

    void OnEnable()
    {
        WoodsPlaceGuests.Broke += Break;
        WoodsHellDemons.Roared += Roar;
        (WoodsHellWay.Falling, WoodsHellWay.Struck, WoodsHellWay.Gave, WoodsHellWay.Burned) = (Fall, Strike, Give, Burn);
        (WoodsHellMan.Jerked, WoodsHellMan.TornLoose, WoodsHellMan.Stepped) = (Jerk, TearLoose, Step);
    }

    void OnDisable()
    {
        WoodsPlaceGuests.Broke -= Break;
        WoodsHellDemons.Roared -= Roar;
        (WoodsHellWay.Falling, WoodsHellWay.Struck, WoodsHellWay.Gave, WoodsHellWay.Burned) = (null, null, null, null);
        (WoodsHellMan.Jerked, WoodsHellMan.TornLoose, WoodsHellMan.Stepped) = (null, null, null);
    }

    void At(string name, Vector3 place, float loud, float wide) => Mixer.Here.Play(name, transform.TransformPoint(place), loud).minDistance = wide;
    void Roar(Vector3 at) => At("Woods demon roars", at, 1f, 3f);
    void Fall(Vector3 at) => At("Woods island falls", at + Vector3.up * 12f, 0.9f, Huge);
    void Strike(Vector3 at) => At("Woods island lands", at, 1f, Huge);
    void Give(Vector3 at) => At("Woods ground gives", at, 0.9f, Wide);
    void Burn(Vector3 at) => At("Woods lava takes", at, 1f, Wide);
    void Jerk(float hard) => At("Woods man jerks", WoodsMap.Trunk + Vector3.up * 2f, hard, Huge);
    void TearLoose() => At("Woods man loose", WoodsMap.Trunk + Vector3.up * 2f, 1f, 2f * Huge);
    void Step(Vector3 at) => At("Woods man steps", at, 1f, 3.5f);

    // How near he is: his breath and his wood, on him.
    void Follow(WoodsMoment now, float under)
    {
        if (him == null)
        {
            him = new GameObject("Where he is").transform;
            him.SetParent(transform, false);
        }
        if (now.Stage != WoodsStage.Chase || now.Since < WoodsChase.Loose) return;
        him.localPosition = WoodsHellMan.At + Vector3.up * 1.7f;
        Mixer.Here.Keep("Woods man comes", him, Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(26f, 4f, (him.localPosition - now.Eye).magnitude)) * under);
    }

    static void Break(Vector3 place) => Mixer.Here.Play(WoodsSoundScore.Breaks, place);

    // With the chest of the man in the tree, that goes up and down with all of the woods.
    void Breathe(WoodsMoment now)
    {
        float breath = WoodsPlaceBreath.At(WoodsMap.Trunk);
        if (now.Stage == WoodsStage.Tree && breath > 0f && breathed <= 0f)
        {
            score.Said.Add(new WoodsSaid(WoodsSoundScore.ManBreathes, WoodsFrom.Trunk, WoodsMap.Trunk + Vector3.up * 2f, 0.9f));
            score.Said.Add(new WoodsSaid(WoodsSoundScore.TreesBreathe, WoodsFrom.Head, now.Eye, 0.3f));
        }
        breathed = breath;
    }

    void Begin()
    {
        Mixer.Here.Prepare(WoodsSoundScore.All);
        loops = new AudioSource[WoodsSoundScore.Placed];
        for (int i = 0; i < loops.Length; i++) loops[i] = Mixer.Here.Flat(WoodsSoundScore.Names[i], gameObject);
        places = new Transform[WoodsSoundScore.Loops - WoodsSoundScore.Placed];
        for (int i = 0; i < places.Length; i++)
        {
            places[i] = new GameObject(WoodsSoundScore.Names[WoodsSoundScore.Placed + i]).transform;
            places[i].SetParent(transform, false);
            places[i].localPosition = (WoodsSoundScore.Placed + i) switch
            {
                (int)WoodsLoop.Sea => new Vector3(-34f, -8f, 78f),
                (int)WoodsLoop.Damned or (int)WoodsLoop.Crowd => new Vector3(-32f, 4f, 108f),
                _ => WoodsMap.Trunk + Vector3.up * 2f,
            };
        }
    }

    // Only when it changes: the echo is made again for every other place.
    void Stand(string where)
    {
        if (where == word) return;
        word = where;
        Mixer.Here.Place(where);
    }

    static bool IsSong(int loop) => loop is (int)WoodsLoop.Ring or (int)WoodsLoop.Man or (int)WoodsLoop.Answer;

    // The three go round together from the first note, only how loud they are changes.
    void Sing()
    {
        double start = AudioSettings.dspTime + 0.1;
        for (int i = 0; i < loops.Length; i++) if (IsSong(i)) loops[i].PlayScheduled(start);
    }

    static void Turn(AudioSource loop)
    {
        if (loop.volume > 0f) loop.Play();
        else loop.Stop();
    }

    // How far to the right a place is, never quite in one ear.
    static float Side(WoodsMoment now, Vector3 place)
    {
        Vector3 way = (place - now.Eye).normalized;
        return 0.6f * (way.x * now.Ahead.z - way.z * now.Ahead.x);
    }

    void Say(WoodsSaid said, float room)
    {
        if (said.From == WoodsFrom.Head)
        {
            // On the Mixer, so that it sounds on when the woods are gone.
            AudioSource head = Mixer.Here.Flat(said.Name);
            (head.loop, head.volume) = (false, said.Loud * room);
            head.Play();
            heads.Add(head);
            Destroy(head, head.clip.length + 0.5f);
            return;
        }
        AudioSource source = Mixer.Here.Play(said.Name, transform.TransformPoint(said.At), said.Loud * room);
        source.minDistance = said.From is WoodsFrom.Gate or WoodsFrom.Giant or WoodsFrom.Trunk or WoodsFrom.Mouth ? Huge : said.From is WoodsFrom.Around ? Wide : 2f;
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

[Serializable]
public struct AlbumAsk { }

// The tourist takes pictures of what goes wrong. The network host decides which moments and from where; every computer makes its own small picture of it,
// one frame long, and keeps it in memory. After Gait and everything that is held, so that the picture shows what is seen.
[DefaultExecutionOrder(40)]
public class Album : Post<AlbumState, AlbumAsk>
{
    const int Wide = 384, High = 288;
    const float Often = 0.2f, FromTourist = 13f, FlashTime = 0.12f, HidesFor = 8f, StaresFor = 2f;

    public static Album Now { get; private set; }

    public Camera Lens;
    public Light Flash;
    public Fixed Castle;

    AlbumRules rules;
    Room[] rooms;
    Story story;
    Unease unease;
    NpcBody tourist;
    RenderTexture film;
    readonly Dictionary<int, RenderTexture> pictures = new Dictionary<int, RenderTexture>();
    readonly List<Room> opened = new List<Room>();
    readonly float[] hidden = new float[2], stared = new float[2], followed = new float[2];
    readonly bool[] wasInAir = new bool[2];
    int shown = -1;
    float wait, flashing;
    bool isTaking, isFlash;
    Renderer[] head;
    ShadowCastingMode[] headWas;
    AlbumPages pages;

    protected override string Line => "album";

    public Texture PictureOf(AlbumShot shot) => pictures.TryGetValue(shot.Number, out RenderTexture picture) ? picture : null;

    void Awake()
    {
        Now = this;
        rooms = Rooms.Of(Castle);
        (story, unease) = (FindAnyObjectByType<Story>(), FindAnyObjectByType<Unease>());
        tourist = Array.Find(FindObjectsByType<NpcBody>(), b => b.Flash != null);
        film = new RenderTexture(Wide, High, 24) { name = "Film" };
        (Lens.enabled, Lens.targetTexture, Flash.enabled) = (false, film, false);
    }

    void Start()
    {
        rules = new AlbumRules(State);
        Stage.Chain.Tugged += Pull;
        Moments.Happened += Happen;
        Tune.Slider("Album/Between two pictures (s)", () => AlbumRules.Apart, v => AlbumRules.Apart = v, 1f, 120f);
        Tune.Slider("Album/Same kind again (s)", () => AlbumRules.Again, v => AlbumRules.Again = v, 1f, 300f);
        Tune.Slider("Album/Flash", () => Flash.intensity, v => Flash.intensity = v, 0f, 60f, this);
        Tune.Button("Album/Take a picture", () => { if (Decides) Shoot(Moment.HostBehind, Stage.Me); }, this);
        Tune.Button("Album/Open", () => Open(() => { }), this);
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Before;
        RenderPipelineManager.endCameraRendering += After;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        RenderPipelineManager.endCameraRendering -= After;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Moments.Happened -= Happen;
        foreach (RenderTexture picture in pictures.Values) Free(picture);
        Free(film);
        if (Now == this) Now = null;
    }

    static void Free(RenderTexture picture)
    {
        picture.Release();
        Destroy(picture);
    }

    protected override void Judge(AlbumAsk ask, int body) { }

    // Whoever is pulled is the one in the picture.
    void Pull(Player who)
    {
        if (Decides) Happen(Moment.Tugged, who == Stage.Bodies[0] ? Stage.Bodies[1].Who : Stage.Bodies[0].Who);
    }

    void Happen(Moment what, Speaker who)
    {
        if (!Decides) return;
        if (rules.IsWorth(what, Time.time)) Shoot(what, Array.Find(Stage.Bodies, b => b.Who == who));
        // Also what is only counted is read in the end.
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Watch();
        // Show every new one, one at a time. Whoever comes in later never sees the old ones.
        if (shown < 0) shown = KnowsAll ? State.Taken : -1;
        else if (!isTaking && shown < State.Taken) StartCoroutine(Take());
        flashing -= Time.deltaTime;
        if (!isTaking || isFlash) Flash.enabled = flashing > 0f;
    }

    void Watch()
    {
        for (int i = 0; i < 2; i++)
        {
            bool isInAir = Stage.Bodies[i].InAir;
            if (isInAir && !wasInAir[i] && Stage.Bodies[1 - i].InAir && !State.Shots.Exists(s => s.What == Moment.BothJumped)) Happen(Moment.BothJumped, Stage.Bodies[i].Who);
            wasInAir[i] = isInAir;
        }
        wait -= Time.deltaTime;
        if (wait > 0f) return;
        wait = Often;
        for (int i = 0; i < 2; i++)
        {
            Player player = Stage.Bodies[i];
            // Once, when it has gone on for long enough.
            void Lasts(float[] times, bool isSo, float most, Moment what)
            {
                float before = times[i];
                times[i] = isSo ? before + Often : 0f;
                if (before < most && times[i] >= most) Happen(what, player.Who);
            }
            Lasts(hidden, player.Crouched > 0.7f && player.Speed.magnitude < 0.2f, HidesFor, Moment.Hidden);
            Lasts(followed, story != null && story.State.IsHostHere && IsUnseen(player, story.State.HostAt, 3.2f), StaresFor, Moment.HostBehind);
            Lasts(stared, unease != null && unease.Figure.activeSelf && IsUnseen(player, unease.Figure.transform.position, 18f), StaresFor, Moment.StaredAt);
        }
    }

    static bool IsUnseen(Player player, Vector3 place, float within) => (place - player.transform.position).magnitude < within && Vector3.Angle(player.Eye.forward, place + Vector3.up * 1.5f - player.Eye.position) > 80f;

    void Shoot(Moment what, Player who)
    {
        Vector3 at = who.Eye.position + Vector3.down * 0.35f;
        bool isTourist = tourist != null && (tourist.transform.position - at).magnitude < FromTourist;
        Vector3 eye = Vector3.zero;
        if (isTourist)
        {
            eye = tourist.Gait.Walker.Head.position + (at - tourist.Gait.Walker.Head.position).normalized * 0.45f;
            isTourist = IsClear(eye, at);
        }
        if (!isTourist && !Corner(who, at, out eye)) return;
        rules.Take(what, who.Who, eye, at, isTourist, Time.time);
        Changed();
    }

    static bool IsClear(Vector3 eye, Vector3 at) => !Physics.CheckSphere(eye, 0.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
        && (!Physics.Linecast(eye, at, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);

    // From in front and a little above, so that whatever is behind somebody is in the picture as well.
    static bool Corner(Player who, Vector3 at, out Vector3 eye)
    {
        foreach (float far in new[] { 2.9f, 2f, 1.3f })
            foreach (float angle in new[] { 25f, -25f, 60f, -60f, 110f, -110f, 180f })
            {
                eye = at + Quaternion.Euler(0f, who.transform.eulerAngles.y + angle, 0f) * Vector3.forward * far + Vector3.up * 0.7f;
                if (IsClear(eye, at)) return true;
            }
        eye = Vector3.zero;
        return false;
    }

    IEnumerator Take()
    {
        isTaking = true;
        // Only the newest: more than one can come in at the same time.
        shown = State.Taken;
        AlbumShot shot = State.Shots.Find(s => s.Number == State.Taken);
        if (shot.Number == 0)
        {
            isTaking = false;
            yield break;
        }
        isFlash = shot.IsTourist;
        Vector3 way = shot.At - shot.Eye;
        // Nobody holds it straight.
        Lens.transform.SetPositionAndRotation(shot.Eye, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, shot.Number * 37 % 13 - 6f));
        Lens.fieldOfView = Mathf.Clamp(2f * Mathf.Atan2(1.25f, way.magnitude) * Mathf.Rad2Deg, 24f, 68f);
        Flash.transform.position = shot.Eye;
        if (isFlash)
        {
            flashing = FlashTime;
            Mixer.Here.Play("Camera flash", shot.Eye, 0.7f);
        }
        Lens.enabled = true;
        yield return new WaitForEndOfFrame();
        Lens.enabled = false;
        // Without depth, and only for what is still in the album.
        var picture = new RenderTexture(Wide, High, 0) { name = "Picture" };
        Graphics.Blit(film, picture);
        pictures[shot.Number] = picture;
        foreach (int number in new List<int>(pictures.Keys))
        {
            if (State.Shots.Exists(s => s.Number == number)) continue;
            Free(pictures[number]);
            pictures.Remove(number);
        }
        isTaking = false;
    }

    // Only this camera sees the head of whoever plays here, the light of nobody, and rooms that are far away.
    void Before(ScriptableRenderContext context, Camera camera)
    {
        if (camera != Lens) return;
        head = Stage.Chain.Bodies[Me].Gait.Walker.Head.GetComponentsInChildren<Renderer>();
        headWas = Array.ConvertAll(head, r => r.shadowCastingMode);
        foreach (Renderer part in head) part.shadowCastingMode = ShadowCastingMode.On;
        foreach (Vector3 place in new[] { Lens.transform.position, Lens.transform.position + Lens.transform.forward * 3f })
        {
            int room = Rooms.At(rooms, place + Vector3.down * 1.2f);
            if (room < 0 || rooms[room].IsShown) continue;
            rooms[room].Show(true);
            opened.Add(rooms[room]);
        }
        Flash.enabled = true;
    }

    void After(ScriptableRenderContext context, Camera camera)
    {
        if (camera != Lens) return;
        for (int i = 0; i < head.Length; i++) head[i].shadowCastingMode = headWas[i];
        foreach (Room room in opened) room.Show(false);
        opened.Clear();
        if (!isFlash) Flash.enabled = false;
    }

    // After a round or at the end of the story. Whoever has nothing to look at goes on at once.
    public void Open(Action closed)
    {
        if (pages != null) return;
        if (State.Shots.Count == 0) closed();
        else pages = AlbumPages.Open(this, closed);
    }

    // For the next round.
    public void Forget()
    {
        if (!Decides) return;
        State.Shots.Clear();
        Array.Clear(State.Counts, 0, State.Counts.Length);
        Changed();
    }

    // Only when somebody asks for it. Gives the folder.
    public string Save()
    {
        string folder = Path.Combine(Application.persistentDataPath, "Album", DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"));
        Directory.CreateDirectory(folder);
        var page = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        RenderTexture before = RenderTexture.active;
        for (int i = 0; i < State.Shots.Count; i++)
        {
            if (!pictures.TryGetValue(State.Shots[i].Number, out RenderTexture picture)) continue;
            RenderTexture.active = picture;
            page.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
            page.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"{i + 1:00} {State.Shots[i].What}.png"), page.EncodeToPNG());
        }
        RenderTexture.active = before;
        Object.Destroy(page);
        return folder;
    }
}

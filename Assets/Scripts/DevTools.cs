using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The rows of the menu that belong to no system of the game: camera, lamps, air, time, network and pictures.
public class DevTools : MonoBehaviour
{
    readonly HashSet<Object> known = new HashSet<Object>();
    readonly Dictionary<UniversalRenderPipelineAsset, float> scales = new Dictionary<UniversalRenderPipelineAsset, float>();
    List<Canvas> hidden;
    DevLamps lamps;
    NetworkManager net;
    float scale = 1f;
    int delay, loss;

    // The camera of the game, also while the free camera is on.
    static Camera Main => DevCamera.From != null ? DevCamera.From : Camera.main;

    void Awake()
    {
        lamps = gameObject.AddComponent<DevLamps>();
        gameObject.AddComponent<DevHold>();
        gameObject.AddComponent<DevShow>();
        gameObject.AddComponent<DevLines>();
        SceneManager.sceneLoaded += Look;

        Tune.Slider("Time/Time scale", () => Time.timeScale, v => Time.timeScale = v, 0f, 4f, null, false);
        Tune.Toggle("Rooms/Show collision boxes", () => DevLines.IsSolid, v => DevLines.IsSolid = v, null, false);

        Tune.Toggle("Look/Show fps and triangles", () => DevShow.IsOn, v => DevShow.IsOn = v, null, false);
        string[] levels = QualitySettings.names;
        Tune.Choice("Look/Quality level", levels, QualitySettings.GetQualityLevel, SetLevel, null, false);
        // A share of what the quality level asks for.
        Tune.Slider("Look/Render scale", () => scale, SetScale, 0.25f, 2f, null, false);
        Tune.Toggle("Look/Free camera", () => DevCamera.From != null, DevCamera.Turn, null, false);
        Tune.Text("Look/Free camera keys", () => "WASD, E up, Q down, Shift fast");
        Tune.Button("Look/Player to free camera", () => { if (DevCamera.From != null) GoTo(DevCamera.View.transform.position, DevCamera.View.transform.eulerAngles.y); });
        Tune.Toggle("Look/Hide the game's screen", () => hidden != null, HideScreen, null, false);
        Tune.Button("Look/Screenshot", () => StartCoroutine(Picture()));
        StartCoroutine(Watch());
    }

    void OnDestroy() => SceneManager.sceneLoaded -= Look;

    void Look(Scene scene, LoadSceneMode mode) => Scan();

    // Rooms and players can come later. As long as nothing is changed there is nothing to do for them.
    IEnumerator Watch()
    {
        var second = new WaitForSecondsRealtime(1f);
        while (true)
        {
            yield return second;
            if (Tune.Changed > 0) Scan();
        }
    }

    // Looks what is in the scenes now, and makes rows for it.
    public void Scan()
    {
        Light[] lights = FindObjectsByType<Light>();
        Volume[] volumes = FindObjectsByType<Volume>();
        Air[] airs = FindObjectsByType<Air>();
        Camera eye = Main;
        NetworkManager manager = NetworkManager.Singleton;
        var now = new HashSet<Object>(lights.Cast<Object>().Concat(volumes).Concat(airs));
        if (eye != null) now.Add(eye);
        if (manager != null) now.Add(manager);
        if (known.SetEquals(now)) return;
        known.Clear();
        known.UnionWith(now);
        Tune.Drop(this);
        if (eye != null) AddEye(eye);
        foreach (var same in volumes.Where(v => v.sharedProfile != null).GroupBy(v => $"{Clean(v.gameObject.scene.name)} {Clean(v.name)}")) AddVolumes($"Light/{same.Key}", same.Select(v => v.profile).ToArray());
        foreach (var same in airs.GroupBy(a => $"{Clean(a.gameObject.scene.name)} {Clean(a.name)}")) AddAirs($"Light/{same.Key}", same.ToArray());
        foreach (var same in lights.OrderBy(l => l.name, StringComparer.Ordinal).GroupBy(l => $"Light/Lamps of {Clean(l.transform.parent != null ? l.transform.parent.name : l.gameObject.scene.name)}/{Clean(l.name)}")) AddLamps(same.Key, same);
        if (manager != null) AddNetwork(manager);
        if (SceneManager.GetSceneByName("Hall").isLoaded) AddHall();
    }

    // A name with a slash would make a group of its own.
    static string Clean(string name) => name.Replace("(Clone)", "").Replace('/', ' ').Trim();

    void AddEye(Camera eye)
    {
        var data = eye.GetUniversalAdditionalCameraData();
        Tune.Slider("Player/Field of view", () => eye.fieldOfView, v => eye.fieldOfView = v, 30f, 120f, this);
        Tune.Toggle("Light/Shadows", () => data.renderShadows, v => data.renderShadows = v, this, false);
    }

    void AddVolumes(string name, VolumeProfile[] profiles)
    {
        void Row<T>(string label, Func<T, VolumeParameter<float>> of, float min, float max) where T : VolumeComponent
        {
            var all = new List<VolumeParameter<float>>();
            foreach (VolumeProfile profile in profiles)
                if (profile.TryGet(out T effect)) all.Add(of(effect));
            if (all.Count > 0) Tune.Slider($"{name}/{label}", () => all[0].value, v => all.ForEach(p => p.Override(v)), min, max, this);
        }
        Row<ColorAdjustments>("Exposure", c => c.postExposure, -5f, 5f);
        Row<ColorAdjustments>("Saturation", c => c.saturation, -100f, 100f);
        Row<ColorAdjustments>("Contrast", c => c.contrast, -100f, 100f);
        Row<Bloom>("Bloom", b => b.intensity, 0f, 5f);
        Row<Bloom>("Bloom from", b => b.threshold, 0f, 5f);
        Row<Vignette>("Vignette", v => v.intensity, 0f, 1f);
    }

    void AddAirs(string name, Air[] airs) => Tune.Slider($"{name}/Fog density", () => airs[0].Density, v =>
    {
        foreach (Air air in airs)
        {
            air.Density = v;
            air.Set();
        }
    }, 0f, Mathf.Max(0.1f, airs[0].Density * 4f), this);

    void AddLamps(string name, IEnumerable<Light> lights)
    {
        DevLamps.Group group = lamps.Take(name, lights);
        Tune.Slider($"{name} power", () => group.Power, v => { group.Power = v; lamps.enabled = true; }, 0f, 5f, this);
        Tune.Color($"{name} colour", () => group.Color, v => { group.Color = v; lamps.enabled = true; }, this);
    }

    void AddHall()
    {
        void Place(string name, float x, float y, float z, float turn) => Tune.Button($"Rooms/Great hall/{name}", () => GoTo(new Vector3(x, y, z), turn), this);
        Place("Front door", 0f, 0f, 1.1f, 0f);
        Place("Foot of the stairs", 0f, 0f, 11.5f, 0f);
        Place("Top of the stairs", 0f, 5.4f, 23f, 180f);
        Place("Gallery left", -11.7f, 5.4f, 10f, 90f);
        Place("Gallery right", 11.7f, 5.4f, 10f, -90f);
        Place("Reception", -7f, 0f, 15f, -90f);
        Place("Below the landing", 0f, 0f, 22.5f, 0f);
    }

    // Puts the player of this computer somewhere, just above the floor. Turn in degrees.
    public static void GoTo(Vector3 place, float turn)
    {
        Player player = DevHold.Mine;
        if (player == null)
        {
            Debug.LogWarning("Nobody to put there: no player listens to this keyboard now.");
            return;
        }
        player.Place(place + Vector3.up * 0.05f, turn, 0f);
    }

    void AddNetwork(NetworkManager manager)
    {
        if (net != manager)
        {
            net = manager;
            manager.OnServerStarted += Disturb;
            manager.OnClientStarted += Disturb;
        }
        Tune.Text("Network/Host", () => !manager.IsListening ? "not connected" : manager.IsHost ? "this computer" : manager.IsServer ? "this computer, without a player" : "another computer", this);
        Tune.Text("Network/Players", () => !manager.IsListening ? "-" : manager.IsServer ? $"{manager.ConnectedClientsIds.Count}, you are number {manager.LocalClientId}" : $"you are number {manager.LocalClientId}", this);
        Tune.Text("Network/There and back", () => manager.IsConnectedClient && !manager.IsServer ? $"{manager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId)} ms" : "-", this);
        // For what this computer sends and what it gets.
        Tune.Slider("Network/Delay each way (ms)", () => delay, v => { delay = Mathf.RoundToInt(v); Disturb(); }, 0f, 500f, this, false);
        Tune.Slider("Network/Loss (%)", () => loss, v => { loss = Mathf.RoundToInt(v); Disturb(); }, 0f, 50f, this, false);
    }

    // The transport has this part only in the editor and in development builds.
    void Disturb()
    {
        if (net == null || !net.IsListening || !(net.NetworkConfig.NetworkTransport is UnityTransport transport)) return;
        NetworkDriver driver = transport.GetNetworkDriver();
        if (!driver.IsCreated) return;
        NetworkSettings settings = driver.CurrentSettings;
        SimulatorUtility.Parameters line = settings.GetSimulatorStageParameters();
        (line.Mode, line.PacketDelayMs, line.PacketDropPercentage) = (delay > 0 || loss > 0 ? ApplyMode.AllPackets : ApplyMode.Off, delay, loss);
        driver.ModifySimulatorStageParameters(line);
    }

    void SetLevel(int level)
    {
        float wanted = scale;
        SetScale(1f);
        QualitySettings.SetQualityLevel(level, true);
        SetScale(wanted);
    }

    // It is written into the settings of the project, so what it was is remembered.
    void SetScale(float share)
    {
        scale = share;
        UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
        if (!scales.TryGetValue(asset, out float own)) scales[asset] = own = asset.renderScale;
        asset.renderScale = own * share;
    }

    void HideScreen(bool isHidden)
    {
        if (isHidden == (hidden != null)) return;
        if (isHidden)
        {
            hidden = FindObjectsByType<Canvas>().Where(c => c.enabled && !c.transform.IsChildOf(transform)).ToList();
            hidden.ForEach(c => c.enabled = false);
            return;
        }
        foreach (Canvas canvas in hidden)
            if (canvas != null) canvas.enabled = true;
        hidden = null;
    }

    IEnumerator Picture()
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tuning", "Shots"));
        Directory.CreateDirectory(folder);
        DevMenu.Hide(true);
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{DateTime.Now:yyyy-MM-dd HH-mm-ss}.png"));
        // The picture is made at the end of the frame.
        yield return null;
        DevMenu.Hide(false);
    }
}

// Makes groups of lamps weaker or stronger, on top of what the game itself does with them.
[DefaultExecutionOrder(1000)]
public class DevLamps : MonoBehaviour
{
    public class Group
    {
        public float Power = 1f;
        public Color Color, First;

        // As far as the colour can be read back from the menu.
        bool HasColor => Mathf.Abs(Color.r - First.r) + Mathf.Abs(Color.g - First.g) + Mathf.Abs(Color.b - First.b) > 0.01f;
        public bool IsChanged => Power != 1f || HasColor;
        public Color Tint(Color own) => HasColor ? new Color(own.r * Color.r / Mathf.Max(0.004f, First.r), own.g * Color.g / Mathf.Max(0.004f, First.g), own.b * Color.b / Mathf.Max(0.004f, First.b)) : own;
    }

    class Lamp
    {
        public Light Light;
        public Group Group;
        // Own is what the game made of it, set what stands there now because of the menu.
        public float Power, SetPower = float.NaN;
        public Color Color, SetColor = new Color(float.NaN, 0f, 0f);
    }

    readonly Dictionary<string, Group> groups = new Dictionary<string, Group>();
    readonly Dictionary<Light, Lamp> lamps = new Dictionary<Light, Lamp>();

    void Awake() => enabled = false;

    public Group Take(string name, IEnumerable<Light> lights)
    {
        foreach (Light gone in lamps.Keys.Where(l => l == null).ToList()) lamps.Remove(gone);
        if (!groups.TryGetValue(name, out Group group))
        {
            Color first = lights.First().color;
            groups[name] = group = new Group { Color = first, First = first };
        }
        foreach (Light light in lights)
            if (!lamps.ContainsKey(light)) lamps[light] = new Lamp { Light = light, Group = group };
        return group;
    }

    // Whatever differs from what was put there last came from the game.
    void LateUpdate()
    {
        foreach (Lamp lamp in lamps.Values)
        {
            Light light = lamp.Light;
            if (light == null) continue;
            if (light.intensity != lamp.SetPower) lamp.Power = light.intensity;
            if (light.color != lamp.SetColor) lamp.Color = light.color;
            light.intensity = lamp.Power * lamp.Group.Power;
            light.color = lamp.Group.Tint(lamp.Color);
            (lamp.SetPower, lamp.SetColor) = (light.intensity, light.color);
        }
        // One last round after everything is back.
        enabled = groups.Values.Any(g => g.IsChanged);
    }
}

// Keeps the player standing while the menu is open or the free camera flies.
[DefaultExecutionOrder(-1000)]
public class DevHold : MonoBehaviour
{
    static DevHold me;
    readonly List<Player> held = new List<Player>();

    void Awake() => (me, enabled) = (this, false);

    // The one that listens to this keyboard, or would do so without the menu.
    public static Player Mine => me.held.FirstOrDefault(p => p != null) ?? FindObjectsByType<Player>().FirstOrDefault(p => p.HasControl);

    public static void Refresh()
    {
        // When the game stops the camera can go later than this.
        if (me == null) return;
        me.enabled = DevMenu.IsOpen || DevCamera.From != null;
        if (me.enabled) me.Hold();
        else me.LetGo();
    }

    // Also whoever gets control in the meantime.
    void Hold()
    {
        foreach (Player player in FindObjectsByType<Player>())
        {
            if (!player.HasControl) continue;
            player.HasControl = false;
            if (!held.Contains(player)) held.Add(player);
        }
    }

    void LetGo()
    {
        foreach (Player player in held)
            if (player != null) player.HasControl = true;
        held.Clear();
    }

    void Update()
    {
        Hold();
        // Still falls, and still stands up.
        foreach (Player player in held)
            if (player != null) player.Move(Vector2.zero, false, false, Time.deltaTime);
    }
}

// Flies through everything. Only while the menu is shut, because then the mouse is free for looking.
public class DevCamera : MonoBehaviour
{
    const float Slow = 4f, Fast = 14f, Sensitivity = 0.09f;

    // The camera of the game that it stands in for.
    public static Camera From { get; private set; }
    public static Camera View { get; private set; }

    float turn, up;

    public static void Turn(bool isOn)
    {
        if (isOn == (From != null)) return;
        if (isOn)
        {
            if (Camera.main == null) return;
            From = Camera.main;
            View = new GameObject("Free camera").AddComponent<Camera>();
            View.CopyFrom(From);
            UniversalAdditionalCameraData own = From.GetUniversalAdditionalCameraData(), data = View.GetUniversalAdditionalCameraData();
            (data.renderPostProcessing, data.antialiasing, data.antialiasingQuality, data.renderShadows) = (own.renderPostProcessing, own.antialiasing, own.antialiasingQuality, own.renderShadows);
            View.transform.SetPositionAndRotation(From.transform.position, From.transform.rotation);
            var free = View.gameObject.AddComponent<DevCamera>();
            (free.turn, free.up) = (From.transform.eulerAngles.y, Mathf.DeltaAngle(From.transform.eulerAngles.x, 0f));
            From.enabled = false;
        }
        else
        {
            From.enabled = true;
            Destroy(View.gameObject);
            (From, View) = (null, null);
        }
        DevHold.Refresh();
    }

    // Gone with its scene.
    void OnDestroy()
    {
        if (View != null && View.gameObject != gameObject) return;
        if (From != null) From.enabled = true;
        (From, View) = (null, null);
        DevHold.Refresh();
    }

    void Update()
    {
        if (DevMenu.IsOpen) return;
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
        Vector2 look = Mouse.current.delta.ReadValue() * Sensitivity;
        (turn, up) = (turn + look.x, Mathf.Clamp(up + look.y, -89f, 89f));
        transform.rotation = Quaternion.Euler(-up, turn, 0f);
        Keyboard keys = Keyboard.current;
        float Axis(Key less, Key more) => (keys[more].isPressed ? 1f : 0f) - (keys[less].isPressed ? 1f : 0f);
        Vector3 way = transform.rotation * new Vector3(Axis(Key.A, Key.D), 0f, Axis(Key.S, Key.W)) + Vector3.up * Axis(Key.Q, Key.E);
        transform.position += Vector3.ClampMagnitude(way, 1f) * ((keys.shiftKey.isPressed ? Fast : Slow) * Time.unscaledDeltaTime);
    }
}

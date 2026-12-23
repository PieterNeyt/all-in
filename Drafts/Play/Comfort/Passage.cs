using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// From one part to the next without a loading screen: the eyes shut, a door falls shut, stone drags, and meanwhile the next scene loads.
// With two it opens the eyes on both computers at the same moment. It outlives the scenes; a voice from the other computer does too.
public class Passage : MonoBehaviour
{
    const float Shutting = 0.45f, Opening = 1.5f, StoneLoud = 0.5f, Half = 420f;

    public AudioClip Door, Stone;

    static Passage here;

    AudioSource door, stone;
    Image dark;
    readonly RectTransform[] lids = new RectTransform[2];
    AsyncOperation held;
    bool isEverybodyThere;
    // How long the word that everybody is there still travels to the other computer.
    float travels;
    float shut;

    // From the first moment of the dark until the eyes begin to open. A part begins its story after Through.
    public static bool IsShut { get; private set; }
    public static WaitUntil Through => new WaitUntil(() => !IsShut);

    static Passage Here => here != null ? here : here = Instantiate(Resources.Load<Passage>("Passage"));

    // Alone, or back to the menu.
    public static void Go(string scene)
    {
        AsyncOperation load = SceneManager.LoadSceneAsync(scene);
        if (load == null) throw new ArgumentException($"There is no scene {scene} in the build.");
        Here.Pass(load, scene, false);
    }

    // For both computers, each time the network starts.
    public static void Watch(NetworkManager manager)
    {
        NetworkSceneManager scenes = manager.SceneManager;
        scenes.OnLoad += (who, scene, _, load) => { if (who == manager.LocalClientId) Here.Pass(load, scene, true); };
        scenes.OnLoadEventCompleted += (_, _, _, _) => Here.Come(manager.IsServer && manager.ConnectedClientsIds.Count > 1 ? Session.Now.Travel : 0f);
        // Somebody who comes in later waits for nobody.
        scenes.OnSynchronizeComplete += who => { if (who == manager.LocalClientId) Here.Come(0f); };
    }

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        Transform canvas = Paper.Screen("Dark", 900).transform;
        canvas.SetParent(transform, false);
        dark = Paper.Block("Dark", canvas, Vector2.zero, new Vector2(4000f, 2000f), Color.black);
        dark.raycastTarget = true;
        for (int i = 0; i < 2; i++) lids[i] = Paper.Block("Lid", canvas, Vector2.zero, new Vector2(4000f, Half * 2f), Color.black).rectTransform;
        (door, stone) = (Source(), Source());
        (stone.clip, stone.loop) = (Stone, true);
        Show(0f);
    }

    AudioSource Source()
    {
        var source = gameObject.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.ignoreListenerPause, source.priority) = (false, 0f, true, 0);
        return source;
    }

    void Pass(AsyncOperation load, string scene, bool isTogether)
    {
        StopAllCoroutines();
        // Whatever was chosen cannot be chosen a second time.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        // Two scenes in a row, because the other computer went away: the first one must not stay in the way.
        if (held != null) held.allowSceneActivation = true;
        (held, isEverybodyThere, IsShut) = (load, !isTogether, true);
        load.allowSceneActivation = false;
        // The film has its own silence, and the hall its own slam.
        bool isHeard = Chapters.IndexOf(scene) > 1;
        StartCoroutine(Cross(isHeard));
    }

    void Come(float travel) => (isEverybodyThere, travels) = (true, travel);

    IEnumerator Cross(bool isHeard)
    {
        foreach (Player player in FindObjectsByType<Player>()) player.HasControl = false;
        if (isHeard)
        {
            door.PlayOneShot(Door);
            stone.volume = 0f;
            stone.Play();
        }
        for (; shut < 1f; shut += Time.unscaledDeltaTime / Shutting)
        {
            Show(shut);
            yield return null;
        }
        shut = 1f;
        Show(1f);
        // One frame that is really black, because the next one can last long.
        yield return null;
        held.allowSceneActivation = true;
        while (!held.isDone)
        {
            stone.volume = Mathf.MoveTowards(stone.volume, StoneLoud, Time.unscaledDeltaTime);
            yield return null;
        }
        held = null;
        while (!isEverybodyThere) yield return null;
        yield return new WaitForSecondsRealtime(travels);
        // The first frames of a scene are slow and would eat the opening.
        yield return null;
        yield return null;
        IsShut = false;
        for (; shut > 0f; shut -= Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Opening)
        {
            stone.volume = Mathf.Min(stone.volume, shut * StoneLoud);
            Show(shut);
            yield return null;
        }
        shut = 0f;
        Show(0f);
        stone.Stop();
    }

    // 1 is shut. The lids go apart while the dark gets thinner; whoever wants a calm picture only gets the second.
    void Show(float now)
    {
        dark.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, now * 1.4f));
        float apart = Settings.CalmCamera.IsOn ? 1f : Mathf.SmoothStep(1f, 0f, now);
        for (int i = 0; i < 2; i++)
        {
            lids[i].anchoredPosition = new Vector2(0f, (i == 0 ? 1f : -1f) * Half * (1f + apart));
            lids[i].gameObject.SetActive(now > 0f);
        }
        dark.gameObject.SetActive(now > 0f);
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => (here, IsShut) = (null, false);
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Shows on every machine what the story decided: words, doors, darkness. Compares with what it showed before.
public class Stage : MonoBehaviour
{
    public Teller Story;
    public Chain Chain;
    public Text Words;
    public Image Box, Black;
    public AudioSource Bangs; // on the door of the friends
    public Door Flung; // the one he runs through, only where he does
    public AudioSource[] Room; // the sounds of the castle that stop when it holds its breath

    // On a screen that is 720 high: the words stay in the lowest strip, whatever their size, and never reach the middle.
    const float Widest = 860f, Lowest = -346f, Around = 12f;
    // Between two who are brought along.
    const float Beside = 1f;

    // Everybody came in with a place of their own: the first beginning does not move them.
    [NonSerialized] public bool Stays;

    StoryState shown = new StoryState { Chapter = (Chapter)(-1) };
    Player held;
    bool isOpenFlung;
    Line line;
    float since;

    void Start() => Mixer.Here.Airs = Room;

    void OnEnable() => StoryLinks.Chatted += Read;

    void OnDisable() => StoryLinks.Chatted -= Read;

    void Update()
    {
        StoryState now = Story.State;
        if (now.Jumps != shown.Jumps && !Stays) Put(Story.StartsAt);
        if (now.Jumps != shown.Jumps) Stays = false;
        if (now.AreFriendsBanging && !shown.AreFriendsBanging) Bangs.Play();
        if (!now.AreFriendsBanging && shown.AreFriendsBanging) Bangs.Stop();
        if (now.Blinks != shown.Blinks) StartCoroutine(Blink());
        if (now.IsHeld != shown.IsHeld) Hold(now.IsHeld);
        for (int i = 0; i < Story.Players.Count; i++) if ((now.Fetched & ~shown.Fetched & 1 << i) != 0) StartCoroutine(Bring(i, now.FetchAt, now.FetchTurn));
        if (now.IsTied && !shown.IsTied) Chain.Attach();
        if (!now.IsTied && shown.IsTied)
        {
            Chain.Release();
            Chain.Clear();
        }
        if (now.Tugs != shown.Tugs) Chain.Tug(Story.Players[0]);
        if (now.Chapter != shown.Chapter) StoryLinks.Begin(now.Chapter);
        if (now.Chapter == Chapter.End && shown.Chapter != Chapter.End) StoryLinks.End();
        if (now.Spoken != shown.Spoken) Say(now);
        if (Flung != null) Fling(now.IsDoorFlung);
        if (now.IsHostRunning && !shown.IsHostRunning) Mixer.Here.Sting("He runs");
        Mixer.Here.Danger = Story.Dread;
        if (now.IsHushed) Mixer.Here.Hold(0.5f);
        shown = now;
        Write();
    }

    // A body of another computer is put right again by that computer.
    void Put(Transform start)
    {
        for (int i = 0; i < Story.Players.Count; i++) Story.Players[i].Place(start.position + start.right * (i * 1.1f), start.eulerAngles.y, 0f);
    }

    // Every computer moves only the bodies that it walks itself; whoever sits behind it sees a blink.
    IEnumerator Bring(int i, Vector3 at, float turn)
    {
        Player player = Story.Players[i];
        if (player.TryGetComponent(out RemoteBody _)) yield break;
        if (player == NetStage.Now.Me)
        {
            if (!Black.enabled) StartCoroutine(Blink());
            yield return new WaitForSeconds(Teller.BlinkShut);
        }
        player.Place(at + Quaternion.Euler(0f, turn, 0f) * Vector3.right * ((i - 0.5f) * Beside), turn, 0f);
    }

    // The door itself is told by the host; how hard it goes, open and shut again, is for this computer.
    void Fling(bool isFlung)
    {
        if (isFlung && Flung.Now.IsOpen)
        {
            if (!isOpenFlung) Mixer.Here.Play("Door flies open", Flung.transform.position + Vector3.up * 1.5f);
            isOpenFlung = true;
            Flung.Hurry();
        }
        else if (isOpenFlung && Flung.IsShut)
        {
            isOpenFlung = false;
            Slam();
        }
    }

    void Slam() => Mixer.Here.Play("Door slams", Flung.transform.position + Vector3.up * 1.5f);

    // Only the body that is played here listens to the keyboard.
    void Hold(bool isHeld)
    {
        if (isHeld) held = Story.Players.Find(p => p.HasControl);
        if (held != null) held.HasControl = !isHeld;
    }

    // Also with the subtitles off.
    public bool IsSaying => line.Text != null && since < line.Shown;

    void Say(StoryState now)
    {
        Lines.Entry entry = Lines.All[now.Line];
        StoryLinks.Speak(entry.Who);
        Voice.Of(entry.Who).Say(entry, now.Variant, now.MouthStops);
        Read(entry, now.Variant);
    }

    public void Read(Lines.Entry entry, int variant)
    {
        (line, since) = (entry.Say(variant), 0f);
        Words.fontSize = Settings.SubtitleFont;
        Words.text = Told(line.Text.Length);
        Words.rectTransform.sizeDelta = new Vector2(Widest, 100f);
        var size = new Vector2(Mathf.Min(Widest, Words.preferredWidth), Words.preferredHeight);
        Words.rectTransform.sizeDelta = new Vector2(Widest, size.y);
        Box.rectTransform.sizeDelta = size + new Vector2(4f, 1f) * Around;
        Words.rectTransform.anchoredPosition = Box.rectTransform.anchoredPosition = new Vector2(0f, Lowest + (size.y + Around) / 2f);
    }

    string Told(int letters) => $"<size=18><color={Plan.Colors[(int)line.Who]}>{Plan.Names[(int)line.Who]}</color></size>\n{line.Text.Substring(0, letters)}<color=#00000000>{line.Text.Substring(letters)}</color>";

    // As in the opening: the rest of the sentence is already there, unseen, so nothing jumps.
    void Write()
    {
        bool isShown = Settings.Subtitles.IsOn && line.Text != null && since < line.Shown;
        Words.enabled = Box.enabled = isShown;
        since += Time.deltaTime;
        if (!isShown) return;
        Reading.May(Claim.Speech);
        int letters = Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length);
        Words.text = Told(letters);
    }

    // The candles go out for a moment. Once, never a flicker.
    IEnumerator Blink()
    {
        float all = Story.BlinkLasts;
        Black.enabled = true;
        for (float t = 0f; t < all; t += Time.deltaTime)
        {
            Black.color = new Color(0f, 0f, 0f, Mathf.Min(t / Teller.BlinkShut, (all - t) / Teller.BlinkOpens));
            yield return null;
        }
        Black.enabled = false;
    }
}

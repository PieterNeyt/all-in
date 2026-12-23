using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Shows on every machine what the story decided: words, doors, darkness. Compares with what it showed before.
public class Stage : MonoBehaviour
{
    public Story Story;
    public Chain Chain;
    public Text Words;
    public Image Box, Black;
    public AudioSource Bangs; // on the door of the friends
    public AudioSource[] Room; // the sounds of the castle that stop when it holds its breath

    StoryState shown = new StoryState { Chapter = (Chapter)(-1) };
    float[] volumes;
    Player held;
    Line line;
    float since;

    void Awake() => volumes = Array.ConvertAll(Room, r => r.volume);

    void OnEnable() => StoryLinks.Chatted += Read;

    void OnDisable() => StoryLinks.Chatted -= Read;

    void Update()
    {
        StoryState now = Story.State;
        if (now.Jumps != shown.Jumps) Put(Story.Starts[(int)now.Chapter]);
        if (now.AreFriendsShutIn != shown.AreFriendsShutIn) foreach (INpc friend in StoryLinks.Friends) Voice.Of(friend.Who).Door.enabled = now.AreFriendsShutIn;
        if (now.AreFriendsBanging && !shown.AreFriendsBanging) Bangs.Play();
        if (!now.AreFriendsBanging && shown.AreFriendsBanging) Bangs.Stop();
        if (now.Blinks != shown.Blinks) StartCoroutine(Blink());
        if (now.IsHeld != shown.IsHeld) Hold(now.IsHeld);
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
        for (int i = 0; i < Room.Length; i++) Room[i].volume = Mathf.MoveTowards(Room[i].volume, now.IsHushed ? 0f : volumes[i], volumes[i] * Time.deltaTime / 1.5f);
        shown = now;
        Write();
    }

    // A body of another computer is put right again by that computer.
    void Put(Transform start)
    {
        for (int i = 0; i < Story.Players.Count; i++) Story.Players[i].Place(start.position + start.right * (i * 1.1f), start.eulerAngles.y, 0f);
    }

    // Only the body that is played here listens to the keyboard.
    void Hold(bool isHeld)
    {
        if (isHeld) held = Story.Players.Find(p => p.HasControl);
        if (held != null) held.HasControl = !isHeld;
    }

    void Say(StoryState now)
    {
        Lines.Entry entry = Lines.All[now.Line];
        StoryLinks.Speak(entry.Who);
        Voice.Of(entry.Who).Say(entry, now.Variant, now.MouthStops);
        Read(entry, now.Variant);
    }

    void Read(Lines.Entry entry, int variant) => (line, since) = (entry.Say(variant), 0f);

    // As in the opening: the rest of the sentence is already there, unseen, so nothing jumps.
    void Write()
    {
        bool isShown = Settings.Subtitles.IsOn && line.Text != null && since < line.Length + 0.7f;
        Words.enabled = Box.enabled = isShown;
        since += Time.deltaTime;
        if (!isShown) return;
        int letters = Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length);
        Words.fontSize = Settings.SubtitleFont;
        Words.text = $"<size=17><b><color={Plan.Colors[(int)line.Who]}>{Plan.Names[(int)line.Who]}</color></b></size>\n{line.Text.Substring(0, letters)}<color=#00000000>{line.Text.Substring(letters)}</color>";
    }

    // The candles go out for a moment. Once, never a flicker.
    IEnumerator Blink()
    {
        const float All = Story.BlinkBlack + Story.BlinkOpens;
        Black.enabled = true;
        for (float t = 0f; t < All; t += Time.deltaTime)
        {
            Black.color = new Color(0f, 0f, 0f, Mathf.Min(t / Story.BlinkShut, (All - t) / Story.BlinkOpens));
            yield return null;
        }
        Black.enabled = false;
    }
}

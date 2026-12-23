using System;
using System.Collections.Generic;
using UnityEngine;

// One picture as plain data. Every computer takes it with its own camera, so no picture ever goes over the line.
[Serializable]
public struct AlbumShot
{
    public int Number;
    public Moment What;
    public Speaker Who;
    // Where the camera is, and what it looks at.
    public Vector3 Eye, At;
    // Otherwise nobody took it.
    public bool IsTourist;
    public int Words;
    public float Worth;
}

[Serializable]
public class AlbumState
{
    public List<AlbumShot> Shots = new List<AlbumShot>();
    // How often everything happened, in the order of Moment, also when there is no picture of it.
    public int[] Counts = new int[Enum.GetValues(typeof(Moment)).Length];
    // Only goes up.
    public int Taken;
}

// Which moments are worth a picture, what is written below it, and what the tourist thinks of the hotel. No scene and no network, so it can be tried without Unity.
public class AlbumRules
{
    public const int Most = 12;
    public static float Apart = 14f, Again = 50f;

    public readonly AlbumState Now;
    readonly Dictionary<Moment, float> last = new Dictionary<Moment, float>();
    readonly Dictionary<Moment, int> words = new Dictionary<Moment, int>();
    float lastShot = float.NegativeInfinity;

    public AlbumRules(AlbumState now) => Now = now;

    public static float WorthOf(Moment what) => what switch
    {
        Moment.Caught => 1f,
        Moment.HostBehind => 0.9f,
        Moment.Fallen => 0.85f,
        Moment.StaredAt => 0.8f,
        Moment.Lifted => 0.6f,
        Moment.BothJumped => 0.5f,
        Moment.Hidden => 0.45f,
        _ => 0.4f,
    };

    // Something happened. Whether there is room for it in the album.
    public bool IsWorth(Moment what, float time)
    {
        Now.Counts[(int)what]++;
        if (time - lastShot < Apart || last.TryGetValue(what, out float before) && time - before < Again) return false;
        return Now.Shots.Count < Most || Now.Shots[Worst()].Worth < Worth(what);
    }

    // The fifth fall is less of a surprise than the first.
    float Worth(Moment what) => WorthOf(what) * Mathf.Pow(0.8f, Now.Shots.FindAll(s => s.What == what).Count);

    int Worst()
    {
        int worst = 0;
        for (int i = 1; i < Now.Shots.Count; i++)
            if (Now.Shots[i].Worth < Now.Shots[worst].Worth) worst = i;
        return worst;
    }

    public void Take(Moment what, Speaker who, Vector3 eye, Vector3 at, bool isTourist, float time)
    {
        float worth = Worth(what);
        if (Now.Shots.Count >= Most) Now.Shots.RemoveAt(Worst());
        words.TryGetValue(what, out int next);
        words[what] = next + 1;
        Now.Shots.Add(new AlbumShot { Number = ++Now.Taken, What = what, Who = who, Eye = eye, At = at, IsTourist = isTourist, Words = next, Worth = worth });
        lastShot = last[what] = time;
    }

    static string NameOf(Speaker who) => who == Speaker.Nerd ? "Desmond" : "Otto";

    static readonly Dictionary<Moment, string[]> captions = new Dictionary<Moment, string[]>
    {
        [Moment.Tugged] = new[] { "{0} is on a leash. So cute.", "Walkies.", "The chain is included in the price.", "{0}, being invited to come along." },
        [Moment.Fallen] = new[] { "{0} trying the carpet.", "Local dance. I think.", "{0} takes a break.", "The floor again. It is a very good floor." },
        [Moment.Caught] = new[] { "{0} meets the staff.", "Room service came to {0}.", "Such a hug. So long, too.", "{0} was asked to stay for dinner." },
        [Moment.StaredAt] = new[] { "Who is that behind {0}? A fan.", "{0} has an admirer.", "Somebody photobombed. Again.", "I did not see him when I took it." },
        [Moment.HostBehind] = new[] { "Our host. {0} has not noticed yet.", "The service here is so close.", "Look behind you, {0}. No, the other behind.", "He always stands like that. Attentive." },
        [Moment.BothJumped] = new[] { "Group jump. Nobody told me.", "They do this when they are happy.", "The floor was moving. They say." },
        [Moment.Hidden] = new[] { "{0} is looking for something. For ten minutes.", "Hide and seek. Nobody is seeking, I think.", "{0} made himself small. For the ceiling." },
        [Moment.Lifted] = new[] { "Two in one coat. Cheaper at breakfast.", "The tower of Otto and Desmond.", "Best view in the house." },
    };

    public static string Caption(AlbumShot shot)
    {
        string[] all = captions[shot.What];
        return string.Format(all[shot.Words % all.Length], NameOf(shot.Who));
    }

    public static string By(AlbumShot shot) => shot.IsTourist ? "Pip" : "Nobody took this one.";

    // He loves everything, so he hardly ever goes below three.
    public static int Stars(AlbumState album) => Mathf.Clamp(5 - (album.Counts[(int)Moment.Caught] > 0 ? 1 : 0) - (album.Counts[(int)Moment.Caught] > 3 ? 1 : 0) - (album.Counts[(int)Moment.Fallen] > 4 ? 1 : 0), 2, 5);

    public static string Review(AlbumState album)
    {
        int Of(Moment what) => album.Counts[(int)what];
        var says = new List<string> { "What a hotel! So authentic. The walls are old and some of them breathe." };
        if (Of(Moment.Caught) > 0) says.Add(Of(Moment.Caught) == 1 ? "The staff is very warm. One of them would not let go." : $"The staff hugged us {Of(Moment.Caught)} times. I took off a star because I was only hugged once.");
        if (Of(Moment.Fallen) > 0) says.Add($"My friends lay on the floor {(Of(Moment.Fallen) == 1 ? "once" : Of(Moment.Fallen) + " times")}. The carpet is lovely.");
        if (Of(Moment.Tugged) > 5) says.Add($"The chain was pulled {Of(Moment.Tugged)} times. It does not ring anything.");
        if (Of(Moment.HostBehind) > 0) says.Add("The host is always right behind you when you need him. Also when you do not.");
        if (Of(Moment.StaredAt) > 0) says.Add("There is a man in some of my pictures. He was not in the room.");
        if (says.Count == 1) says.Add("Nothing happened at all. I would like that in writing.");
        if (says.Count > 5) says.RemoveRange(5, says.Count - 5);
        says.Add("We only wanted to stay one night. We still do.");
        return string.Join(" ", says);
    }
}

// The babble of the characters, a file per line of the plan.
public static class Voices
{
    public static void Main(string[] a)
    {
        TrailerPlan plan = TrailerPlan.Read(a[0]);
        for (int i = 0; i < plan.lines.Count; i++)
        {
            float[] spoken = Babble.Say(TrailerPlan.LineOf(plan.lines[i]), plan.lines[i].text.Length);
            float peak = 0f;
            foreach (float x in spoken) peak = System.Math.Max(peak, System.Math.Abs(x));
            var track = new Track(spoken.Length / (float)Track.Rate);
            track.Add(0f, spoken, 0.7f / peak);
            track.Save(System.IO.Path.Combine(a[1], $"Voice {i + 1}.wav"));
        }
    }
}

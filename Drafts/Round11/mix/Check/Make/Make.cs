using System;
// The makers of the game as they are after FIXES.md, writing to the folder it runs in.
static class Make
{
    static void Main()
    {
        System.IO.Directory.CreateDirectory("Assets/Sounds");
        SoundKit.Batch One() => new SoundKit.Batch(new[] { "all" });
        foreach ((Type who, string what, string of, float peak, float length, float echo, float wet) in new[] { (typeof(DemonSound), "Demon step", "Step", 0.75f, 0.9f, 1.1f, 0.14f), (typeof(NightSound), "Host step", "HostStep", 0.4f, 0.8f, 1f, 0.2f), (typeof(LootSound), "Porcelain breaks", "Porcelain", 0.5f, 2f, 1.8f, 0.25f) })
        {
            var make = (Func<float[]>)Delegate.CreateDelegate(typeof(Func<float[]>), who.GetMethod(of, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
            var batch = One();
            batch.Four(what, peak, () => SoundKit.InRoom(make(), length, echo, wet));
            Console.WriteLine(batch.Report);
        }
    }
}

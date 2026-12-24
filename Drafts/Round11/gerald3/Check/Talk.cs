using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

// 400 games of 10 evenings of 90 seconds over the real rules: how often does a line come back, and does he tell everything.
static class Talk
{
    static readonly List<(string trigger, string text)> all = JsonDocument.Parse(System.IO.File.ReadAllText(Environment.GetCommandLineArgs()[1])).RootElement.GetProperty("lines").EnumerateArray().Select(l => (l.GetProperty("trigger").GetString(), l.GetProperty("text").GetString())).ToList();

    static List<int> Of(string occasion)
    {
        List<int> found = Enumerable.Range(0, all.Count).Where(i => all[i].trigger == "gerald." + occasion).ToList();
        return found.Count > 0 ? found : throw new Exception("no line for " + occasion);
    }

    static float Shown(int line) => Math.Max(1.8f, all[line].text.Length / 13f + 0.5f);

    static void Main()
    {
        for (Good good = Good.Cutlery; good <= Good.Crowbar; good++) Of((Goods.IsLoot(good) ? "sell." : "buy.") + good);
        foreach (string name in new[] { "greet", "idle", "hint", "sell", "buy", "poor", "poor.Dynamite", "poke", "nothing", "all", "alone", "caught", "caught.Driver", "caught.Nerd", "caught.Tourist", "caught.Bro", "rich", "story" }) Of(name);
        var chance = new Random(7);
        int games = 400, said = 0, twice = 0, again = 0, stories = 0, overlap = 0, lookedBack = 0;
        double talked = 0, gap = 0;
        for (int game = 0; game < games; game++)
        {
            var talk = new GeraldWords(Of, Shown, chance);
            int last = -1, earlier = 0;
            var heard = new HashSet<int>();
            for (int night = 1; night <= 10; night++)
            {
                talk.BeginEvening();
                string back = night % 3 == 0 ? "caught.Bro" : night % 4 == 0 ? "all" : null;
                if (back != null) talk.Wish(back, 6f);
                float hush = 40f;
                double end = 0;
                for (float t = 0f; t < 90f; t += 1 / 60f)
                {
                    if ((int)((t + 1 / 60f) / 7f) != (int)(t / 7f) && t < 50f) talk.Wish(chance.Next(5) == 0 ? "poor" : chance.Next(6) == 0 ? "buy.Torch" : "sell." + (Good)chance.Next(1, 20));
                    bool isHushed = !talk.IsTalking && t > hush && t < hush + 4f;
                    int line = talk.Advance(1 / 60f, !isHushed, true, night);
                    if (line < 0) continue;
                    if (t < end) overlap++;
                    end = t + Shown(line);
                    said++;
                    talked += Shown(line);
                    if (line == last) twice++;
                    if (!heard.Add(line)) again++;
                    if (back != null && all[line].trigger == "gerald." + back || back == "caught.Bro" && all[line].trigger == "gerald.caught") lookedBack++;
                    last = line;
                }
            }
            stories += talk.Told;
            earlier += heard.Count;
            gap += earlier;
        }
        Console.WriteLine($"{said / 10f / games:0.0} lines an evening of 90 s, {talked / games / 10 / 90:P0} of the time talking; twice in a row {twice}, one over another {overlap}");
        Console.WriteLine($"in a game of 10 nights {gap / games:0} different lines, {again / (double)said:P0} heard before; story {stories / (double)games:0.0} of {Of("story").Count}; looked back {lookedBack / (double)games:0.0} of 5 nights");
    }
}

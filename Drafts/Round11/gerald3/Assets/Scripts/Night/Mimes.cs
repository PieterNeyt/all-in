// What Gerald does while he says something.
public enum Mime : byte { None, Nod, Shake, Shrug, Lean, Flinch, Stare }

public static class Mimes
{
    // By the trigger of the line.
    public static Mime Of(string trigger)
    {
        switch (trigger)
        {
            case "gerald.sell.EyeJar": case "gerald.sell.Skeleton": case "gerald.sell.GoldClock": case "gerald.buy.Dynamite": case "gerald.all": case "gerald.alone": return Mime.Stare;
            case "gerald.sell.Bust": case "gerald.sell.Doll": case "gerald.sell.MusicBox": case "gerald.poor.Dynamite": case "gerald.poke": return Mime.Flinch;
        }
        switch (trigger.Split('.')[1])
        {
            case "story": case "hint": case "greet": return Mime.Lean;
            case "sell": case "buy": case "rich": return Mime.Nod;
            case "poor": case "caught": return Mime.Shake;
            case "nothing": case "idle": return Mime.Shrug;
            default: return Mime.None;
        }
    }
}

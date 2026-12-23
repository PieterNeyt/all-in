using System.Linq;
public static class SharedMake { public static string All() { (Model.ForFilm, Model.ForBake) = (false, false); return string.Join("\n", Shared.All().Select(p => Model.Report(p, 60000))); } }

using System.Threading.Tasks;

// What trailer.sh asks of the Editor. Everything it does is in Assets/Editor/Trailer.
public static class Trailer
{
    public static string Open(string set) => TrailerSet.Open(set);
    public static string Close() => TrailerSet.Close();
    public static Task<string> Sheet(string folder) => TrailerFilm.Sheet(folder);
    public static Task<string> Record(string ffmpeg, string folder, int width, int height, float finer) => TrailerFilm.Record(ffmpeg, folder, width, height, finer);
}

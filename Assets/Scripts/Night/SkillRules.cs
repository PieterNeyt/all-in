// What each of the four can do that the others cannot. Nothing in the game may ask for one of these. No scene, so it can be tried without Unity.
public static class SkillRules
{
    public const int Photos = 3, Honks = 1;
    public const float FlashReach = 8f, FlashDazes = 3f, HonkLasts = 15f, TooClose = 3f;

    public static bool HasSack(int body) => body == (int)Speaker.Bro;
    public static bool HasCamera(int body) => body == (int)Speaker.Tourist;
    public static bool HasCarKey(int body) => body == (int)Speaker.Driver;
    public static bool HasCase(int body) => body == (int)Speaker.Nerd;

    // How often a night, 0 for what is always there.
    public static int Most(int body) => HasCamera(body) ? Photos : HasCarKey(body) ? Honks : 0;

    // For the lobby.
    public static string About(Speaker who) => who switch
    {
        Speaker.Driver => "Car key: once a night the car honks, and he goes to look.",
        Speaker.Nerd => "Suitcase: a fourth slot for everything that is not heavy.",
        Speaker.Tourist => "Camera: the flash blinds him. Three photos a night.",
        Speaker.Bro => "Gym bag: fast with heavy things, and one fits in the bag.",
        _ => "",
    };
}

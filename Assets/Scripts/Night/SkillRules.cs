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

    // For the picture of it at the bottom of the screen: what it does, in as few words as there are.
    public static string Does(int body) => HasCamera(body) ? "Blind him" : HasCarKey(body) ? "Honk the car, he goes to look" : HasSack(body) ? "One heavy thing in your bag" : "Your suitcase: one slot more";

    // For the beginning of a night.
    public static string Yours(int body, string key) => HasCamera(body) ? $"Only you have a camera. {key}: the flash blinds him, {Photos} times a night." : HasCarKey(body) ? $"Only you have a car key. {key}: the car honks and he goes to look, once a night."
        : HasSack(body) ? $"Only you have a gym bag. {key}: one heavy thing goes in, and you can run again." : "Only you have a suitcase. You carry one thing more than the others.";

    // For the lobby.
    public static string About(Speaker who) => who switch
    {
        Speaker.Driver => "Car key: once a night the car honks, and he goes to look.",
        Speaker.Nerd => "Suitcase: one slot more than the others.",
        Speaker.Tourist => "Camera: the flash blinds him. Three photos a night.",
        Speaker.Bro => "Gym bag: fast with heavy things, and one fits in the bag.",
        _ => "",
    };
}

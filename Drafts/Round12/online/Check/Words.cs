using System;
using System.Linq;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

// Every reason of the service gives words that fit on the sheet, and the well-known ones the right words. Then what the Relay carries.
static class Words
{
    static int wrong;

    static void Must(bool isRight, string what)
    {
        if (isRight) return;
        wrong++;
        Console.WriteLine("WRONG " + what);
    }

    static void Says(string words, string part) => Must(words.Contains(part), $"\"{words}\" has no \"{part}\"");

    // 110 high at size 17 is five lines; 620 wide is about 75 letters.
    static void Fits(string words) => Must(words != "" && words.Split('\n').Sum(l => (l.Length + 74) / 75) <= 5, "too long: " + words);

    static int Main()
    {
        Must(CodeWords.Clean(" ab-c1 2d\n") == "ABC12D", "cleaning");
        foreach (SessionError error in Enum.GetValues(typeof(SessionError)))
            foreach (bool isHost in new[] { true, false }) Fits(CodeWords.Of(isHost, error, "Something the service says, about as long as this."));
        foreach (int error in new[] { 0, 1, 2, 3, 4, 5, 50, 51, 52, 53, 54, 55, 56, 57, 58, 10000 }) Fits(CodeWords.OfSignIn(false, error, "Something the service says."));
        // As in LobbyConverter: these three come as Unknown.
        Says(CodeWords.Of(false, SessionError.Unknown, "session is full"), CodeWords.Full);
        Says(CodeWords.Of(false, SessionError.Unknown, "session code 'A!' contains an invalid character '!' at index 1"), "not a code");
        Says(CodeWords.Of(false, SessionError.Unknown, "player is already a member of the session"), "still count");
        Says(CodeWords.Of(false, SessionError.SessionNotFound, "session not found"), "No castle");
        Says(CodeWords.Of(false, SessionError.RateLimitExceeded, "Rate limit"), "Wait a minute");
        Says(CodeWords.Of(false, SessionError.NetworkSetupFailed, "Joining network failed."), "does not answer");
        Says(CodeWords.Of(true, SessionError.Unknown, "Failed to create allocation"), "OPEN FOR THIS NETWORK");
        Says(CodeWords.OfSignIn(false, CommonErrorCodes.TransportError, ""), "online?");
        Says(CodeWords.OfSignIn(true, CommonErrorCodes.TooManyRequests, ""), "Wait a minute");

        // Reckoned, not measured. Moved is 64 bytes, 20 times a second, and about 60 of Netcode, transport and Relay around it.
        const double Moves = 20 * (64 + 60), Loud = 20 * (4 + 60), Voice = 50 * (165 + 60), Free = 3.0 * 1024 * 1024 * 1024 / 43200 / 60;
        for (int people = 2; people <= 4; people++)
        {
            // Everybody receives everybody else: the host from the Relay, a guest from the host by the Relay.
            int lines = people * (people - 1);
            double hour = lines * (Moves + Loud * 0.3) * 3600, voice = lines * Voice * 3600, free = people * Free * 3600;
            Console.WriteLine($"{people} players, an hour: {hour / 1048576:0} MB of game and {free / 1048576:0} MB free at 3 GiB per CCU, so ${(hour - free) / 1073741824 * 0.09:0.000}. Voices, all open and talking: {voice / 1048576:0} MB more.");
        }
        Console.WriteLine(wrong == 0 ? "ALL RIGHT" : wrong + " WRONG");
        return wrong;
    }
}

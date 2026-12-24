using System.Linq;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

// What the player reads when a code does not work: what is wrong, and what to do. An address always stays possible.
public static class CodeWords
{
    public const string Full = "There are already four of you in there.";
    const string TooFast = "Too many tries in a row. Wait a minute.";

    // As a friend sends it: "ab-c1 2d".
    public static string Clean(string typed) => new string(typed.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    public static string TooLong(bool isHost) => "This took too long. Is the internet working here?" + Instead(isHost);

    // The service has no number for a full castle, a bad code or a second time inside: only its message tells.
    public static string Of(bool isHost, SessionError error, string message)
    {
        string low = message.ToLowerInvariant();
        if (error == SessionError.RateLimitExceeded) return TooFast + Instead(isHost);
        if (error == SessionError.NotAuthorized || error == SessionError.Forbidden) return "The service for codes did not let this computer in. Start the game again." + Instead(isHost);
        if (isHost) return $"No code this time: {message.TrimEnd('.')}." + Instead(true);
        if (error == SessionError.SessionNotFound || error == SessionError.SessionDeleted) return "No castle has that code. Look at it once more, and ask whether your friend's castle is still open.";
        if (error == SessionError.InvalidParameter || low.Contains("session code")) return "That is not a code. Type the letters and numbers your friend sees.";
        if (low.Contains("full")) return Full;
        if (low.Contains("already a member")) return "You still count as inside. Wait half a minute and knock again.\nTwo games on one computer do not work with a code.";
        if (error == SessionError.NetworkSetupFailed || error == SessionError.NetworkManagerStartFailed || error == SessionError.AllocationNotFound) return "The code is right, but the castle does not answer. Knock again in a moment." + Instead(false);
        return $"That did not work: {message.TrimEnd('.')}." + Instead(false);
    }

    // Signing in. The number is one of CommonErrorCodes.
    public static string OfSignIn(bool isHost, int error, string message)
    {
        string why = error == CommonErrorCodes.TransportError || error == CommonErrorCodes.Timeout ? "No answer from the internet. Is this computer online?"
            : error == CommonErrorCodes.TooManyRequests ? TooFast
            : error == CommonErrorCodes.ServiceUnavailable ? "Unity's service for codes does not work right now."
            : $"The service for codes refused: {message.TrimEnd('.')}.";
        return why + Instead(isHost);
    }

    static string Instead(bool isHost) => isHost ? "\nWithout a code: OPEN FOR THIS NETWORK, on one Wi-Fi or with Tailscale." : "\nWithout a code: let your friend choose OPEN FOR THIS NETWORK, and type the address.";
}

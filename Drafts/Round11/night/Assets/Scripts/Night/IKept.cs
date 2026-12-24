// Something in the scene that is there again when the game goes on: what lies in the bedroom, what was bought. Only asked where it is decided.
public interface IKept
{
    string KeptName { get; }
    string Keep();
    void GiveBack(string words);
}

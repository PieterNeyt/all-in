// Something of a task of the night: open as long as it still has to be done tonight.
public interface ITonight
{
    bool IsOpen { get; }
}

// Something in a room that can be touched. The game of the room decides what that means.
public interface IHandled
{
    // For whoever plays on this computer. Nothing to do here: "".
    string PromptOf(int handle);
    // The key has to stay down.
    bool IsHeldAt(int handle);
    void Use(int handle);
    void LetGo(int handle);
}

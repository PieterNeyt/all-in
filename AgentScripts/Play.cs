using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Presses keys in Play Mode and tells where the player is.
public static class Play
{
    public static string Keys(string names)
    {
        Key[] keys = names.Split(',').Where(n => n != "").Select(n => (Key)System.Enum.Parse(typeof(Key), n)).ToArray();
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        return names;
    }

    public static string Turn(float x, float y)
    {
        Object.FindAnyObjectByType<Player>().Look(new Vector2(x, y));
        return "turned";
    }

    public static string Where()
    {
        var player = Object.FindAnyObjectByType<Player>();
        return SceneManager.GetActiveScene().name + (player == null ? "" : $" at {player.transform.position:F2}, eye {player.Eye.position.y:F2}, control {player.HasControl}, hint '{player.Hint.text}', {1f / Time.smoothDeltaTime:F0} fps");
    }
}

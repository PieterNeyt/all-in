using System.Linq;
using UnityEditor.ShortcutManagement;
using UnityEngine;

// Scene view flying on an AZERTY keyboard. The Default profile stays as it was.
public static class Keys
{
    public static string Zqsd()
    {
        IShortcutManager keys = ShortcutManager.instance;
        if (!keys.GetAvailableProfileIds().Contains("ZQSD")) keys.CreateProfile("ZQSD");
        keys.activeProfileId = "ZQSD";
        foreach ((string way, KeyCode key) in new[] { ("Forward", KeyCode.Z), ("Left", KeyCode.Q), ("Backward", KeyCode.S), ("Right", KeyCode.D), ("Up", KeyCode.E), ("Down", KeyCode.A) })
            keys.RebindShortcut("3D Viewport/Fly Mode " + way, new ShortcutBinding(new KeyCombination(key)));
        return keys.activeProfileId + ": " + string.Join(", ", new[] { "Forward", "Left", "Backward", "Right", "Up", "Down" }.Select(w => w + " " + keys.GetShortcutBinding("3D Viewport/Fly Mode " + w)));
    }
}

using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Focus with the right mouse button, with F and with both mice that can be there.
public static class TryRightFocus
{
    public static async Task<string> Run()
    {
        while (!NightHands.IsPlaying || !NightHands.Mine.HasControl) await Task.Delay(100);
        await Task.Delay(1000);
        string said = "";
        async Task Mice(string name, Mouse mouse)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            await Task.Delay(700);
            said += $"{name}: held {Keys.Held(Do.Focus)}, strength {LootGlow.Strength}, current {Mouse.current.deviceId == mouse.deviceId}\n";
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Task.Delay(700);
        }
        foreach (Mouse mouse in InputSystem.devices.ToArray<Mouse>()) await Mice(mouse.name, mouse);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.F));
        await Task.Delay(700);
        said += $"F: held {Keys.Held(Do.Focus)}, strength {LootGlow.Strength}\n";
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        File.WriteAllText("Temp/Shots/right_focus.txt", said);
        return said;
    }

    static T[] ToArray<T>(this UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice> all) where T : InputDevice => System.Array.ConvertAll(System.Array.FindAll(System.Linq.Enumerable.ToArray(all), d => d is T), d => (T)d);
}

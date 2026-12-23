using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Stands in for what only exists in the game: a keyboard, a mouse and a gamepad that the test presses, and something that remembers.
// Without a namespace, so that these go before those of Unity.
public static class PlayerPrefs
{
    public static readonly Dictionary<string, object> Kept = new Dictionary<string, object>();

    public static int GetInt(string key, int standard) => Kept.TryGetValue(key, out object v) ? (int)v : standard;
    public static string GetString(string key, string standard) => Kept.TryGetValue(key, out object v) ? (string)v : standard;
    public static void SetInt(string key, int value) => Kept[key] = value;
    public static void SetString(string key, string value) => Kept[key] = value;
    public static void DeleteKey(string key) => Kept.Remove(key);
    public static void Save() { }
}

public static class Time { public static int frameCount; }

public class InputControl
{
    public string name, displayName, path;
    public InputControl parent;
    public InputDevice device;
}

public class ButtonControl : InputControl { public bool isPressed, wasPressedThisFrame, wasReleasedThisFrame; }

public class KeyControl : ButtonControl { public Key keyCode; }

public class DeltaControl : InputControl { public Vector2 ReadValue() => Vector2.zero; }

public class StickControl : DeltaControl { public ButtonControl up = new ButtonControl(), down = new ButtonControl(); }

public class DpadControl : InputControl { public ButtonControl up = new ButtonControl(), down = new ButtonControl(); }

public enum Key { None, Escape, F1, Other }

public class InputDevice : InputControl
{
    public readonly List<ButtonControl> All = new List<ButtonControl>();
    public bool wasUpdatedThisFrame;
    public IEnumerable<InputControl> allControls => All;

    protected ButtonControl Add(string short_, ButtonControl button, string shown = null)
    {
        (button.name, button.displayName, button.path, button.device) = (short_, shown ?? short_, path + "/" + short_, this);
        All.Add(button);
        return button;
    }

    public T TryGetChildControl<T>(string short_) where T : InputControl => All.Find(b => b.path == path + "/" + short_) as T;
    public ButtonControl this[string short_] => TryGetChildControl<ButtonControl>(short_) ?? throw new Exception("No " + short_);
}

public class Keyboard : InputDevice
{
    public static Keyboard current;
    public List<KeyControl> allKeys = new List<KeyControl>();
    public ButtonControl anyKey = new ButtonControl(), escapeKey, enterKey, numpadEnterKey, spaceKey, upArrowKey, downArrowKey, wKey, sKey, pageUpKey, pageDownKey, backspaceKey;

    // Named by the place on a qwerty keyboard, and shown as on this one.
    public Keyboard(bool isAzerty)
    {
        path = "/Keyboard";
        foreach (string key in "escape f1 enter numpadEnter space upArrow downArrow leftArrow rightArrow a b c d e f g n r s t v w x z pageUp pageDown backspace leftShift rightShift leftCtrl tab".Split(' '))
        {
            string shown = isAzerty && key == "w" ? "Z" : isAzerty && key == "a" ? "Q" : isAzerty && key == "z" ? "W" : key.Length == 1 ? key.ToUpper() : key;
            var button = new KeyControl { keyCode = key == "escape" ? Key.Escape : key == "f1" ? Key.F1 : Key.Other };
            allKeys.Add(button);
            Add(key, button, shown);
        }
        (escapeKey, enterKey, numpadEnterKey, spaceKey, upArrowKey, downArrowKey, wKey, sKey, pageUpKey, pageDownKey, backspaceKey) = (this["escape"], this["enter"], this["numpadEnter"], this["space"], this["upArrow"], this["downArrow"], this["w"], this["s"], this["pageUp"], this["pageDown"], this["backspace"]);
    }
}

public class Mouse : InputDevice
{
    public static Mouse current;
    public DeltaControl delta = new DeltaControl(), scroll = new DeltaControl();
    public ButtonControl leftButton, rightButton, middleButton, forwardButton, backButton;

    public Mouse()
    {
        path = "/Mouse";
        (leftButton, rightButton, middleButton, forwardButton, backButton) = (Add("leftButton", new ButtonControl()), Add("rightButton", new ButtonControl()), Add("middleButton", new ButtonControl()), Add("forwardButton", new ButtonControl()), Add("backButton", new ButtonControl()));
    }
}

public class Gamepad : InputDevice
{
    public static Gamepad current;
    public StickControl leftStick = new StickControl(), rightStick = new StickControl();
    public DpadControl dpad = new DpadControl();
    public ButtonControl startButton, buttonSouth, buttonEast, leftShoulder, rightShoulder;

    public Gamepad()
    {
        path = "/XInputControllerWindows";
        foreach (string button in "start select buttonSouth buttonEast buttonWest buttonNorth leftShoulder rightShoulder leftTrigger rightTrigger rightStickPress dpad/up dpad/down dpad/left dpad/right".Split(' ')) Add(button, new ButtonControl());
        (startButton, buttonSouth, buttonEast, leftShoulder, rightShoulder) = (this["start"], this["buttonSouth"], this["buttonEast"], this["leftShoulder"], this["rightShoulder"]);
    }
}

public static class InputSystem
{
    public static event Action onAfterUpdate;
    public static void Update() => onAfterUpdate();
}

public class Setting { public int Value; public bool IsOn; }

public static class Settings { public static Setting Invert = new Setting(); public static Vector2 Mouse => Vector2.one; }

public static class Comforts { public static Setting StickSpeed = new Setting(); }

public class Session
{
    public const string Menu = "Menu";
    public static bool Decides = true;
}

public class NetWorld
{
    public static NetWorld Now;
    public string Carried;
    public void Carry(string words) => Carried = words;
}

public struct Scene { public string name; }

public static class SceneManager
{
    public static event Action<Scene, LoadSceneMode> sceneLoaded;
    public static void Go(string name) => sceneLoaded(new Scene { name = name }, LoadSceneMode.Single);
}

namespace UnityEngine.InputSystem { class Nothing { } }

namespace UnityEngine.InputSystem.Controls { class Nothing { } }

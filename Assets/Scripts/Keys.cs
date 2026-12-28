using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// What a player can do with a key. The order is that of the settings.
public enum Do { Forward, Back, Left, Right, Run, Crouch, Jump, Focus, Use, Tool, Talk, Put, Skill, NextPage, LastPage, Slot1, Slot2, Slot3, Slot4, Slot5, Slot6, Log, Whistle, Emote }

// The one place where keyboard, mouse and gamepad are read. Every deed has two keys and a button, which the player can choose.
// A key is remembered by its place on a qwerty keyboard and shown with the name it has on the keyboard of the player.
public static class Keys
{
    public const int Slots = 3, Pad = 2;
    const float StickTurn = 21f, StickMoved = 0.3f;

    class Deed
    {
        public readonly string Name;
        public readonly string[] Standard, Paths = new string[Slots];
        public readonly ButtonControl[] Buttons = new ButtonControl[Slots];

        public Deed(string name, string key, string second, string pad) => (Name, Standard) = (name, new[] { key, second, pad });
    }

    static readonly Deed[] deeds =
    {
        new Deed("Walk forward", "Keyboard/w", "Keyboard/upArrow", ""),
        new Deed("Walk back", "Keyboard/s", "Keyboard/downArrow", ""),
        new Deed("Walk left", "Keyboard/a", "Keyboard/leftArrow", ""),
        new Deed("Walk right", "Keyboard/d", "Keyboard/rightArrow", ""),
        new Deed("Run", "Keyboard/leftShift", "Keyboard/rightShift", "Gamepad/leftTrigger"),
        new Deed("Crouch", "Keyboard/leftCtrl", "Keyboard/c", "Gamepad/buttonEast"),
        new Deed("Jump", "Keyboard/space", "", "Gamepad/buttonSouth"),
        new Deed("Hold: light up loot", "Mouse/rightButton", "Keyboard/f", "Gamepad/leftStickPress"),
        new Deed("Open, take, touch", "Keyboard/e", "", "Gamepad/buttonWest"),
        new Deed("Use what you hold", "Mouse/leftButton", "Keyboard/r", "Gamepad/rightShoulder"),
        new Deed("Talk", "Keyboard/v", "", "Gamepad/leftShoulder"),
        new Deed("Put down", "Keyboard/g", "", "Gamepad/rightTrigger"),
        new Deed("What only you can", "Keyboard/q", "", "Gamepad/dpad/up"),
        new Deed("Next slot", "Keyboard/pageDown", "", "Gamepad/dpad/right"),
        new Deed("Slot before", "Keyboard/pageUp", "", "Gamepad/dpad/left"),
        new Deed("Tool 1", "Keyboard/1", "", ""),
        new Deed("Tool 2", "Keyboard/2", "", ""),
        new Deed("Pocket 1", "Keyboard/3", "", ""),
        new Deed("Pocket 2", "Keyboard/4", "", ""),
        new Deed("Pocket 3", "Keyboard/5", "", ""),
        new Deed("Pocket 4, of the Nerd", "Keyboard/6", "", ""),
        new Deed("Logbook", "Keyboard/l", "", "Gamepad/dpad/down"),
        new Deed("Whistle for your friends", "Keyboard/h", "", ""),
        new Deed("Hold: act something out", "Keyboard/b", "", "Gamepad/select"),
    };

    static Keyboard keyboard;
    static Mouse mouse;
    static Gamepad pad;
    static bool isChoosing;
    static int choseAt = -10;

    public static int Count => deeds.Length;
    // The gamepad was touched last, so its buttons are the ones to show.
    public static bool IsPad { get; private set; }

    // While somebody chooses a key, no key does anything else, and neither does the chosen one in its first moment.
    public static bool IsChoosing
    {
        get => isChoosing || Time.frameCount <= choseAt + 1;
        set
        {
            if (isChoosing && !value) choseAt = Time.frameCount;
            isChoosing = value;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        foreach (Deed deed in deeds)
            for (int slot = 0; slot < Slots; slot++) deed.Paths[slot] = PlayerPrefs.GetString(KeyOf(deed, slot), deed.Standard[slot]);
        (isChoosing, choseAt, IsPad) = (false, -10, false);
        Find();
        InputSystem.onAfterUpdate -= Notice;
        InputSystem.onAfterUpdate += Notice;
    }

    static string KeyOf(Deed deed, int slot) => $"Key {deed.Name} {slot}";

    // ---- What is pressed ----

    public static bool Held(Do what)
    {
        foreach (ButtonControl button in ButtonsOf(what)) if (button != null && button.isPressed) return true;
        return false;
    }

    public static bool Down(Do what)
    {
        foreach (ButtonControl button in ButtonsOf(what)) if (button != null && button.wasPressedThisFrame) return true;
        return false;
    }

    public static bool Up(Do what)
    {
        foreach (ButtonControl button in ButtonsOf(what)) if (button != null && button.wasReleasedThisFrame) return true;
        return false;
    }

    // For what is held or, when the player likes that better, goes on until the next press.
    public static bool Latch(bool was, Do what, bool isToggle) => !isToggle ? Held(what) : Down(what) ? !was : was;

    // X to the right and y forward.
    public static Vector2 Walk
    {
        get
        {
            float Axis(Do less, Do more) => (Held(more) ? 1f : 0f) - (Held(less) ? 1f : 0f);
            var way = new Vector2(Axis(Do.Left, Do.Right), Axis(Do.Back, Do.Forward));
            return pad == null ? way : Vector2.ClampMagnitude(way + pad.leftStick.ReadValue(), 1f);
        }
    }

    // How far to look around, in degrees. A stick says how fast, a mouse how far.
    public static Vector2 Turn(float sensitivity, float delta)
    {
        Vector2 turn = mouse == null ? Vector2.zero : Vector2.Scale(mouse.delta.ReadValue(), Settings.Mouse) * sensitivity;
        if (pad == null) return turn;
        // Slow in the middle, to aim, and fast at the edge.
        Vector2 stick = pad.rightStick.ReadValue() * pad.rightStick.ReadValue().magnitude;
        return turn + new Vector2(stick.x, Settings.Invert.IsOn ? -stick.y : stick.y) * (Comforts.StickSpeed.Value * StickTurn * delta);
    }

    // For the wheel of the acts: how far the mouse went, and where the right stick is.
    public static Vector2 MouseMoved => mouse == null ? Vector2.zero : mouse.delta.ReadValue();
    public static Vector2 Stick => pad == null ? Vector2.zero : pad.rightStick.ReadValue();

    // Up is above 0.
    public static float Wheel => mouse == null ? 0f : mouse.scroll.ReadValue().y;

    static ButtonControl[] ButtonsOf(Do what)
    {
        if (keyboard != Keyboard.current || mouse != Mouse.current || pad != Gamepad.current) Find();
        return deeds[(int)what].Buttons;
    }

    static void Find()
    {
        (keyboard, mouse, pad) = (Keyboard.current, Mouse.current, Gamepad.current);
        foreach (Deed deed in deeds)
            for (int slot = 0; slot < Slots; slot++) deed.Buttons[slot] = Find(deed.Paths[slot]);
    }

    static ButtonControl Find(string path)
    {
        int cut = path.IndexOf('/');
        if (cut < 0) return null;
        string kind = path.Substring(0, cut);
        InputDevice device = kind == "Keyboard" ? keyboard : kind == "Mouse" ? (InputDevice)mouse : pad;
        return device?.TryGetChildControl<ButtonControl>(path.Substring(cut + 1));
    }

    static void Notice()
    {
        if (pad != null && pad.wasUpdatedThisFrame && IsTouched(pad)) IsPad = true;
        else if (keyboard != null && keyboard.wasUpdatedThisFrame && keyboard.anyKey.isPressed || mouse != null && mouse.wasUpdatedThisFrame && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.isPressed)) IsPad = false;
    }

    static bool IsTouched(Gamepad pad)
    {
        if (pad.leftStick.ReadValue().magnitude > StickMoved || pad.rightStick.ReadValue().magnitude > StickMoved) return true;
        foreach (InputControl control in pad.allControls) if (control is ButtonControl button && button.isPressed) return true;
        return false;
    }

    // ---- Names ----

    public static string NameOf(Do what) => deeds[(int)what].Name;

    // The key for this on what the player holds in the hands now. A dash when there is none.
    public static string Cap(Do what)
    {
        if (IsPad) return what <= Do.Right ? "Left stick" : Cap(what, Pad);
        return deeds[(int)what].Paths[0] != "" ? Cap(what, 0) : Cap(what, 1);
    }

    public static string LookCap => IsPad ? "Right stick" : "Mouse";

    public static string Cap(Do what, int slot)
    {
        string path = deeds[(int)what].Paths[slot];
        if (path == "") return "-";
        ButtonControl button = ButtonsOf(what)[slot];
        // No gamepad here at the moment.
        if (button == null) return KeyNames.Button(path.Substring(path.IndexOf('/') + 1));
        if (button.device is Mouse) return button.name switch { "leftButton" => "Left click", "rightButton" => "Right click", "middleButton" => "Wheel click", _ => button.displayName };
        // On azerty the keyboard calls it "&", but everybody calls it 1.
        if (button.name.Length == 1 && char.IsDigit(button.name[0])) return button.name;
        // A letter is where the keyboard of the player has it. Everything longer would come in the language of Windows.
        return button.device is Keyboard && button.displayName.Length != 1 ? KeyNames.Of(button.name) : button.displayName;
    }

    // ---- Choosing ----

    // What was pressed in this frame that can be chosen. Escape, the start button and F1 always do the same.
    public static string Pressed(bool isPad)
    {
        if (isPad)
        {
            if (pad == null) return null;
            foreach (InputControl control in pad.allControls)
                if (control is ButtonControl button && !(button.parent is StickControl) && button != pad.startButton && button.wasPressedThisFrame) return PathOf(button);
            return null;
        }
        if (keyboard != null)
            foreach (KeyControl key in keyboard.allKeys)
                if (key != null && key.wasPressedThisFrame && key.keyCode != Key.Escape && key.keyCode != Key.F1) return PathOf(key);
        if (mouse != null)
            foreach (ButtonControl button in new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.forwardButton, mouse.backButton })
                if (button.wasPressedThisFrame) return PathOf(button);
        return null;
    }

    static string PathOf(ButtonControl button) => (button.device is Keyboard ? "Keyboard" : button.device is Mouse ? "Mouse" : "Gamepad") + button.path.Substring(button.device.path.Length);

    public static bool HasPad => Gamepad.current != null;
    public static bool WantsNone => keyboard != null && keyboard.backspaceKey.wasPressedThisFrame;
    public static bool ChangedMind => keyboard != null && keyboard.escapeKey.wasPressedThisFrame || pad != null && pad.startButton.wasPressedThisFrame;

    // An empty path is no key at all.
    public static void Choose(Do what, int slot, string path)
    {
        Deed deed = deeds[(int)what];
        deed.Paths[slot] = path;
        PlayerPrefs.SetString(KeyOf(deed, slot), path);
        Find();
    }

    public static void Reset()
    {
        foreach (Deed deed in deeds)
            for (int slot = 0; slot < Slots; slot++)
            {
                deed.Paths[slot] = deed.Standard[slot];
                PlayerPrefs.DeleteKey(KeyOf(deed, slot));
            }
        Find();
    }

    // What else this key does. Null when nothing.
    public static string Conflict(Do what, int slot)
    {
        string path = deeds[(int)what].Paths[slot];
        if (path == "") return null;
        for (Do other = 0; (int)other < Count; other++)
            if (other != what && Array.IndexOf(deeds[(int)other].Paths, path) >= 0) return NameOf(other);
        return null;
    }
}

// Everything that is not walking: sheets, boards and the pause. These keys stay what they are, whatever the player chooses.
public static class Press
{
    static Keyboard Board => Keyboard.current;
    static Gamepad Pad => Gamepad.current;

    static bool IsOn(ButtonControl button) => button != null && button.wasPressedThisFrame;

    public static bool Pause => !Keys.IsChoosing && (IsOn(Board?.escapeKey) || IsOn(Pad?.startButton));
    public static bool Back => !Keys.IsChoosing && (Pause || IsOn(Pad?.buttonEast));
    public static bool Confirm => IsOn(Board?.enterKey) || IsOn(Board?.numpadEnterKey) || IsOn(Board?.spaceKey) || IsOn(Pad?.buttonSouth) || IsOn(Pad?.startButton);
    public static bool Up => IsOn(Board?.upArrowKey) || IsOn(Board?.wKey) || IsOn(Pad?.dpad.up) || IsOn(Pad?.leftStick.up);
    public static bool Down => IsOn(Board?.downArrowKey) || IsOn(Board?.sKey) || IsOn(Pad?.dpad.down) || IsOn(Pad?.leftStick.down);
    // To the next tab or page, 1, or the one before, -1.
    public static int Leaf => Keys.IsChoosing ? 0 : (IsOn(Board?.pageDownKey) || IsOn(Pad?.rightShoulder) ? 1 : 0) - (IsOn(Board?.pageUpKey) || IsOn(Pad?.leftShoulder) ? 1 : 0);
    // The next friend to watch, 1, or the one before, -1.
    public static int Side => (IsOn(Board?.rightArrowKey) || IsOn(Pad?.rightShoulder) ? 1 : 0) - (IsOn(Board?.leftArrowKey) || IsOn(Pad?.leftShoulder) ? 1 : 0);
    public static string SideCap(int way) => !Keys.IsPad ? way > 0 ? ">" : "<" : (way > 0 ? Pad.rightShoulder : Pad.leftShoulder).displayName;
    public static bool IsSkipHeld => Board != null && Board.spaceKey.isPressed || Pad != null && Pad.buttonSouth.isPressed;
    public static bool Skip => IsOn(Board?.spaceKey) || IsOn(Pad?.buttonSouth);
    public static bool Anything => Board != null && Board.anyKey.isPressed || IsSkipHeld;
}

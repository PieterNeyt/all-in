#if ALLIN_TOUR
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using UnityEngine;

// Only in the test build: several pairs of a host and a guest beside each other on one computer. -slot 2 gives a pair its own port and its own settings, in a small and light window. See AgentScripts/night-all.sh.
public static class Slot
{
    const int Wide = 660, High = 400, Pace = 30;

    static readonly string[] words = Environment.GetCommandLineArgs();
    static readonly int at = Array.IndexOf(words, "-slot");

    static bool IsGiven => at >= 0;
    static int Number => IsGiven ? int.Parse(words[at + 1]) : 1;
    // Of the time that a trial may last: beside others everything goes slower.
    public static float Longer => IsGiven ? 1.5f : 1f;
    public static ushort Port => (ushort)(7786 + Number);

    // PlayerPrefs is in the registry of the user, below the name of the game. This process gets another place for all of that, before anything is read.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Begin()
    {
        if (!IsGiven) return;
        var user = new IntPtr(unchecked((int)0x80000001));
        const uint All = 0xF003F;
        Check(RegCreateKeyEx(user, $@"Software\All In slots\{Number}", 0, null, 0, All, IntPtr.Zero, out IntPtr own, IntPtr.Zero));
        Check(RegOverridePredefKey(user, own));
    }

    static void Check(int error)
    {
        if (error != 0) throw new Win32Exception(error);
    }

    // The host above, the guest below him.
    public static void Lighten(bool isHost)
    {
        if (!IsGiven) return;
        AutoQuality.IsHeld = true;
        Settings.SetLevel(0);
        (QualitySettings.vSyncCount, Application.targetFrameRate) = (0, Pace);
        Screen.MoveMainWindowTo(Screen.mainWindowDisplayInfo, new Vector2Int((Number - 1) * Wide, isHost ? 0 : High));
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegCreateKeyExW")]
    static extern int RegCreateKeyEx(IntPtr key, string path, uint reserved, string kind, uint options, uint rights, IntPtr security, out IntPtr made, IntPtr isNew);

    [DllImport("advapi32.dll")]
    static extern int RegOverridePredefKey(IntPtr key, IntPtr other);
}
#endif

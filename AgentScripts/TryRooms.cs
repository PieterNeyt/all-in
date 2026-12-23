using System;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Alone in the castle, in Play Mode: plays the bath house, the chair room and the corridors with the asks that two players would send, wrong ones too.
// TryCastle.Rooms still goes through every step with Skip; this one goes by the rules.
public static class TryRooms
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly StringBuilder log = new StringBuilder();

    static MethodInfo Find(Type type, string name)
    {
        for (; type != null; type = type.BaseType) if (type.GetMethod(name, Any | BindingFlags.DeclaredOnly) is MethodInfo found) return found;
        return null;
    }

    static void Ask(object game, object ask, int body) => Find(game.GetType(), "Judge").Invoke(game, new[] { ask, body });

    static async Task<bool> Until(Func<bool> isSo, float most)
    {
        for (float t = Time.time + most; Time.time < t && !isSo();) await Task.Yield();
        return isSo();
    }

    static async Task Check(string what, Func<bool> isSo, float most = 1f) => log.AppendLine($"{(await Until(isSo, most) ? "ok   " : "WRONG")} {what}");

    public static async Task<string> Fast()
    {
        Time.timeScale = 2f;
        try { return await Run(); }
        finally { Time.timeScale = 1f; }
    }

    static async Task<T> Enter<T>(Moving castle) where T : MonoBehaviour
    {
        var game = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        Room room = game.GetComponentInParent<Room>();
        Find(typeof(Moving), "GoTo").Invoke(castle, new object[] { Array.IndexOf(castle.Rooms, room) });
        await Until(() => false, 1.5f);
        return game;
    }

    static async Task Picture(string name)
    {
        ScreenCapture.CaptureScreenshot($"Temp/Shots/roomsb_{name}.png");
        await Until(() => false, 0.3f);
    }

    // Nobody helps out while this runs, so the other body is switched to "somebody sits behind it".
    public static async Task<string> Run()
    {
        log.Clear();
        var castle = Object.FindAnyObjectByType<Moving>();
        await Until(() => castle.State.IsBegun, 12f);
        CastleRules.HourLength = 100000f;
        int thin = Array.FindIndex(NetStage.Now.Bodies, b => b.Who == Speaker.Nerd), strong = 1 - thin;
        NetStage.Now.Partner.enabled = false;
        try
        {
            await Bath(await Enter<BathGame>(castle), thin, strong);
            await Chairs(await Enter<ChairGame>(castle), thin, strong);

            var arched = await Enter<ArchedGame>(castle);
            for (int i = 0; i < 6; i++) Ask(arched, new ArchedAsk { What = ArchedWish.Knock }, i % 2);
            await Check("arched: four knocks count, more do not", () => arched.State.Knocks == 4);
            await Until(() => false, 6f);
            await Picture("arched");

            var bent = await Enter<BentGame>(castle);
            bent.State.Pulls = 2;
            await Check("bent: nobody watches, so it goes on", () => bent.State.Pulls == 2, 0.5f);
            // Back to back on the corner.
            Vector3 corner = bent.Corner.position;
            Quaternion turn = bent.Corner.rotation;
            NetStage.Now.Bodies[0].Place(corner + turn * new Vector3(-0.5f, 0.05f, -0.1f), turn.eulerAngles.y + 180f, 0f);
            NetStage.Now.Bodies[1].Place(corner + turn * new Vector3(0.1f, 0.05f, 0.5f), turn.eulerAngles.y + 90f, 0f);
            await Check("bent: one looks into each half, and it is caught", () => bent.IsDone, 6f);
        }
        finally
        {
            NetStage.Now.Partner.enabled = true;
        }
        return log.ToString();
    }

    static async Task Bath(BathGame bath, int thin, int strong)
    {
        void Want(BathWish what, int body) => Ask(bath, new BathAsk { What = what }, body);
        await Picture("bath 1");
        Want(BathWish.Pull, strong);
        await Check("bath: the plug waits for the tap", () => bath.State.Puller < 0);
        Want(BathWish.TakePin, strong);
        await Check("bath: the big one cannot take the pin", () => !bath.State.HasPin);
        Want(BathWish.TakePin, thin);
        Want(BathWish.Turn, thin);
        await Check("bath: the thin one has the pin and cannot turn", () => bath.State.HasPin && bath.State.Turner < 0);
        BodyAtWheel(bath, strong);
        Want(BathWish.Turn, strong);
        await Check("bath: the wheel is shut", () => bath.State.Shut >= 1f, 4f);
        Want(BathWish.Pin, thin);
        await Check("bath: the pin holds it", () => bath.State.IsPinned && bath.State.Turner < 0);
        while (bath.State.Pulls < BathRules.Pulls) Find(typeof(BathGame), "Skip").Invoke(bath, null);
        Want(BathWish.Flush, thin);
        await Check("bath: too early burps", () => bath.State.Burps == 1 && bath.State.Flushes == 0);
        await Picture("bath 2");
        for (int i = 1; i <= BathRules.Flushes; i++)
        {
            await Until(() => bath.State.Swell > 0.5f, 15f);
            Want(BathWish.Flush, strong);
            Want(BathWish.Flush, thin);
            int now = i;
            await Check($"bath: flush {i}", () => bath.State.Flushes == now);
            await Until(() => bath.State.Swell <= 0f, 4f);
        }
        await Check("bath: done and dry", () => bath.IsDone && bath.State.Water <= 0f, 8f);
        await Picture("bath 3");
    }

    static void BodyAtWheel(BathGame bath, int strong) => NetStage.Now.Bodies[strong].Place(bath.Wheel.position + bath.Room.transform.rotation * new Vector3(0.9f, -1.15f, 0.1f), 0f, 0f);

    static async Task Chairs(ChairGame chairs, int thin, int strong)
    {
        void Want(ChairWish what, int which, int body) => Ask(chairs, new ChairAsk { What = what, Which = which }, body);
        Want(ChairWish.SitGood, 0, thin);
        await Check("chairs: the good chair is reserved", () => chairs.State.Good < 0);
        for (int i = 0; i < ChairRules.Cords; i++)
        {
            Want(ChairWish.Sit, chairs.Below[i], thin);
            Want(ChairWish.Sit, chairs.Beside[i], strong);
            Want(ChairWish.Pull, i, thin);
            Want(ChairWish.Rise, 0, strong);
            Want(ChairWish.Rise, 0, thin);
        }
        await Check("chairs: all cords are down and one chair is different", () => ChairRules.AreCordsDown(chairs.State) && chairs.State.Odd >= 0);
        for (int i = 0; i < ChairRules.Finds; i++)
        {
            int odd = chairs.State.Odd, seer = ChairRules.Seer(chairs.State), was = chairs.State.Found;
            await Until(() => false, 3f);
            await Picture($"chairs {i + 1}");
            Want(ChairWish.Sit, odd, seer);
            Want(ChairWish.Rise, 0, seer);
            await Check($"chairs: whoever sees chair {i + 1} cannot find it", () => chairs.State.Found == was);
            Want(ChairWish.Sit, odd, 1 - seer);
            await Check($"chairs: the other one found chair {i + 1}", () => chairs.State.Found == was + 1);
            Want(ChairWish.Rise, 0, 1 - seer);
        }
        Want(ChairWish.SitGood, 0, thin);
        await Check("chairs: done on the good chair", () => chairs.IsDone && chairs.State.Good == thin);
        Want(ChairWish.RiseGood, 0, thin);
        await Until(() => false, 3f);
        await Picture("chairs 5");
    }
}

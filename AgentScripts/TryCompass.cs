using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The compass, the counter and the chart, played alone: bash AgentScripts/trial.sh Night TryCompass TryCompass.Run "[]" 400. Pictures Temp/Shots/compass_*.png
public static class TryCompass
{
    const string Backup = "Night kept before the compass trial", SaveKey = "Night kept by name";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly List<string> said = new List<string>();

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static NightState State => NightHands.State;
    static Good Target => CompassRules.Target(State.Seed, Shop.Now.State.Parts);
    static BagThing Part => Bags.Now.State.Things.Find(t => t.What == Target);

    public static async Task<string> Run()
    {
        Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        var hands = new NightHands("Temp/Shots/compass_", 380f, said.Add);
        try { await Everything(hands); }
        catch (Exception e) { said.Add("STOPPED " + e.Message); }
        finally
        {
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        said.Add(hands.Wrongs == 0 ? "COMPASS OK" : $"NOT OK: {hands.Wrongs}");
        return "\n" + string.Join("\n", said);
    }

    static CompassLook Look => Bags.Now.InHand(Me).GetComponent<CompassLook>();
    // Of the red end in the world, in degrees.
    static float Needle
    {
        get
        {
            Vector3 way = Vector3.ProjectOnPlane(Look.Needle.forward, Vector3.up);
            return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }
    }

    static float Off(Vector3 to)
    {
        Vector3 way = to - Look.transform.position;
        return Mathf.Abs(Mathf.DeltaAngle(Needle, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg));
    }

    static async Task Stand(NightHands hands, RoomSpot at, float seconds)
    {
        House.Now.Bring(at);
        Mine.Tell("");
        await hands.Wait(seconds);
    }

    static async Task Buy(NightHands hands)
    {
        Night.Now.Earn(90);
        Shop.Now.Buy(Good.Compass);
        await hands.Until("the compass", () => Bags.Now.Has(Me, Good.Compass), 2f);
        BagThing thing = NightHands.Mines.First(t => t.What == Good.Compass);
        Bags.Now.State.Chosen[Me] = thing.Slot;
        await hands.Until("it in the hand", () => Bags.Now.InHand(Me) != null, 2f);
    }

    static async Task Everything(NightHands hands)
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        Application.runInBackground = true;
        await hands.Wait(0.5f);
        await hands.Step("the page and the pause, with one part back", async () =>
        {
            Transform shop = Shop.Now.transform;
            Shop.Now.State.Parts = 1;
            RoomSpot at = House.Now.SpotOf(shop.TransformPoint(-0.35f, 0f, 1.5f), shop.eulerAngles.y + 180f);
            await Stand(hands, at, 1f);
            hands.Shoot("shop with chart");
            await hands.Wait(0.3f);
            Night.Now.Earn(100);
            ShopPage.Open();
            await hands.Wait(0.6f);
            hands.Shoot("page");
            await hands.Wait(0.3f);
            typeof(Sheet).GetMethod("Close", Hidden | BindingFlags.Public).Invoke(UnityEngine.Object.FindAnyObjectByType<ShopPage>(), null);
            await hands.Wait(0.4f);
            var pause = UnityEngine.Object.FindAnyObjectByType<Pause>();
            typeof(Pause).GetMethod("Open", Hidden).Invoke(pause, null);
            await Task.Delay(600);
            hands.Shoot("pause");
            await Task.Delay(400);
            typeof(Pause).GetMethod("Continue", Hidden).Invoke(pause, null);
            await hands.Wait(0.3f);
            Shop.Now.State.Parts = 0;
            Shop.Now.State.Deals = 0;
            return "";
        });
        await hands.Step("a part is brought: the chart fills", async () =>
        {
            BagThing part = Bags.Now.State.Things.First(t => t.What == Good.GeraldHeart);
            Bags.Now.Remove(part);
            Shop.Now.State.Parts |= 4;
            (Shop.Now.State.Deal, Shop.Now.State.With) = (ShopDeal.Part, Good.GeraldHeart);
            Shop.Now.State.Deals++;
            Mine.Place(Shop.Now.transform.TransformPoint(-0.75f, 0.05f, 1.25f), Shop.Now.transform.eulerAngles.y + 180f, 0f);
            foreach (float wait in new[] { 5.5f, 1.5f, 1.5f, 3.5f })
            {
                await hands.Wait(wait);
                hands.Shoot("ink");
            }
            return "";
        });
        await hands.Step("buy it", async () =>
        {
            await Buy(hands);
            await hands.Wait(2.5f);
            hands.Shoot("in the hand at home");
            int port = CompassRules.Door(State.Order, State.Opened, NightHands.Home, Part.At.Room);
            float off = Off(House.Now.World(House.Now.PortOf(NightHands.Home, port)));
            hands.Must(off < 14f, $"the needle is {off:0} degrees off the door");
            return $"{Target} in {NightHands.Name(Part.At.Room)}, door {NightRing.PortName(NightHands.Home, port)}, {off:0} off, told \"{Mine.Told}\"";
        });
        Night.Now.State.HasKey = true;
        Hunter.Now.enabled = false;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 14f);
        // From every room door by door to the part, also through locks.
        await hands.Step("follow it from every room", async () =>
        {
            string all = "";
            State.Opened = new bool[NightRing.Most];
            for (int from = 0; from < House.Now.Rooms.Length; from++)
            {
                if (House.Now.Rooms[from] == null) continue;
                int room = from;
                string way = NightHands.Name(room)[..3];
                for (int i = 0; room != Part.At.Room && i < 14; i++)
                {
                    int port = CompassRules.Door(State.Order, State.Opened, room, Part.At.Room);
                    if (port < 0) { hands.Must(false, $"no way from {NightHands.Name(room)}"); break; }
                    bool isLocked = NightRing.IsLocked(State.Order, State.Opened, room, port);
                    room = House.Now.Behind(room, port, out _);
                    way += (isLocked ? "#" : ">") + NightHands.Name(room)[..3];
                }
                all += way + "  ";
            }
            return all;
        });
        foreach (int room in Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null))
            await hands.Step("needle in " + NightHands.Name(room), async () =>
            {
                State.Left = 250f;
                await Stand(hands, NightHands.Inside(room), 3.2f);
                int port = CompassRules.Door(State.Order, State.Opened, room, Part.At.Room);
                Vector3 to = port < 0 ? House.Now.World(Part.At) : House.Now.World(House.Now.PortOf(room, port));
                float off = Off(to);
                hands.Must(off < 25f, $"{off:0} degrees off");
                Vector3 look = to - Mine.Eye.position;
                Mine.Place(Mine.transform.position, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f);
                await hands.Wait(0.5f);
                string told = Mine.Told;
                await hands.Wait(1.2f);
                hands.Shoot("in " + NightHands.Name(room));
                await hands.Wait(0.1f);
                return $"{off:0} off, \"{told}\"";
            });
        await hands.Step("the part is moved: the compass goes along", async () =>
        {
            BagThing part = Part;
            RoomSpot was = part.At;
            part.At = NightHands.FreeAt(NightRing.Hall, NightHands.Inside(NightRing.Hall).At);
            await Stand(hands, NightHands.Inside(NightHands.Home), 3f);
            float off = Off(House.Now.World(House.Now.PortOf(NightHands.Home, NightRing.ToHall)));
            hands.Must(off < 14f, $"{off:0} off");
            part.At = was;
            return $"{off:0} off";
        });
        await hands.Step("hanging: it stays somebody's", async () =>
        {
            Night.Now.Tie(Me);
            await hands.Wait(1f);
            bool isThere = Bags.Now.State.Things.Exists(t => t.What == Good.Compass);
            Night.Now.Untie(Me);
            hands.Must(isThere, "gone");
            await hands.Wait(1f);
            return "";
        });
        await hands.Step("kept and given back", async () =>
        {
            await hands.Frame();
            string kept = Bags.Now.Keep();
            hands.Must(JsonUtility.FromJson<BagsState>(kept).Things.Exists(t => t.What == Good.Compass), "not in the save");
            return "";
        });
        await hands.Step("all parts: it turns idly, and he sells none", async () =>
        {
            int parts = Shop.Now.State.Parts;
            Shop.Now.State.Parts = 15;
            await Stand(hands, NightHands.Inside(NightHands.Home), 1.5f);
            if (Bags.Now.InHand(Me) == null) throw new NightHands.Trouble("not in the hand");
            float a = Needle;
            await hands.Wait(1f);
            float turned = Mathf.DeltaAngle(a, Needle);
            hands.Must(turned > 8f, $"turned {turned:0} in a second");
            Ware ware = Shop.Now.Wares.First(w => w.Good == Good.Compass);
            hands.Must(Shop.Now.IsSold(ware) && !ware.gameObject.activeSelf, "still for sale");
            hands.Shoot("idle");
            await hands.Wait(0.2f);
            Shop.Now.State.Parts = parts;
            return $"{turned:0} degrees a second";
        });
        await hands.Step("dead: gone for good", async () =>
        {
            Night.Now.Die(Me, NightHands.At);
            await hands.Wait(1f);
            hands.Must(!Bags.Now.State.Things.Exists(t => t.What == Good.Compass), "it still lies somewhere");
            return "";
        });
    }
}

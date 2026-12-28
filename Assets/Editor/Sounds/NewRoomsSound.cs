using System;
using UnityEngine;
using static SoundKit;

// The upside room, the orangery, the theatre of the jesters, the ballroom and the wedding hall, and their tasks: broken panes, wood that grows, a well, velvet, strings, painted boards, bones and glass, wax, cake and thread.
public static class NewRoomsSound
{
    const float Loop = 48f;

    static readonly (float tone, float ring, float size)[] Bark = { (104f, 7f, 1f), (188f, 9f, 0.9f), (347f, 11f, 0.5f), (620f, 12f, 0.2f) }, Pail = { (212f, 16f, 1f), (437f, 20f, 0.7f), (905f, 24f, 0.4f), (1620f, 26f, 0.2f) }, Dry = { (720f, 34f, 1f), (1390f, 42f, 0.7f), (2650f, 50f, 0.35f) }, Slats = { (128f, 9f, 1f), (243f, 12f, 0.8f), (511f, 13f, 0.4f) }, Twigs = { (890f, 14f, 1f), (1510f, 18f, 0.7f), (2480f, 20f, 0.4f) };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Room orangery", 0.02f, OrangeryAir);
        batch.Air("Room theatre", 0.013f, TheatreAir);
        batch.Air("Room ballroom", 0.016f, BallroomAir);
        batch.Air("Room upside", 0.015f, UpsideAir);
        batch.Four("Step above", 0.45f, () => InRoom(StepAbove(), 1.6f, 2.4f, 0.3f));
        batch.Four("Tray falls up", 0.7f, () => InRoom(TrayFallsUp(), 2.8f, 2.4f, 0.3f));
        batch.Four("Hook catches", 0.4f, () => InRoom(HookCatches(), 1.6f, 2f, 0.25f));
        batch.Air("Roots creep", 0.08f, () => Turning(4f, loop => { float[] s = Empty(5f); Drag(s, 0f, 5f, 310f, 0.8f, t => 0.6f + 0.3f * Mathf.Sin(t * 41f), 0.7f); Rub(s, 0f, 4.8f, Bark, t => (13f + 9f * Mathf.Sin(t * 17f), 0.6f + 0.4f * Mathf.Sin(t * 29f)), 1.1f, 0.8f); loop.Add(0f, s, 1f); }));
        batch.Short("Curtain opens", 0.5f, () => InRoom(CurtainOpens(), 5.5f, 2f, 0.25f));
        batch.Short("Mirror lights", 0.35f, () => InRoom(MirrorLights(), 2.4f, 1.8f, 0.25f));
        batch.Air("Mirror squeaks", 0.05f, () => Turning(3f, loop => { float[] s = Empty(4f); Rub(s, 0f, 3.8f, Hinge, t => (24f + 11f * Mathf.Sin(t * 13f), 0.4f + 0.35f * Mathf.Sin(t * 21f)), 1.5f, 0.6f); loop.Add(0f, s, 1f); }));
        batch.Four("One clap", 0.7f, () => InRoom(Clap(R(0.9f, 1.1f)), 2.8f, 2.2f, 0.4f));

        batch.Four("Shears bite", 0.5f, () => InRoom(ShearsBite(), 1.8f, 2f, 0.22f));
        batch.Four("Branch falls", 0.45f, () => InRoom(BranchFalls(), 1.8f, 2f, 0.25f));
        batch.Four("Tree groans", 0.75f, () => InRoom(TreeGroans(), 4.2f, 2.2f, 0.3f));
        batch.Short("Finger cut", 0.65f, () => InRoom(FingerCut(), 3f, 2f, 0.28f));

        batch.Four("Rope hauled", 0.35f, () => InRoom(RopeHauled(), 1.6f, 2f, 0.25f));
        batch.Four("Bucket knocks", 0.35f, () => InRoom(BucketKnocks(), 2f, 2.4f, 0.35f));
        batch.Four("Bucket set down", 0.4f, () => InRoom(BucketDown(), 1.8f, 2f, 0.25f));
        batch.Short("Well holds on", 0.75f, () => InRoom(WellHolds(), 4f, 3.4f, 0.5f));
        batch.Short("Well lets go", 0.8f, () => InRoom(WellLetsGo(), 4f, 3.4f, 0.5f));
        batch.Air("Water pours", 0.06f, () => Turning(4f, loop => { float[] s = Empty(5f); Hiss(s, 0f, 5f, t => (1100f + 260f * Mathf.Sin(t * 37f), 0.8f, 0.5f)); for (int i = 0; i < 90; i++) Glide(s, R(0f, 4.8f), R(240f, 420f), R(520f, 900f), 0.05f, 40f, R(0.1f, 0.3f)); loop.Add(0f, s, 1f); }));
        batch.Four("Water spills", 0.6f, () => InRoom(WaterSpills(), 2.2f, 2.2f, 0.3f));

        batch.Four("Puppet claps", 0.4f, () => InRoom(PuppetClaps(), 1.6f, 1.6f, 0.2f));
        batch.Four("Puppet falls", 0.6f, () => InRoom(PuppetFalls(), 2.2f, 1.8f, 0.25f));
        batch.Short("Puppet turns", 0.55f, () => InRoom(PuppetTurns(), 3f, 1.8f, 0.25f));
        batch.Air("Strings creak", 0.04f, () => Turning(4f, loop => { for (float at = 0f; at < 4f; at += R(0.12f, 0.4f)) { float[] s = Empty(0.4f); Rub(s, 0f, 0.2f, Slats, t => (40f, Hump(t)), R(1.8f, 2.6f), 0.4f); Burst(s, R(0f, 0.1f), R(1400f, 2200f), 4f, 120f, 0.3f); loop.Add(at, s, R(0.4f, 1f)); } }));

        batch.Air("Flat drags", 0.07f, () => Turning(4f, loop => { float[] s = Empty(5f); Drag(s, 0f, 5f, 240f, 0.6f, t => 0.7f, 0.8f); Rub(s, 0f, 4.8f, Slats, t => (19f + 6f * Mathf.Sin(t * 23f), 0.6f + 0.3f * Mathf.Sin(t * 33f)), 0.9f, 0.8f); loop.Add(0f, s, 1f); }));
        batch.Four("Flat stands", 0.5f, () => InRoom(FlatStands(), 2f, 1.8f, 0.25f));
        batch.Four("Flat falls", 0.75f, () => InRoom(FlatFalls(), 3f, 2f, 0.3f));
        batch.Short("Somebody in the hall", 0.6f, () => InRoom(SomebodySits(), 4f, 2f, 0.35f));

        batch.Air("Chandelier rises", 0.06f, () => Turning(4f, loop => { float[] s = Empty(5f); Rub(s, 0f, 4.8f, Hinge, t => (11f + 4f * Mathf.Sin(t * 19f), 0.6f + 0.3f * Mathf.Sin(t * 31f)), 0.7f, 0.9f); for (int i = 0; i < 34; i++) Ring(s, R(0f, 4.6f), R(2600f, 5200f), 30f, R(0.03f, 0.12f)); loop.Add(0f, s, 1f); }));
        batch.Four("Pawl falls", 0.5f, () => InRoom(PawlFalls(), 2.4f, 2.4f, 0.35f));
        batch.Short("He looks up", 0.45f, () => InRoom(LooksUp(), 4f, 2.4f, 0.4f));
        batch.Four("Glass rains", 0.75f, () => InRoom(GlassRains(), 4.5f, 2.6f, 0.4f));
        batch.Short("He lands", 0.8f, () => InRoom(HeLands(), 4f, 2.6f, 0.45f));
        batch.Four("Bone turns", 0.25f, () => InRoom(BoneTurns(), 0.9f, 1.8f, 0.2f));
        batch.Four("Bone fits", 0.55f, () => InRoom(BoneFits(), 1.8f, 2.2f, 0.3f));
        batch.Four("Bone thrown", 0.65f, () => InRoom(BoneThrown(), 3f, 2.2f, 0.3f));
        batch.Short("Dead waltz", 0.55f, () => InRoom(DeadWaltz(), 9f, 2.8f, 0.45f));

        batch.Air("Room wedding", 0.014f, WeddingAir);
        batch.Four("Wax creaks", 0.35f, () => InRoom(WaxCreaks(), 2.4f, 2.2f, 0.35f));
        batch.Four("Cake breathes", 0.35f, () => InRoom(CakeBreathes(), 2.4f, 1.8f, 0.2f));
        batch.Air("Knife in cake", 0.06f, () => Turning(4f, loop => { float[] s = Empty(5f); Hiss(s, 0f, 5f, t => (760f + 240f * Mathf.Sin(t * 31f), 1.4f, 0.5f + 0.3f * Mathf.Sin(t * 47f))); for (int i = 0; i < 60; i++) Glide(s, R(0f, 4.8f), R(150f, 260f), R(300f, 520f), 0.05f, 38f, R(0.1f, 0.35f)); loop.Add(0f, s, 1f); }));
        batch.Four("Cake cut", 0.6f, () => InRoom(CakeCut(), 2.2f, 2f, 0.28f));
        batch.Four("Cake squeals", 0.8f, () => InRoom(CakeSqueals(), 3f, 2.4f, 0.35f));
        batch.Short("Cake looks", 0.6f, () => InRoom(CakeLooks(), 3.4f, 2.4f, 0.35f));
        batch.Four("Needle pulls", 0.3f, () => InRoom(NeedlePulls(), 1.2f, 1.6f, 0.18f));
        batch.Four("Thread snaps", 0.6f, () => InRoom(ThreadSnaps(), 1.6f, 2.2f, 0.3f));
        batch.Air("Bride turns", 0.05f, () => Turning(4f, loop => { float[] s = Empty(5f); Rub(s, 0f, 4.8f, Slats, t => (8f + 4f * Mathf.Sin(t * 19f), 0.6f + 0.4f * Mathf.Sin(t * 27f)), 2.1f, 0.7f); for (int i = 0; i < 16; i++) Burst(s, R(0f, 4.6f), R(1300f, 2100f), 3f, 150f, R(0.1f, 0.4f)); loop.Add(0f, s, 1f); }));
        batch.Short("Bride looks", 0.8f, () => InRoom(BrideLooks(), 4f, 2.6f, 0.4f));
        batch.Short("Bride reaches", 0.6f, () => InRoom(BrideReaches(), 3.6f, 2.2f, 0.3f));
        batch.Short("Bride sighs", 0.55f, () => InRoom(BrideSighs(), 4.4f, 2.8f, 0.45f));
        return batch.Report;
    }

    static Track Turning(float length, Action<Track> things)
    {
        var loop = new Track(length);
        Happen(loop, 1.4f, 1f, 0.2f, things);
        return loop;
    }

    // ---- The upside room

    // A fire that burns down, and the wood of a floor that hangs above you.
    static Track UpsideAir()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), flue = new Filter();
            float seed = 8.1f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 85f + 40f * gust, 0.8f);
                flue.Pass(noise, 260f + 70f * gust, 13f);
                return chest.Low * (0.35f + 0.3f * gust) + flue.Band * 0.03f * gust;
            };
        });
        Happen(loop, 1.2f, 0.5f, 0.25f, things =>
        {
            for (float at = 0.5f; at < Loop - 1f; at += R(0.3f, 1.6f))
            {
                float[] crackle = Empty(0.2f);
                Burst(crackle, 0f, R(1800f, 3600f), 3f, 160f, 0.5f);
                things.Add(at, crackle, R(0.03f, 0.09f), 0.2f);
            }
            foreach ((float at, float pitch, float side) in new[] { (9.4f, 0.7f, -0.4f), (27.8f, 0.6f, 0.5f), (40.2f, 0.8f, 0f) })
            {
                float[] board = Empty(1.2f);
                Rub(board, 0f, 0.8f, Plank, t => (17f - 6f * t, Hump(t)), pitch, 1f);
                things.Add(at, board, 0.1f, side);
            }
        });
        return loop;
    }

    // A heel and a toe on the other side of the boards, and one of them gives.
    static float[] StepAbove()
    {
        float[] sound = Empty(0.9f);
        Thud(sound, 0f, R(78f, 92f), 24f, 1f);
        Thud(sound, R(0.09f, 0.13f), R(120f, 140f), 34f, 0.5f);
        Rub(sound, 0.08f, 0.4f, Plank, t => (15f - 5f * t, Hump(t)), R(0.6f, 0.9f), 0.35f);
        return sound;
    }

    // ---- The air

    // Wind over broken panes, glass that ticks in its lead, and drops.
    static Track OrangeryAir()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), pane = new Filter(), crack = new Filter();
            float seed = 5.3f + ear * 0.8f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 150f + 130f * gust, 0.8f);
                pane.Pass(noise, 520f + 240f * gust, 17f);
                crack.Pass(noise, 1180f + 420f * gust, 24f);
                return chest.Low * (0.25f + 0.5f * gust) + (pane.Band * 0.045f + crack.Band * 0.02f) * gust * gust;
            };
        });
        Happen(loop, 2f, 0.35f, 0.4f, things =>
        {
            foreach (float at in new[] { 5.2f, 13.9f, 24.4f, 31.1f, 41.7f }) things.Add(at, Drop(R(620f, 980f)), R(0.1f, 0.2f), R(-0.7f, 0.7f));
            foreach (float at in new[] { 9.6f, 28.3f, 44.8f })
            {
                float[] tick = Empty(0.5f);
                for (int i = 0; i < 3; i++) Ring(tick, i * R(0.05f, 0.09f), R(2300f, 3900f), 44f, 0.4f);
                things.Add(at, tick, 0.12f, R(-0.8f, 0.8f));
            }
            float[] wood = Empty(1.8f);
            Rub(wood, 0f, 1.5f, Bark, t => (9f + 5f * t, Hump(t)), 0.7f, 1f);
            things.Add(19.2f, wood, 0.2f, 0.1f);
        });
        return loop;
    }

    // Cloth and wood keep everything small; a rope that swings, and a pew that gives a little.
    static Track TheatreAir()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), loft = new Filter();
            float seed = 3.7f + ear * 0.6f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 95f + 50f * gust, 0.8f);
                loft.Pass(noise, 390f + 90f * gust, 11f);
                return chest.Low * (0.35f + 0.35f * gust) + loft.Band * 0.03f * gust * gust;
            };
        });
        Happen(loop, 1f, 0.5f, 0.2f, things =>
        {
            foreach ((float at, float pitch, float side) in new[] { (7.3f, 0.8f, 0.6f), (22.6f, 1.2f, -0.5f), (39.4f, 0.9f, 0.2f) })
            {
                float[] pew = Empty(1f);
                Rub(pew, 0f, 0.7f, Plank, t => (22f - 8f * t, Hump(t)), pitch, 1f);
                things.Add(at, pew, 0.1f, side);
            }
            foreach (float at in new[] { 14.8f, 17.1f, 32.2f, 34.6f })
            {
                float[] rope = Empty(0.8f);
                Rub(rope, 0f, 0.6f, Slats, t => (31f, Hump(t)), 1.7f, 0.5f);
                things.Add(at, rope, 0.06f, -0.3f);
            }
            // One small bell, once.
            float[] bell = Empty(1f);
            Ring(bell, 0f, 3120f, 9f, 0.5f);
            Ring(bell, 0f, 4870f, 14f, 0.25f);
            things.Add(28.7f, bell, 0.05f, 0.7f);
        });
        return loop;
    }

    // A large empty floor: glass that touches glass, a string that gives, and far away three beats of a waltz.
    static Track BallroomAir()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), hall = new Filter();
            float seed = 8.1f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 110f + 60f * gust, 0.8f);
                hall.Pass(noise, 270f + 50f * gust, 14f);
                return chest.Low * (0.3f + 0.4f * gust) + hall.Band * 0.04f * gust * gust;
            };
        });
        Happen(loop, 2.6f, 0.3f, 0.6f, things =>
        {
            foreach (float at in new[] { 4.1f, 11.3f, 19.8f, 27.2f, 36.5f, 43.9f })
            {
                float[] glass = Empty(1.2f);
                for (int i = 0; i < 4; i++) Ring(glass, i * R(0.06f, 0.16f), R(2700f, 5100f), 16f, R(0.15f, 0.4f));
                things.Add(at, glass, 0.09f, R(-0.4f, 0.4f));
            }
            float[] gives = Empty(1.6f);
            Glide(gives, 0f, 196f, 171f, 0.9f, 4f, 0.6f);
            things.Add(15.4f, gives, 0.14f, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float[] beat = Empty(1f);
                foreach (float tone in i == 0 ? new[] { 110f } : new[] { 261.6f, 329.6f }) Glide(beat, 0f, tone, tone * 0.985f, 0.5f, 6f, 0.5f);
                things.Add(31.6f + i * 0.62f, beat, 0.07f, -0.6f);
            }
        });
        return loop;
    }

    // ---- The theatre itself

    // Rings along a rod, one after the other, and heavy cloth behind them.
    static float[] CurtainOpens()
    {
        float[] sound = Empty(4.4f);
        Hiss(sound, 0f, 3.5f, t => (700f + 300f * Mathf.Sin(t * 19f), 0.6f, 0.55f * Hump(Mathf.Pow(t, 0.8f))));
        Rub(sound, 0f, 3.4f, Slats, t => (15f + 12f * Hump(t), 0.7f * Hump(t)), 1.3f, 0.5f);
        for (int i = 0; i < 26; i++)
        {
            float at = 3.3f * Mathf.Pow(i / 26f, 0.85f) + R(0f, 0.05f);
            Ring(sound, at, R(1900f, 2700f), 40f, R(0.1f, 0.28f));
            Burst(sound, at, 2400f, 2f, 160f, 0.2f);
        }
        Thud(sound, 3.45f, 78f, 18f, 0.7f);
        return sound;
    }

    static float[] MirrorLights()
    {
        float[] sound = Empty(1.2f);
        Hiss(sound, 0f, 0.5f, t => (Mathf.Lerp(900f, 2400f, t), 0.8f, Hump(Mathf.Sqrt(t)) * 0.8f));
        Ring(sound, 0.05f, 1480f, 8f, 0.25f);
        Ring(sound, 0.05f, 2230f, 11f, 0.15f);
        return sound;
    }

    static float[] Clap(float pitch)
    {
        float[] sound = Empty(0.5f);
        Burst(sound, 0f, 1150f * pitch, 0.9f, 60f, 1.2f);
        Burst(sound, 0.004f, 2300f * pitch, 1.2f, 110f, 0.6f);
        Thud(sound, 0f, 210f * pitch, 45f, 0.5f);
        return sound;
    }

    // ---- Pruning

    static float[] ShearsBite()
    {
        float[] sound = Empty(0.9f);
        Hiss(sound, 0f, 0.13f, t => (Mathf.Lerp(3200f, 5200f, t), 2.4f, 0.8f * t));
        Iron(sound, 0.13f, R(1750f, 2050f), 26f, 0.5f);
        Burst(sound, 0.12f, 900f, 0.8f, 55f, 1f);
        Rub(sound, 0.1f, 0.1f, Twigs, t => (90f, 1f - t), 0.6f, 0.8f);
        return sound;
    }

    static float[] BranchFalls()
    {
        float[] sound = Empty(1f);
        float at = 0f;
        for (int i = 0; i < 4; i++)
        {
            float size = 1f / (1f + i);
            foreach ((float tone, float ring, float loud) in Twigs) Ring(sound, at, tone * R(0.5f, 0.62f), ring * 2f, loud * size * 0.4f);
            Burst(sound, at, R(700f, 1100f), 1f, 80f, 0.7f * size);
            at += R(0.05f, 0.15f);
        }
        return sound;
    }

    // It is old, and that was alive.
    static float[] TreeGroans()
    {
        float[] sound = Empty(3f);
        Rub(sound, 0f, 2.4f, Bark, t => (10f + 13f * Hump(t), Hump(Mathf.Sqrt(t))), R(0.6f, 0.75f), 1f);
        HookSound.Voice(sound, 0.15f, 2.1f, 1f, t => (R(0.98f, 1.02f) * (62f - 18f * t), 0.3f * Hump(t), 0.7f * Hump(Mathf.Sqrt(t))));
        for (int i = 0; i < 14; i++) Burst(sound, R(0f, 1.6f), R(900f, 2600f), 2f, 140f, R(0.1f, 0.4f));
        return sound;
    }

    // Not wood: a joint, and far away in the crown somebody who feels it.
    static float[] FingerCut()
    {
        float[] sound = Empty(2f);
        Iron(sound, 0f, 1850f, 26f, 0.4f);
        Burst(sound, 0.01f, 1500f, 1.4f, 90f, 1.2f);
        Burst(sound, 0.05f, 480f, 1f, 45f, 0.8f);
        Glide(sound, 0.03f, 300f, 120f, 0.12f, 22f, 0.6f);
        HookSound.Voice(sound, 0.22f, 1.3f, 0.9f, t => (410f - 190f * t, 0.6f * (1f - t), 0.55f * Hump(Mathf.Pow(t, 0.4f))));
        return sound;
    }

    // ---- The well

    static float[] RopeHauled()
    {
        float[] sound = Empty(0.8f);
        Hiss(sound, 0f, 0.42f, t => (Mathf.Lerp(800f, 1500f, t), 1.1f, 0.7f * Hump(Mathf.Sqrt(t))));
        Rub(sound, 0.02f, 0.45f, Slats, t => (34f + 20f * Hump(t), Hump(t)), R(1.1f, 1.3f), 0.5f);
        return sound;
    }

    static float[] BucketKnocks()
    {
        float[] sound = Empty(1.2f);
        float at = 0f;
        for (int i = 0; i < 2; i++)
        {
            foreach ((float tone, float ring, float size) in Pail) Ring(sound, at, tone * R(0.97f, 1.03f), ring, size * (0.6f - 0.25f * i));
            Thud(sound, at, 130f, 32f, 0.6f);
            at += R(0.14f, 0.24f);
        }
        Drops(sound, 0.1f, 0.8f, 4);
        return sound;
    }

    static void Drops(float[] sound, float from, float to, int count)
    {
        for (int i = 0; i < count; i++) Glide(sound, R(from, to), R(420f, 700f), R(900f, 1500f), 0.04f, 45f, R(0.1f, 0.3f));
    }

    static float[] BucketDown()
    {
        float[] sound = Empty(1f);
        Thud(sound, 0f, 118f, 26f, 0.8f);
        foreach ((float tone, float ring, float size) in Pail) Ring(sound, 0f, tone, ring * 1.4f, size * 0.4f);
        Hiss(sound, 0.03f, 0.35f, t => (620f + 300f * t, 1.4f, 0.5f * Hump(t)));
        return sound;
    }

    // The rope goes tight, and something down there breathes out below the water.
    static float[] WellHolds()
    {
        float[] sound = Empty(2.8f);
        Rub(sound, 0f, 0.9f, Slats, t => (12f + 25f * t, 1f - 0.4f * t), 0.8f, 1f);
        Thud(sound, 0f, 60f, 10f, 1f);
        for (int i = 0; i < 26; i++) Glide(sound, 0.35f + 1.8f * i / 26f + R(0f, 0.06f), R(70f, 130f), R(180f, 320f), R(0.07f, 0.13f), 20f, R(0.2f, 0.6f));
        HookSound.Voice(sound, 0.5f, 1.8f, 1f, t => (54f - 10f * t, 0.2f, 0.5f * Hump(t)));
        return sound;
    }

    static float[] WellLetsGo()
    {
        float[] sound = Empty(2.4f);
        foreach ((float tone, float ring, float size) in Pail) Ring(sound, 0f, tone, ring * 0.8f, size * 0.7f);
        Rub(sound, 0f, 0.2f, Hinge, t => (70f, 1f - t), 1.1f, 0.4f);
        Hiss(sound, 0.35f, 0.9f, t => (Mathf.Lerp(1300f, 420f, t), 0.7f, 1.4f * Mathf.Pow(1f - t, 1.6f)));
        Thud(sound, 0.35f, 52f, 9f, 1.1f);
        Drops(sound, 0.5f, 1.7f, 12);
        return sound;
    }

    static float[] WaterSpills()
    {
        float[] sound = Empty(1.4f);
        Hiss(sound, 0f, 0.6f, t => (Mathf.Lerp(1700f, 800f, t), 0.6f, 1.1f * Mathf.Pow(1f - t, 1.5f)));
        Drops(sound, 0.1f, 1f, 9);
        // The roots pull back.
        Rub(sound, 0.35f, 0.5f, Bark, t => (40f - 20f * t, 1f - t), 1.2f, 0.7f);
        return sound;
    }

    // ---- The puppet

    static float[] PuppetClaps()
    {
        float[] sound = Empty(0.9f);
        float at = 0f;
        for (int i = 0; i < 3; i++)
        {
            foreach ((float tone, float ring, float size) in Slats) Ring(sound, at, tone * R(3.4f, 3.7f), ring * 3f, size * 0.5f);
            Burst(sound, at, 1700f, 1.6f, 130f, 0.6f);
            at += R(0.13f, 0.17f);
        }
        return sound;
    }

    static float[] PuppetFalls()
    {
        float[] sound = Empty(1.4f);
        Burst(sound, 0f, 2600f, 4f, 120f, 0.5f);
        for (int i = 0; i < 11; i++)
        {
            float at = 0.06f + 0.6f * Mathf.Pow(i / 11f, 1.3f) + R(0f, 0.03f), size = 1f - i / 14f;
            foreach ((float tone, float ring, float loud) in Slats) Ring(sound, at, tone * R(2f, 3.6f), ring * 2.4f, loud * size * 0.45f);
            Thud(sound, at, R(180f, 260f), 50f, 0.3f * size);
        }
        return sound;
    }

    // Its neck, tooth by tooth.
    static float[] PuppetTurns()
    {
        float[] sound = Empty(2f);
        Rub(sound, 0f, 1.3f, Slats, t => (11f + 5f * t, 0.6f + 0.4f * Hump(t)), 1.6f, 1f);
        for (int i = 0; i < 8; i++) Burst(sound, 0.14f * i + R(0f, 0.03f), 1900f, 3f, 170f, 0.3f);
        Thud(sound, 1.34f, 240f, 40f, 0.7f);
        return sound;
    }

    // ---- The table above you

    // Half a second of air, then silver on linen, and everything on it a moment later.
    static float[] TrayFallsUp()
    {
        float[] sound = Empty(2.2f);
        Hiss(sound, 0f, 0.62f, t => (500f + 900f * t, 0.9f, 0.4f * t));
        Thud(sound, 0.62f, 118f, 24f, 1f);
        foreach ((float tone, float ring, float size) in new[] { (690f, 5f, 0.6f), (1510f, 7f, 0.4f), (2630f, 9f, 0.25f) }) Ring(sound, 0.62f, tone * R(0.96f, 1.04f), ring, size);
        for (int i = 0; i < 12; i++)
        {
            float at = 0.64f + 0.5f * Mathf.Pow(R(0f, 1f), 2f), tone = R(1900f, 4800f);
            Ring(sound, at, tone, R(24f, 50f), 0.35f * Mathf.Exp(-(at - 0.64f) * 4f));
            Burst(sound, at, tone, 2.5f, 240f, 0.2f);
        }
        return sound;
    }

    static float[] HookCatches()
    {
        float[] sound = Empty(1f);
        Burst(sound, 0f, 3400f, 3f, 200f, 0.8f);
        foreach ((float tone, float ring, float size) in new[] { (2140f, 9f, 0.7f), (3390f, 12f, 0.4f), (5230f, 16f, 0.2f) }) Ring(sound, 0f, tone * R(0.94f, 1.06f), ring, size);
        Rub(sound, 0.05f, 0.3f, Twigs, t => (46f, 1f - t), 1.8f, 0.25f);
        return sound;
    }

    // ---- The painted boards

    static float[] FlatStands()
    {
        float[] sound = Empty(1f);
        Thud(sound, 0f, 96f, 20f, 1f);
        foreach ((float tone, float ring, float size) in Slats) Ring(sound, 0f, tone, ring * 1.6f, size * 0.6f);
        Burst(sound, 0.01f, 1300f, 1f, 70f, 0.5f);
        return sound;
    }

    static float[] FlatFalls()
    {
        float[] sound = Empty(1.8f);
        Hiss(sound, 0f, 0.3f, t => (300f + 500f * t, 0.7f, 0.7f * t));
        Thud(sound, 0.3f, 64f, 11f, 1.3f);
        Burst(sound, 0.3f, 900f, 0.7f, 28f, 1f);
        foreach ((float tone, float ring, float size) in Slats) Ring(sound, 0.3f, tone * 0.8f, ring, size);
        for (int i = 0; i < 4; i++) Thud(sound, 0.45f + 0.1f * i, 150f, 40f, 0.4f / (i + 1f));
        return sound;
    }

    // A pew that gives, and a breath that was held for a long time.
    static float[] SomebodySits()
    {
        float[] sound = Empty(2.6f);
        Rub(sound, 0f, 0.8f, Plank, t => (18f + 14f * t, Hump(t)), 0.7f, 1f);
        Hiss(sound, 0.7f, 1.4f, t => (Mathf.Lerp(1500f, 520f, t), 1.3f, 0.8f * Hump(Mathf.Pow(t, 0.5f))));
        HookSound.Voice(sound, 0.8f, 1.2f, 1f, t => (92f - 30f * t, 0.2f, 0.3f * Hump(t)));
        return sound;
    }

    // ---- The ballroom itself

    static float[] PawlFalls()
    {
        float[] sound = Empty(1.2f);
        Rub(sound, 0f, 0.3f, Slats, t => (30f, Hump(t)), 1.2f, 0.5f);
        Iron(sound, 0.26f, R(480f, 560f), 13f, 0.8f);
        Thud(sound, 0.27f, 120f, 26f, 0.6f);
        for (int i = 0; i < 6; i++) Ring(sound, R(0.3f, 0.8f), R(2800f, 5000f), 22f, R(0.05f, 0.16f));
        return sound;
    }

    // A neck that has not turned for a long time, and a breath in.
    static float[] LooksUp()
    {
        float[] sound = Empty(2.6f);
        for (int i = 0; i < 9; i++) Crack(sound, 0.9f * Mathf.Pow(i / 9f, 1.4f) + R(0f, 0.03f), R(0.3f, 0.8f));
        Rub(sound, 0f, 1f, Slats, t => (17f, 0.6f * Hump(t)), 0.8f, 0.5f);
        Hiss(sound, 1.05f, 1.3f, t => (Mathf.Lerp(480f, 1250f, t), 2.2f, 0.8f * t * Mathf.Clamp01((1f - t) * 9f)));
        return sound;
    }

    static float[] GlassRains()
    {
        float[] sound = Empty(2.8f);
        Iron(sound, 0f, 340f, 6f, 0.7f);
        Thud(sound, 0f, 74f, 12f, 0.8f);
        for (int i = 0; i < 46; i++)
        {
            float at = 0.06f + 2f * Mathf.Pow(R(0f, 1f), 1.7f);
            Ring(sound, at, R(2300f, 6400f), R(18f, 46f), R(0.08f, 0.35f));
            if (i % 3 == 0) Burst(sound, at, R(3600f, 5600f), 1.5f, 90f, 0.3f);
        }
        return sound;
    }

    // Bare feet, and right after it nothing but glass.
    static float[] HeLands()
    {
        float[] sound = Empty(2f);
        foreach (float at in new[] { 0f, 0.05f })
        {
            Thud(sound, at, 66f, 13f, 1f);
            Burst(sound, at, 900f, 1.2f, 60f, 0.6f);
        }
        for (int i = 0; i < 4; i++) Crack(sound, 0.04f + i * 0.045f, R(0.3f, 0.6f));
        for (int i = 0; i < 5; i++) Ring(sound, R(0.5f, 1.3f), R(2800f, 4800f), 15f, 0.08f);
        return sound;
    }

    static void Crack(float[] sound, float at, float size)
    {
        float pitch = R(0.8f, 1.25f);
        foreach ((float tone, float ring, float much) in Dry) Ring(sound, at, tone * pitch, ring, much * size);
        Burst(sound, at, 1900f * pitch, 1.6f, 150f, size * 0.7f);
    }

    static float[] BoneTurns()
    {
        float[] sound = Empty(0.4f);
        Rub(sound, 0f, 0.16f, Dry, t => (60f, Hump(t)), 0.8f, 0.5f);
        Crack(sound, 0.1f, 0.5f);
        return sound;
    }

    static float[] BoneFits()
    {
        float[] sound = Empty(0.9f);
        Rub(sound, 0f, 0.18f, Dry, t => (44f, t), 0.6f, 0.6f);
        Crack(sound, 0.19f, 1f);
        Crack(sound, 0.215f, 0.6f);
        Thud(sound, 0.19f, 150f, 30f, 0.6f);
        return sound;
    }

    // Through the air, on the wood, and it bounces.
    static float[] BoneThrown()
    {
        float[] sound = Empty(1.9f);
        Hiss(sound, 0f, 0.65f, t => (Mathf.Lerp(500f, 1100f, Hump(t)), 1.4f, 0.5f * Hump(t)));
        for (int i = 0; i < 6; i++)
        {
            float at = 0.68f + 0.5f * (1f - Mathf.Pow(0.62f, i)), size = Mathf.Pow(0.66f, i);
            Crack(sound, at, size);
            Thud(sound, at, 135f, 28f, 0.6f * size);
        }
        return sound;
    }

    // Five bars for strings that were never tuned again and a horn. In the last bar one of them forgets to stop.
    static float[] DeadWaltz()
    {
        const float beat = 0.43f;
        float[] sound = Empty(7.4f), bass = { 110f, 146.8f, 164.8f, 110f, 110f };
        (float third, float fifth)[] above = { (261.6f, 329.6f), (293.7f, 349.2f), (293.7f, 415.3f), (261.6f, 329.6f), (261.6f, 311.1f) };
        for (int bar = 0; bar < 5; bar++)
        {
            float at = bar * 3f * beat;
            Bowed(sound, at, bass[bar], 0.7f, 0.55f);
            for (int i = 1; i < 3; i++)
            {
                Bowed(sound, at + i * beat + R(0f, 0.03f), above[bar].third, 0.24f, 0.26f);
                Bowed(sound, at + i * beat + R(0f, 0.03f), above[bar].fifth, 0.24f, 0.26f);
            }
        }
        foreach ((float at, float tone, float beats) in new[] { (0f, 659.3f, 2f), (2f, 523.3f, 1f), (3f, 587.3f, 2f), (5f, 698.5f, 1f), (6f, 659.3f, 1f), (7f, 622.3f, 1f), (8f, 659.3f, 1f), (9f, 523.3f, 2f), (11f, 493.9f, 1f), (12f, 440f, 4.4f) }) Bowed(sound, at * beat, tone, beats * beat * 0.95f, 0.4f);
        return sound;
    }

    // Two strings that nearly agree, and the scrape of the bow.
    static void Bowed(float[] sound, float at, float tone, float time, float size)
    {
        float flat = R(0.984f, 1.004f);
        for (int over = 1; over <= 4; over++)
            foreach (float beside in new[] { 1f, 1.007f }) Swell(sound, at, tone * flat * beside * over, time, size * 0.5f / Mathf.Pow(over, 1.15f));
        Hiss(sound, at, time, t => (tone * 4.2f, 3f, size * 0.16f * Hump(Mathf.Sqrt(t))));
    }

    static void Swell(float[] sound, float at, float tone, float time, float size)
    {
        int first = (int)(at * Rate), count = Mathf.Min((int)(time * Rate), sound.Length - first);
        float turn = R(0f, 6f), shakes = R(4.6f, 5.8f);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate, left = time - t;
            turn += 2f * Mathf.PI * tone * (1f + 0.006f * Mathf.Sin(t * shakes * 2f * Mathf.PI)) / Rate;
            sound[first + i] += Mathf.Sin(turn) * size * Mathf.Clamp01(t * 14f) * Mathf.Clamp01(left * 9f);
        }
    }

    // ---- The wedding hall

    // High and still; candles, wax that drops, and now and then a pew with somebody on it who does not move.
    static Track WeddingAir()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), vault = new Filter();
            float seed = 8.1f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 115f + 60f * gust, 0.8f);
                vault.Pass(noise, 610f + 130f * gust, 19f);
                return chest.Low * (0.3f + 0.35f * gust) + vault.Band * 0.035f * gust * gust;
            };
        });
        Happen(loop, 2.6f, 0.45f, 0.35f, things =>
        {
            foreach (float at in new[] { 3.4f, 11.2f, 18.9f, 26.3f, 37.6f, 45.1f })
            {
                float[] wax = Empty(0.3f);
                Thud(wax, 0f, R(310f, 420f), 60f, 0.5f);
                things.Add(at, wax, 0.07f, R(-0.7f, 0.7f));
            }
            foreach ((float at, float pitch, float side) in new[] { (8.7f, 0.7f, -0.6f), (30.5f, 0.85f, 0.5f) })
            {
                float[] pew = Empty(1.4f);
                Rub(pew, 0f, 1f, Plank, t => (14f - 5f * t, Hump(t)), pitch, 1f);
                things.Add(at, pew, 0.1f, side);
            }
            // Almost the first notes of what they would have played.
            foreach ((float at, float tone) in new[] { (21f, 196f), (21.9f, 261.6f), (23.4f, 246.9f) })
            {
                float[] pipe = Empty(2.4f);
                Hiss(pipe, 0f, 2.2f, t => (tone * 2f * (1f - 0.02f * t), 30f, 0.6f * Hump(Mathf.Sqrt(t))));
                things.Add(at, pipe, 0.09f, 0.3f);
            }
        });
        return loop;
    }

    static float[] WaxCreaks()
    {
        float[] sound = Empty(1.2f);
        Rub(sound, 0f, 0.7f, Slats, t => (10f + 9f * Hump(t), Hump(t)), R(2.3f, 2.8f), 0.8f);
        for (int i = 0; i < 5; i++) Burst(sound, R(0f, 0.6f), R(1500f, 2600f), 3f, 190f, R(0.1f, 0.35f));
        return sound;
    }

    // In, through something wet.
    static float[] CakeBreathes()
    {
        float[] sound = Empty(1.5f);
        Hiss(sound, 0f, 1.1f, t => (Mathf.Lerp(380f, 820f, t), 1.6f, 0.8f * Hump(Mathf.Pow(t, 1.4f))));
        for (int i = 0; i < 7; i++) Glide(sound, R(0.1f, 0.9f), R(140f, 200f), R(240f, 330f), 0.06f, 30f, R(0.05f, 0.2f));
        return sound;
    }

    static float[] CakeCut()
    {
        float[] sound = Empty(1.2f);
        Iron(sound, 0f, R(1900f, 2300f), 30f, 0.3f);
        Thud(sound, 0.02f, 92f, 24f, 0.7f);
        Hiss(sound, 0.04f, 0.5f, t => (Mathf.Lerp(900f, 340f, t), 1.2f, 1f * Mathf.Pow(1f - t, 1.4f)));
        for (int i = 0; i < 10; i++) Glide(sound, 0.05f + R(0f, 0.6f), R(260f, 420f), R(110f, 190f), 0.08f, 28f, R(0.15f, 0.45f));
        return sound;
    }

    static float[] CakeSqueals()
    {
        float[] sound = Empty(1.8f);
        float high = R(0.92f, 1.08f);
        HookSound.Voice(sound, 0f, 0.9f, 1f, t => (high * (430f + 260f * Hump(Mathf.Sqrt(t))), 0.55f, 0.9f * Hump(Mathf.Pow(t, 0.4f))));
        Hiss(sound, 0f, 0.7f, t => (1900f + 500f * Hump(t), 1.8f, 0.5f * Hump(Mathf.Sqrt(t))));
        for (int i = 0; i < 8; i++) Glide(sound, R(0.5f, 1.2f), R(180f, 260f), R(90f, 130f), 0.09f, 24f, R(0.1f, 0.35f));
        return sound;
    }

    // A lid that comes loose from something wet, and then it holds its breath.
    static float[] CakeLooks()
    {
        float[] sound = Empty(2.2f);
        for (int i = 0; i < 16; i++) Glide(sound, 0.35f * Mathf.Pow(i / 16f, 0.7f), R(300f, 520f), R(700f, 1200f), 0.04f, 42f, R(0.2f, 0.5f));
        Hiss(sound, 0.4f, 1.2f, t => (Mathf.Lerp(420f, 1250f, t), 1.5f, 0.9f * Hump(Mathf.Pow(t, 1.8f))));
        Thud(sound, 0.42f, 49f, 6f, 0.8f);
        return sound;
    }

    static float[] NeedlePulls()
    {
        float[] sound = Empty(0.6f);
        Burst(sound, 0f, 2900f, 4f, 170f, 0.4f);
        Hiss(sound, 0.03f, 0.35f, t => (Mathf.Lerp(2100f, 3400f, t), 3f, 0.6f * Hump(t)));
        Rub(sound, 0.03f, 0.3f, Twigs, t => (120f, 0.4f * Hump(t)), 1.2f, 0.3f);
        return sound;
    }

    static float[] ThreadSnaps()
    {
        float[] sound = Empty(0.9f);
        Burst(sound, 0f, 3300f, 2f, 120f, 1f);
        Glide(sound, 0f, 1250f, 420f, 0.12f, 30f, 0.6f);
        // The tear gives a little more.
        Hiss(sound, 0.06f, 0.4f, t => (1500f + 900f * Mathf.Sin(t * 60f), 1f, 0.8f * (1f - t)));
        return sound;
    }

    static float[] BrideLooks()
    {
        float[] sound = Empty(3.2f);
        for (int i = 0; i < 4; i++) Burst(sound, 0.05f * i, R(1100f, 1900f), 2.4f, 110f, 0.7f);
        Thud(sound, 0.16f, 55f, 7f, 1.1f);
        Hiss(sound, 0.2f, 1.7f, t => (Mathf.Lerp(700f, 1900f, t), 1.2f, 0.9f * Hump(Mathf.Pow(t, 1.6f))));
        HookSound.Voice(sound, 0.25f, 1.8f, 0.9f, t => (185f + 60f * t, 0.45f, 0.5f * Hump(Mathf.Pow(t, 1.4f))));
        return sound;
    }

    // A shoulder that goes the wrong way.
    static float[] BrideReaches()
    {
        float[] sound = Empty(2.4f);
        Rub(sound, 0f, 0.9f, Slats, t => (9f + 14f * t, 0.5f + 0.5f * t), 1.4f, 1f);
        for (int i = 0; i < 7; i++) Burst(sound, 0.12f * i + R(0f, 0.04f), R(900f, 1700f), 2f, 100f, 0.6f);
        Thud(sound, 0.88f, 170f, 30f, 0.8f);
        Hiss(sound, 0.9f, 1.1f, t => (640f - 200f * t, 1.3f, 0.4f * Hump(t)));
        return sound;
    }

    static float[] BrideSighs()
    {
        float[] sound = Empty(3f);
        Hiss(sound, 0f, 2.2f, t => (Mathf.Lerp(1500f, 430f, t), 1.1f, 0.9f * Hump(Mathf.Pow(t, 0.6f))));
        HookSound.Voice(sound, 0.2f, 2f, 0.8f, t => (230f - 85f * t, 0.3f, 0.45f * Hump(Mathf.Pow(t, 0.6f))));
        return sound;
    }
}

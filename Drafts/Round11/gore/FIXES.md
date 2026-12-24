# gore: slime, blood and a face to be afraid of
Against Drafts/Round11/Merged. The new files are in Assets/ of this part.

## Assets/Editor/Models/Demon.cs

OLD
```
using UnityEngine;
```
NEW
```
using UnityEngine;
using UnityEngine.Rendering;
```

OLD
```
    const uint Layer = 2;
```
NEW
```
    const uint Layer = DemonLook.Own;
```

OLD
```
    static readonly List<DemonJoint> joints = new List<DemonJoint>();
```
NEW
```
    static readonly List<DemonJoint> joints = new List<DemonJoint>();
    static DemonPart flesh;
```

OLD
```
            Skin(model, "Shoe" + which, foot, k => Foot(k, side));
        }
```
NEW
```
            Skin(model, "Shoe" + which, foot, k => Foot(k, side));
        }
        Loose(model, "Slime", head, DemonGore.Slime());
        Loose(model, "Splash", null, DemonGore.Splash());
        Loose(model, "Shade", null, DemonGore.Shade());
        Loose(model, "Blood drop", null, DemonGore.Drop());
```

OLD
```
        Living(model, "Mouth", head, DemonMouth.Build);
```
NEW
```
        Living(model, "Mouth", head, DemonMouth.Build);
        Living(model, "Scare flesh", head, DemonFlesh.Build);
        flesh = parts[parts.Count - 1];
        parts.Remove(flesh);
```

OLD
```
        Sculpt[] shut = { make(0), make(1), make(2), make(Last) };
        Keep(model, name, parent, shut, new Sculpt[0], shut[Last]);
```
NEW
```
        Func<int, Sculpt> whole = Bloody(name, make, out List<int> roots);
        Sculpt[] shut = { whole(0), whole(1), whole(2), whole(Last) };
        Keep(model, name, parent, shut, new Sculpt[0], shut[Last], roots);
```

OLD
```
        Sculpt[] shut = { make(0, false), make(1, false), make(2, false), make(Last, false) }, open = { make(0, true), make(1, true), make(2, true), make(Last, true) };
```
NEW
```
        Func<int, Sculpt> closed = Bloody(name, k => make(k, false), out List<int> roots), wide = Bloody(name, k => make(k, true), out _);
        Sculpt[] shut = { closed(0), closed(1), closed(2), closed(Last) }, open = { wide(0), wide(1), wide(2), wide(Last) };
```

OLD
```
        Keep(model, name, parent, shut, open, open[Last]);
```
NEW
```
        Keep(model, name, parent, shut, open, open[Last], roots);
    }

    // With the blood that ran down it, the same runs at every stage.
    static Func<int, Sculpt> Bloody(string name, Func<int, Sculpt> make, out List<int> roots)
    {
        var all = roots = new List<int>();
        return k =>
        {
            Sculpt sculpt = make(k);
            all.Clear();
            DemonGore.Runs(name, sculpt, all);
            return sculpt;
        };
```

OLD
```
    static void Keep(Model model, string name, Transform parent, Sculpt[] shut, Sculpt[] open, Sculpt fullest)
```
NEW
```
    static void Keep(Model model, string name, Transform parent, Sculpt[] shut, Sculpt[] open, Sculpt fullest, List<int> roots)
```

OLD
```
        var part = new DemonPart { Filter = filter, Shut = All(shut, "shut"), Open = All(open, "open") };
```
NEW
```
        var part = new DemonPart { Filter = filter, Shut = All(shut, "shut"), Open = All(open, "open"), Late = DemonGore.Late(name, shut[Last], roots), Roots = roots.ToArray() };
```

OLD
```
        parts.Add(part);
    }

```
NEW
```
        parts.Add(part);
    }

    // What gets its shape while he moves, so it cannot be made lighter or measured beforehand.
    static void Loose(Model model, string name, Transform parent, Sculpt sculpt)
    {
        Transform part = model.Living(name, parent, sculpt, sculpt);
        part.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

```

OLD
```
        (lamp.type, lamp.range, lamp.color, lamp.shadows, lamp.enabled) = (LightType.Point, 2.2f, new Color(1f, 0.62f, 0.4f), LightShadows.None, false);
```
NEW
```
        (lamp.type, lamp.range, lamp.color, lamp.shadows, lamp.enabled) = (LightType.Point, 2.2f, new Color(1f, 0.62f, 0.4f), LightShadows.None, false);
        lamp.GetUniversalAdditionalLightData().renderingLayers = 1 | Layer;
```

OLD
```
        look.Sheen = sheen;
```
NEW
```
        look.Sheen = sheen;
        look.Mouth = parts.FindIndex(p => p.Filter.name == "Mouth");
        look.Flesh = flesh;
        flesh.Filter.gameObject.SetActive(false);
        look.Slime = new DemonSlime { Filter = Named("Slime").GetComponent<MeshFilter>(), Threads = DemonMouth.Threads };
        look.Splash = new DemonSplash { Filter = Named("Splash").GetComponent<MeshFilter>() };
        look.Shade = Named("Shade").GetComponent<MeshRenderer>();
        look.Shade.gameObject.SetActive(false);
        look.Shade.renderingLayerMask = Named("Splash").GetComponent<MeshRenderer>().renderingLayerMask = DemonLook.Unlit;
        look.Drops = new DemonDrops { Drop = Named("Blood drop").gameObject };
        foreach (Transform hidden in new[] { look.Splash.Filter.transform, look.Drops.Drop.transform }) hidden.gameObject.SetActive(false);
```

## Assets/Editor/Models/DemonBody.cs

OLD
```
    static readonly Paint Cloth = Paint.Of("#ffffff", 0.08f).With(Pattern.Cloth, "#0c0506", 4f), Gold = Paint.Of("#ffffff", 0.3f, 0.75f);
```
NEW
```
    static readonly Paint Cloth = Paint.Of("#ffffff", 0.08f).With(Pattern.Cloth, "#0c0506", 4f), Gold = Paint.Of("#ffffff", 0.3f, 0.75f), Limbs = Paint.Of("#ffffff", 0.3f).With(Pattern.Leather, "#120406", 15f);
```

OLD
```
    static void Limb(Sculpt sculpt, int k, int rows, float length, float before, float beforeEnd, float after, float afterEnd, float bare, float side, Color cloth, float knob)
```
NEW
```
    static void Limb(Sculpt sculpt, int k, int rows, float length, float before, float beforeEnd, float after, float afterEnd, float bare, float side, Color cloth, float knob, int columns)
```

OLD
```
        float Rag(float c) => bare + 0.13f * (Flesh.Noise(V(Mathf.Sin(c * 2f * Mathf.PI) * 3f, Mathf.Cos(c * 2f * Mathf.PI) * 3f, side + length), 1.3f) - 0.5f);
```
NEW
```
        // Three rows round off either end, the others share the rest.
        float Along(float row)
        {
            float end = 2f / (rows - 1f), near = Mathf.Min(row, 1f - row), r = near < end ? 0.08f * (1f - Mathf.Cos(near / end * Mathf.PI / 2f)) : Mathf.Lerp(0.08f, 0.5f, (near - end) / (0.5f - end));
            return row < 0.5f ? r : 1f - r;
        }
        float Rag(float c) => bare + 0.2f * (Flesh.Noise(V(Mathf.Sin(c * 2f * Mathf.PI) * 3f, Mathf.Cos(c * 2f * Mathf.PI) * 3f, side + length), 1.3f) - 0.5f);
```

OLD
```
        sculpt.Hide(bare < 1f ? DemonHead.Skins : Cloth, rows, 12, (r, c) =>
```
NEW
```
        sculpt.Hide(bare < 1f ? Limbs : Cloth, rows, columns, (row, c) =>
```

OLD
```
            float around = c * 2f * Mathf.PI, muscle = Mathf.Sin(Mathf.Clamp01(r * 1.15f) * Mathf.PI);
```
NEW
```
            float r = Along(row), around = c * 2f * Mathf.PI, muscle = Mathf.Sin(Mathf.Clamp01(r * 1.15f) * Mathf.PI);
```

OLD
```
            return V(Mathf.Sin(around) * wide * cap, end - r * (length + end + 0.02f), Mathf.Cos(around) * wide * cap);
        }, (p, n, r, c) =>
```
NEW
```
            return V(Mathf.Sin(around) * wide * cap, end - r * (length + end + 0.02f), Mathf.Cos(around) * wide * cap);
        }, (p, n, row, c) =>
```

OLD
```
            float past = r - Rag(c);
            Color sleeve = Color.Lerp(Worn(k, cloth, p), DemonHead.Pit, 0.85f * g * Flesh.Bell(past, 0.05f));
            return Color.Lerp(sleeve, Raw(p, n, Strings(r, c)), k == 0 ? 0f : Flesh.Step(0f, 0.03f, past));
```
NEW
```
            float r = Along(row), past = r - Rag(c), string1 = Strings(r, c);
            // The sleeve ends in a dark wet edge.
            Color sleeve = Color.Lerp(Worn(k, cloth, p), DemonHead.Black, 0.95f * g * Flesh.Step(-0.16f, -0.02f, past));
            // Pale tendons with a dark groove beside them, and tears down to the bone.
            Color skin = Color.Lerp(Raw(p, n, string1), Sinew * 0.8f, 0.55f * g * Flesh.Step(0.8f, 1f, string1));
            float torn = Flesh.Step(0.6f, 0.68f, Flesh.Noise(V(p.x, p.y * 0.35f, p.z) + V(side, length, 0f), 26f));
            skin = Color.Lerp(skin, Color.Lerp(DemonHead.Blood, DemonHead.Black, Flesh.Noise(p, 80f)), 0.9f * torn * g);
            return Color.Lerp(sleeve, skin, k == 0 ? 0f : Flesh.Step(0f, 0.03f, past));
```

OLD
```
        Limb(sculpt, k, 11, Upper(k), 0.056f, 0.046f, 0.05f, 0.034f, new[] { 1.4f, 1.4f, 0.9f, 0.66f }[k], side, Jacket, 0.014f);
```
NEW
```
        Limb(sculpt, k, 14, Upper(k), 0.056f, 0.046f, 0.05f, 0.034f, new[] { 1.4f, 1.4f, 0.8f, 0.55f }[k], side, Jacket, 0.01f, 17);
```

OLD
```
        Limb(sculpt, k, 14, Lower(k), 0.045f, 0.037f, 0.034f, 0.024f, new[] { 1.4f, 0.86f, 0.5f, 0.26f }[k], side, Jacket, 0.013f);
```
NEW
```
        Limb(sculpt, k, 17, Lower(k), 0.045f, 0.037f, 0.034f, 0.024f, new[] { 1.4f, 0.86f, -0.3f, -0.3f }[k], side, Jacket, 0.01f, 17);
```

OLD
```
            float held = new[] { 1f, 1f, 0.6f, 0f }[k];
            sculpt.Cord(Gold, 11, 4, t => V(Mathf.Sin(t * 2f * Mathf.PI) * 0.0395f, -y * M(k, 1f, 0.7f), Mathf.Cos(t * 2f * Mathf.PI) * 0.0395f), (r, c) => thick * held, Vector3.up, (p, n, r, c) => Color.Lerp(color, DemonHead.Blood, 0.7f * g(k)));
```
NEW
```
            float held = new[] { 1f, 1f, 0f, 0f }[k];
            sculpt.Cord(Gold, 9, 3, t => V(Mathf.Sin(t * 2f * Mathf.PI) * 0.0395f, -y * M(k, 1f, 0.7f), Mathf.Cos(t * 2f * Mathf.PI) * 0.0395f), (r, c) => thick * held, Vector3.up, (p, n, r, c) => Color.Lerp(color, DemonHead.Blood, 0.7f * g(k)));
```

OLD
```
        Limb(sculpt, k, 11, Thigh(k), 0.082f, 0.059f, 0.082f, 0.05f, 1.4f, side, Trousers, 0.01f);
```
NEW
```
        Limb(sculpt, k, 11, Thigh(k), 0.082f, 0.059f, 0.082f, 0.05f, 1.4f, side, Trousers, 0.01f, 12);
```

OLD
```
        Limb(sculpt, k, 13, Shin(k), 0.058f, 0.05f, 0.046f, 0.03f, new[] { 1.4f, 1.4f, 0.72f, 0.46f }[k], side, Trousers, 0.013f);
```
NEW
```
        Limb(sculpt, k, 13, Shin(k), 0.058f, 0.05f, 0.046f, 0.03f, new[] { 1.4f, 1.4f, 0.72f, 0.46f }[k], side, Trousers, 0.013f, 12);
```

## Assets/Editor/Models/DemonHead.cs

OLD
```
    static readonly Color Wood = Flesh.Of("#a89e85"), OldWood = Flesh.Of("#57492f"), Rouge = Flesh.Of("#6e2a24"), Own = Flesh.Of("#4d483c"), Hair = Flesh.Of("#141110"), Raw = Flesh.Of("#7a2a22"), Scar = Flesh.Of("#8a5a40"), Vein = Flesh.Of("#2b0a1b");
```
NEW
```
    static readonly Color Wood = Flesh.Of("#a89e85"), OldWood = Flesh.Of("#57492f"), Rouge = Flesh.Of("#6e2a24"), Own = Flesh.Of("#4d483c"), Hair = Flesh.Of("#141110"), Raw = Flesh.Of("#7a2a22"), Scar = Flesh.Of("#8a5a40"), Vein = Flesh.Of("#2b0a1b"), Sinew = Flesh.Of("#8a5546");
```

OLD
```
    public static readonly Paint Skins = Paint.Of("#ffffff", 0.16f).With(Pattern.Leather, "#120406", 15f), Moist = Paint.Of("#ffffff", 0.45f), Dry = Paint.Of("#ffffff", 0.2f);
```
NEW
```
    public static readonly Paint Skins = Paint.Of("#ffffff", 0.6f).With(Pattern.Leather, "#120406", 15f), Moist = Paint.Of("#ffffff", 0.45f), Dry = Paint.Of("#ffffff", 0.2f);
    // Below 0.9 the shader takes everything indoors for dull, above 0.95 it is a mirror.
    public static readonly Paint Wet = Paint.Of("#ffffff", 0.93f);
```

OLD
```
    static float Smooth(float v) => Mathf.SmoothStep(0f, 1f, v);

```
NEW
```
    static float Smooth(float v) => Mathf.SmoothStep(0f, 1f, v);

    // Strings under a skin that is too thin, from the cheekbones down to the jaw: how much there are any here, and from 0 between them to 1 on top of one.
    static (float much, float on) Strings(DemonSkull s, Vector3 p, float turn, float high, float far)
    {
        float u = Mathf.Abs(turn) / s.Wide, much = s.G * Flesh.Step(0.18f, 0.45f, u) * (1f - Flesh.Step(1.3f, 1.7f, u)) * Flesh.Step(0.012f, 0.035f, far) * (1f - Flesh.Step(0.2f, 0.25f, high));
        return (much, Mathf.Pow(Mathf.Abs(Mathf.Sin((turn + 13f * Flesh.Noise(p, 14f) + high * 70f) * Mathf.PI / 11f)), 0.6f));
    }

```

OLD
```
        lift += around * g * 0.006f * (wave > 0f ? wave * 0.8f : -Mathf.Pow(-wave, 0.6f));
```
NEW
```
        // With the jaw down they are pulled flat.
        lift += around * g * 0.006f * (1f - 0.7f * s.Open) * (wave > 0f ? wave * 0.8f : -Mathf.Pow(-wave, 0.6f));
        (float much, float on) = Strings(s, p, turn, high, far);
        lift += much * 0.0045f * (on - 0.6f);
```

OLD
```
            (Vector3 eye, float size) = s.Eye(side, false);
            float around = new Vector2(p.x - eye.x, (p.y - eye.y) * 0.92f).magnitude / size;
            if (p.z > 0f) skin = Color.Lerp(skin, Bruise * 0.7f, 0.9f * (1f - Flesh.Step(1.15f, 2f, around + 0.4f * (blotch - 0.5f))));
```
NEW
```
            Vector3 eye = s.Eye(side, false).at;
            float around = new Vector2(p.x - eye.x, (p.y - eye.y) * 0.92f).magnitude / s.Socket(side);
            if (p.z > 0f) skin = Color.Lerp(skin, Color.Lerp(Bruise * 0.7f, Pit, s.G), 0.95f * (1f - Flesh.Step(1.15f, 2f, around + 0.4f * (blotch - 0.5f))));
```

OLD
```
        }
        // The holes of the snout.
```
NEW
```
        }
        (float much, float on) = Strings(s, p, turn, high, far);
        skin = Color.Lerp(skin, Color.Lerp(Pit, Sinew, on), much * Mathf.Abs(on - 0.55f) * 1.1f);
        // The holes of the snout.
```

OLD
```
            sculpt.Hide(Moist, 4, 49, (r, c) =>
```
NEW
```
            sculpt.Hide(Wet, 4, 49, (r, c) =>
```

OLD
```
            float hang = y < 0f ? 1f + 0.16f * s.G * r : 1f, far = size * Mathf.Lerp(0.9f - 0.05f * s.Open, 1.34f, r) * hang;
            float shut = y > 0f ? 1f - s.Hood(-side * x) * y : 1f, rimX = x * size * 0.95f, rimY = y * size * 0.95f * shut;
```
NEW
```
            float hang = y < 0f ? 1f + 0.16f * s.G * r : 1f, far = Mathf.Lerp(0.88f * size, 1.34f * s.Socket(side), r) * hang;
            float shut = y > 0f ? 1f - s.Hood(side, -side * x) * y : 1f + s.Sag(side) * y, rimX = x * size * 0.95f, rimY = y * size * 0.95f * shut;
```

OLD
```
            Vector3 p = Vector3.Lerp(rim, V(skin.x, skin.y, Mathf.Max(skin.z, eye.z - size)), Flesh.Step(0.02f, 0.75f, r));
```
NEW
```
            Vector3 p = Vector3.Lerp(rim, V(skin.x, skin.y, Mathf.Max(skin.z, eye.z - size)), Flesh.Step(0.02f, 0.75f, r));
            // Over the ball, never through it.
            if ((p - eye).magnitude < size * 1.08f) p = eye + (p - eye).normalized * (size * 1.08f);
```

OLD
```
            Color lid = Color.Lerp(Color.Lerp(Blood * 1.6f, Bruise * 0.85f, Flesh.Step(0f, 0.25f, r)), Bruise * 0.75f, Flesh.Step(0.5f, 1f, r));
```
NEW
```
            Color lid = Color.Lerp(Color.Lerp(Blood * 1.6f, Bruise * 0.85f, Flesh.Step(0f, 0.25f, r)), Bruise * 0.75f, Flesh.Step(0.5f, 1f, r));
            // A red edge, and then the shade of the socket.
            lid = Color.Lerp(lid, Black, s.G * s.G * Flesh.Step(0.05f, 0.2f, r) * (1f - 0.75f * Flesh.Step(0.55f, 1f, r)));
```

## Assets/Editor/Models/DemonHorns.cs

OLD
```
    static readonly Paint White = Paint.Of("#ffffff", 0.42f, 0f, 0.06f), Core = Paint.Of("#ffffff", 0.5f, 0f, 0.08f), Bone = Paint.Of("#ffffff", 0.22f).With(Pattern.Leather, "#0c0705", 9f);
```
NEW
```
    static readonly Paint White = Paint.Of("#ffffff", 0.95f, 0f, 0.05f), Core = Paint.Of("#ffffff", 0.95f), Bone = Paint.Of("#ffffff", 0.22f).With(Pattern.Leather, "#0c0705", 9f);
```

OLD
```
        float size = s.Eye(side, isOpen).size, iris = new[] { 24f, 19f, 15f, 14f }[stage] * (isOpen ? 1f - 0.34f * s.G : 1f), pupil = new[] { 8.5f, 6f, 4.6f, 4.2f }[stage] * (isOpen ? 1f - 0.4f * s.G : 1f);
```
NEW
```
        float size = s.Eye(side, isOpen).size, iris = new[] { 24f, 19f, 14f, 13f }[stage], pupil = new[] { 8.5f, 5.4f, 5f, 5f }[stage] * (isOpen ? 1f - 0.2f * s.G : 1f), gone = Flesh.Step(0.5f, 0.8f, s.G);
```

OLD
```
        Color white = Color.Lerp(Flesh.Of("#a59c80"), Flesh.Of("#a88a34"), s.G), sick = Color.Lerp(Flesh.Of("#3a1d16"), Flesh.Of("#6b1208"), s.G), ring = Color.Lerp(Flesh.Of("#6f7a72"), Flesh.Of("#a5120a"), Flesh.Step(0f, 0.8f, s.G));
```
NEW
```
        Color white = Color.Lerp(Flesh.Of("#a59c80"), Flesh.Of(isOpen ? "#525c42" : "#7d8768"), s.G), sick = Color.Lerp(Flesh.Of("#3a1d16"), Flesh.Of("#6b1208"), s.G), ring = Flesh.Of("#6f7a72");
        // Under the brow it is always dark.
        float Shade(Vector3 on) => Mathf.Lerp(1f, 0.06f, s.G * Flesh.Step(-0.12f, 0.4f, on.y / size + 0.35f * Mathf.Abs(on.x / size)));
        // Where vessels burst the white is full of blood: one large pool in the left eye, two in the right.
        float Pool(Vector3 on, Vector3 middle, float wide) => Flesh.Step(wide, wide * 0.7f, (on.normalized - middle.normalized).magnitude + 0.3f * (Flesh.Noise(on, 75f) - 0.5f));
```

OLD
```
        Dish(White, 7, 26, iris * 0.98f, 112f, 0f, (r, c) =>
```
NEW
```
        Dish(White, 9, 24, iris * 0.98f, 112f, 0f, (r, c) =>
```

OLD
```
            Color sallow = Color.Lerp(white, Flesh.Of("#8a4a18"), s.G * Flesh.Step(iris + 6f, 58f, at + 22f * (cloud - 0.5f)));
            return Color.Lerp(sallow * (0.75f + 0.35f * cloud), sick, 0.92f * Flesh.Step(s.M(18f, 26f), s.M(66f, 72f), at + 30f * (cloud - 0.5f)));
```
NEW
```
            Color sallow = Color.Lerp(white, Flesh.Of("#7a6a34"), s.G * Flesh.Step(iris + 6f, 50f, at + 22f * (cloud - 0.5f)));
            Vector3 on = On(at, c * 2f * Mathf.PI, 0f);
            float blood = side < 0f ? Pool(on, V(-0.75f, -0.3f, 0.75f), 0.5f) : Mathf.Max(Pool(on, V(0.6f, 0.62f, 0.8f), 0.42f), Pool(on, V(-0.55f, -0.75f, 0.7f), 0.34f));
            sallow = Color.Lerp(sallow, Color.Lerp(Flesh.Of("#5e0705"), Flesh.Of("#2c0304"), cloud), 0.93f * blood * Flesh.Step(0.2f, 0.8f, s.G));
            return Color.Lerp(sallow * (0.75f + 0.35f * cloud), sick, 0.92f * Flesh.Step(s.M(18f, 24f), s.M(66f, 46f), at + 30f * (cloud - 0.5f))) * Shade(on);
        });
        Dish(Core, 4, 20, pupil, iris * 1.03f, 0.0007f, (r, c) =>
        {
            Color seen = r > 0.99f ? ring * 0.15f : ring * ((0.55f + 0.6f * Mathf.Abs(Mathf.Sin(c * 2f * Mathf.PI * 11f + 2f * r))) * (r < 0.1f ? 0.3f : 1f));
            // What is left of it is a stain in the white.
            Vector3 on = On(Mathf.Lerp(pupil, iris, r), c * 2f * Mathf.PI, 0f);
            return Color.Lerp(seen, white * (Mathf.Lerp(0.45f, 0.93f, r) * Shade(on)), gone);
```

OLD
```
        });
        Dish(Core, 4, 20, pupil, iris * 1.03f, 0.0007f, (r, c) => r > 0.99f ? ring * 0.12f : ring * ((0.55f + 0.6f * Mathf.Abs(Mathf.Sin(c * 2f * Mathf.PI * 11f + 2f * r))) * (r < 0.1f ? 0.3f : 1f)));
```
NEW
```
        });
```

OLD
```
            float around = (i + (float)random.NextDouble() * 0.7f) / 20f * 2f * Mathf.PI, reach = Mathf.Max(iris + 4f, Mathf.Lerp(20f, 44f, (float)random.NextDouble())), own = (float)random.NextDouble() * 6f, wide = s.M(0.0003f, 0.0019f) * (i % 3 == 0 ? 1.35f : 0.8f);
            sculpt.Hide(White, 9, 2, (r, c) =>
```
NEW
```
            float around = (i + (float)random.NextDouble() * 0.7f) / 20f * 2f * Mathf.PI, reach = Mathf.Max(iris + 4f, Mathf.Lerp(17f, 40f, (float)random.NextDouble())), own = (float)random.NextDouble() * 6f, wide = s.M(0.0003f, 0.0019f) * (i % 3 == 0 ? 1.35f : 0.8f);
            sculpt.Hide(White, 7, 2, (r, c) =>
```

OLD
```
            }, (p, n, r, c) => Color.Lerp(Flesh.Of("#4a0805"), Flesh.Of("#8a1a0c"), r));
```
NEW
```
            }, (p, n, r, c) => Color.Lerp(Flesh.Of("#4a0805"), Flesh.Of("#8a1a0c"), r) * Shade(p));
```

## Assets/Editor/Models/DemonMouth.cs

OLD
```
    const int UpperTeeth = 21, LowerTeeth = 20;
    static readonly Paint Wet = Paint.Of("#ffffff", 0.62f);
```
NEW
```
    const int UpperTeeth = 21, LowerTeeth = 20;
```

OLD
```
    static readonly Tooth[] Teeth = Grow();
```
NEW
```
    static readonly Tooth[] Teeth = Grow();
    // Where the points of every tooth begin, 4 rows of 7.
    static readonly int[] first = new int[Teeth.Length];
```

OLD
```
            float u = ((i + 0.5f) / count * 2f - 1f) * (isSecond ? 0.8f : 0.94f), away = Mathf.Abs(u), size = i % 7 == 3 ? 0.45f : i % 3 == 1 ? R(0.95f, 1.35f) : R(0.6f, 0.95f);
```
NEW
```
            float u = ((i + 0.5f) / count * 2f - 1f) * (isSecond ? 0.8f : 0.94f), away = Mathf.Abs(u), size = i % 7 == 3 ? 0.28f : i % 5 == 1 ? R(1.25f, 1.6f) : i % 3 == 1 ? R(0.85f, 1.2f) : R(0.45f, 0.9f);
```

OLD
```
            Color old = Flesh.Of("#35100f"), gum = Flesh.Of("#4a1a30"), edge = Flesh.Of("#26081a");
```
NEW
```
            Color old = Flesh.Of("#35100f"), gum = Flesh.Of("#4a1420"), edge = Flesh.Of("#22060c");
```

OLD
```
            sculpt.Hide(Wet, 4, 58, (r, c) =>
```
NEW
```
            sculpt.Hide(DemonHead.Wet, 4, 58, (r, c) =>
```

OLD
```
        foreach (Tooth tooth in Teeth) Bite(sculpt, s, tooth);
```
NEW
```
        for (int i = 0; i < Teeth.Length; i++)
        {
            first[i] = sculpt.Count;
            Bite(sculpt, s, Teeth[i]);
        }
```

OLD
```
        Strings(sculpt, s);
```
NEW
```
        Strings(sculpt, s);
        Leftovers(sculpt, s);
        Tears(sculpt, s);
```

OLD
```
        return sculpt;
    }

```
NEW
```
        return sculpt;
    }

    // The slime: from a tooth to the one below it, or the one beside that. After Build.
    public static DemonSlime.Thread[] Threads => new[] { (3, 3), (5, 5), (7, 6), (8, 8), (9, 8), (10, 10), (12, 11), (13, 12), (14, 14), (15, 14), (17, 16) }.Select((pair, i) =>
    {
        float own = Mathf.Repeat(i * 0.618f, 1f);
        return new DemonSlime.Thread { Top = first[pair.Item1] + 7 * (1 + i % 3) + 2, Bottom = first[UpperTeeth + pair.Item2] + 7 * (1 + (i + 1) % 3) + 2, Thick = Mathf.Lerp(0.002f, 0.0062f, own * own), Snaps = Mathf.Lerp(0.07f, 0.33f, Mathf.Repeat(i * 0.382f + 0.2f, 1f)) };
    }).ToArray();

```

OLD
```
        sculpt.Hide(DemonHead.Moist, 4, 7, (r, c) =>
```
NEW
```
        // What he has eaten stays at the root, and runs down some of them.
        Color bitten = Flesh.Of("#4c0507");
        float far = tooth.Own > 0.55f ? 1.1f : 0.55f;
        sculpt.Hide(DemonHead.Wet, 4, 7, (r, c) =>
```

OLD
```
        }, (p, n, r, c) => Color.Lerp(rotten, enamel * (1f + 0.2f * r), Flesh.Step(0.05f, 0.62f, r + 0.35f * (Flesh.Noise(p, 160f) - 0.5f))), !tooth.IsUpper);
```
NEW
```
        }, (p, n, r, c) => Color.Lerp(Color.Lerp(rotten, enamel * (1f + 0.2f * r), Flesh.Step(0.05f, 0.62f, r + 0.35f * (Flesh.Noise(p, 160f) - 0.5f))), bitten, 0.92f * s.G * Flesh.Step(far, far * 0.35f, r + 0.5f * (Flesh.Noise(p, 130f) - 0.5f))), !tooth.IsUpper);
```

OLD
```
        sculpt.Cord(Wet, 22, 10, At, (r, c) =>
```
NEW
```
        sculpt.Cord(DemonHead.Wet, 22, 10, At, (r, c) =>
```

OLD
```
        // Spit, from tooth to tooth or on its way down.
        foreach ((float u, float length) in new[] { (-0.52f, 1f), (-0.31f, 0.45f), (-0.12f, 0.62f), (0.2f, 0.4f), (0.37f, 1f), (0.6f, 0.55f) })
```
NEW
```
    }

    // Meat of somebody else, stuck between his teeth.
    static void Leftovers(Sculpt sculpt, DemonSkull s)
    {
        foreach ((float u, float length, bool isUpper) in new[] { (-0.6f, 0.03f, true), (-0.36f, 0.055f, true), (-0.17f, 0.02f, true), (0.06f, 0.038f, true), (0.27f, 0.024f, true), (0.49f, 0.06f, true), (-0.42f, 0.02f, false), (-0.08f, 0.026f, false), (0.33f, 0.018f, false) })
        {
            float much = s.K == 0 ? 0f : s.G, open = Mathf.Min(length, Room(s, u) * 0.4f), seed = u * 37f;
            Vector3 root = DemonHead.Lip(s, u, isUpper, s.M(0.002f, 0.005f), Gum(s, u, isUpper) * 0.8f), hang = isUpper ? V(0.3f * open * Mathf.Sin(seed), -open, 0.006f * much) : V(0.014f * Mathf.Sin(seed), 0.5f * open, 0.012f * much);
            sculpt.Cord(DemonHead.Wet, 6, 5, t => root + hang * t + V(0.004f * Mathf.Sin(t * 7f + seed) * much, 0f, 0f), (r, c) => much * (0.0062f * (1f - r) + 0.0016f + 0.0026f * Mathf.Sin(r * 11f + seed) * Mathf.Sin(c * 12f)) * (r > 0.97f ? 0.1f : 1f) + 1e-5f, V(0f, 0.1f, 1f), (p, n, r, c) => Color.Lerp(Flesh.Of("#5a0d0c"), Flesh.Of("#2a0506"), Flesh.Noise(p, 140f)));
        }
    }

    // His grin was too small for him: it tore further, and the lips are split.
    static void Tears(Sculpt sculpt, DemonSkull s)
    {
        foreach (float side in DemonHead.Sides)
        {
            float corner = s.Upper(side);
            Gash(sculpt, s, side * s.Wide * 0.97f, corner, side * (s.Wide + 34f), corner + (side < 0f ? 0.036f : 0.02f), 0.013f, true);
        }
        foreach ((float u, float up, float wide, bool isUpper) in new[] { (-0.46f, 0.034f, 0.0042f, true), (0.2f, 0.022f, 0.003f, true), (0.66f, 0.03f, 0.0045f, true), (-0.28f, 0.03f, 0.004f, false), (0.42f, 0.036f, 0.0045f, false) })
```

OLD
```
            Vector3 a = DemonHead.Lip(s, u, true, s.M(0.002f, 0.004f), s.Open * 0.02f * s.G), b = DemonHead.Lip(s, u + 0.03f, false, s.M(0.002f, 0.004f)), to = Vector3.Lerp(a, b, length * s.Open);
            float drop = length < 1f ? 0.8f : 0f;
            sculpt.Cord(Wet, 7, 3, t => Vector3.Lerp(a, to, t), (r, c) => s.Open * 0.0021f * s.G * (0.35f + 2.6f * (r - 0.5f) * (r - 0.5f) + drop * Flesh.Bell(r - 0.95f, 0.08f)), Vector3.forward, (p, n, r, c) => Flesh.Of("#6d5a45"));
```
NEW
```
            float lip = isUpper ? s.Upper(u) : s.Lower(u);
            Gash(sculpt, s, u * s.Wide, lip, (u + 0.05f) * s.Wide, lip + (isUpper ? up : -up), wide, isUpper);
```

OLD
```
        }
    }
}
```
NEW
```
        }
    }

    // Dark in the middle, with a swollen raw edge, along the skin from one place to another.
    static void Gash(Sculpt sculpt, DemonSkull s, float turn, float high, float toTurn, float toHigh, float wide, bool isUpper)
    {
        float much = s.K == 0 ? 0f : s.G;
        Vector3 On(float t) => DemonHead.Skin(s, Mathf.Lerp(turn, toTurn, t) + 2f * Mathf.Sin(t * 9f + turn), Mathf.Lerp(high, toHigh, t), isUpper);
        Vector3 Out(float t) { Vector3 p = On(t); return V(p.x, 0f, p.z - DemonSkull.Deep).normalized; }
        sculpt.Hide(DemonHead.Wet, 5, 9, (r, c) =>
        {
            float v = r * 2f - 1f, half = wide * much * Mathf.Pow(1f - c, 0.6f) * (0.8f + 0.4f * Mathf.Sin(c * 17f + turn));
            Vector3 along = (On(Mathf.Min(1f, c + 0.05f)) - On(Mathf.Max(0f, c - 0.05f))).normalized, away = Out(c), across = Vector3.Cross(away, along).normalized;
            return On(c) + across * (v * half) + away * (much * (0.0012f + 0.35f * half * Flesh.Bell(Mathf.Abs(v) - 0.6f, 0.25f)) - (Mathf.Abs(v) > 0.99f ? 0.003f * much : 0f));
        }, (p, n, r, c) => Color.Lerp(DemonHead.Black, Color.Lerp(Flesh.Of("#6a120e"), Flesh.Of("#33070a"), Flesh.Noise(p, 120f)), Flesh.Step(0.25f, 0.65f, Mathf.Abs(r * 2f - 1f))), true);
    }
}
```

## Assets/Editor/Models/DemonSkull.cs

OLD
```
    // How far the upper lid hangs over the eye, from 0 to 1. Lower on the side of the nose; in the scare it is gone.
    public float Hood(float inwards) => new[] { 0f, 0.05f, 0.3f, 0.42f }[K] * (1f - Open) * (1f + 0.75f * inwards);
```
NEW
```
    // How far the lids close over the eye, from 0 to 1. The upper one is lower on the side of the nose, and the right eye is narrower than the left.
    public float Hood(float side, float inwards) => new[] { 0f, 0.05f, 0.4f, 0.54f }[K] * (side < 0f ? 0.85f : 1.2f) * (1f + 0.7f * inwards);
    public float Sag(float side) => new[] { 0f, 0f, 0.18f, 0.27f }[K] * (side < 0f ? 0.7f : 1.5f);
```

OLD
```
    // ---- The eyes ----

```
NEW
```
    // ---- The eyes ----

    // From the third stage on they sink into sockets that stay as large as they were.
    const float Shrunk = 0.2f;
    float Deeper => K < 2 ? 0f : G;
    public float Socket(float side) => Eye(side, false).size / (1f - Shrunk * Deeper);

```

OLD
```
        float size = new[] { 0.029f, 0.037f, 0.045f, 0.0515f }[K] * (1f + (side < 0f ? 0.1f : -0.04f) * G) * (isWide ? 1f + 0.14f * G : 1f);
        return (new Vector3(side * M(0.044f, 0.0685f), M(0.2f, 0.238f) + (side < 0f ? -0.006f : 0.005f) * G, M(0.086f, 0.098f) + (isWide ? 0.012f * G : 0f)), size);
```
NEW
```
        float size = new[] { 0.029f, 0.037f, 0.045f, 0.0515f }[K] * (1f + (side < 0f ? 0.1f : -0.04f) * G) * (1f - Shrunk * Deeper);
        return (new Vector3(side * M(0.044f, 0.0685f), M(0.2f, 0.238f) + (side < 0f ? -0.006f : 0.005f) * G, M(0.086f, 0.098f) - 0.016f * Deeper + (isWide ? 0.004f * G : 0f)), size);
```

OLD
```
            .Ball(V(0f, M(0.06f, 0.045f) - fall * 0.95f, M(0.035f, 0.04f)), V(M(0.07f, 0.118f), M(0.06f, 0.06f), M(0.08f, 0.1f)), 0.05f)
```
NEW
```
            .Ball(V(0f, M(0.06f, 0.045f) - fall * 0.95f, M(0.035f, 0.04f)), V(M(0.07f, 0.118f - 0.035f * Open), M(0.06f, 0.06f), M(0.08f, 0.1f)), 0.05f)
```

OLD
```
            head.Limb(V(side * M(0.075f, 0.125f), 0.1f, 0.005f), V(side * M(0.06f, 0.108f), 0.04f - fall * 0.8f, 0.02f), M(0.03f, 0.036f), M(0.025f, 0.04f), 0.04f);
            head.CarveBall(V(side * M(0.085f, 0.135f), M(0.075f, 0.085f) - fall * 0.45f, M(0.075f, 0.1f)), V(M(0.02f, 0.034f), 0.035f, 0.04f), 0.04f);
```
NEW
```
            head.Limb(V(side * M(0.075f, 0.125f), 0.1f, 0.005f), V(side * M(0.06f, 0.108f - 0.05f * Open), 0.04f - fall * 0.8f, 0.02f), M(0.03f, 0.036f), M(0.025f, 0.04f), 0.04f);
            head.CarveBall(V(side * M(0.085f, 0.135f), M(0.075f, 0.085f) - fall * 0.45f, M(0.075f, 0.1f)), V(M(0.02f, 0.034f), 0.035f, 0.04f) * (1f - 0.5f * G * Open), 0.04f);
```

OLD
```
            (Vector3 eye, float size) = Eye(side, false);
            head.CarveBall(eye + V(0f, 0f, 0.012f), Vector3.one * (size + 0.006f), 0.01f);
```
NEW
```
            Vector3 eye = Eye(side, false).at;
            head.CarveBall(eye + V(0f, 0f, 0.012f + 0.01f * Deeper), Vector3.one * (Socket(side) + 0.006f), 0.01f);
```

## Assets/Scripts/Night/DemonLook.cs

OLD
```
    const float Carries = 5f, ScreamLoud = 0.6f;
```
NEW
```
    const float Carries = 5f, ScreamLoud = 0.6f;
    // How bloody he is at the start of a night and at its end, and how much more after everybody he gets. How many of his steps leave a drop.
    const float BloodBegins = 0.06f, BloodEnds = 0.8f, BloodOfOne = 0.15f, Drips = 0.3f;
    // Light Layers: the lamps of the castle, his own two lamps, and no lamp at all.
    public const uint Lamps = 1, Own = 2, Unlit = 4;
```

OLD
```
    public Light Sheen;
```
NEW
```
    public Light Sheen;
    // Which of the parts is his mouth, where the slime hangs, and what is only there in the scare.
    public int Mouth;
    public DemonPart Flesh;
    public DemonSlime Slime;
    public DemonSplash Splash;
    // A black ball that closes round whoever he has, so that only he is left.
    public MeshRenderer Shade;
    public DemonDrops Drops;
```

OLD
```

    DemonGait gait;
```
NEW
```

    static readonly int Dimmed = Shader.PropertyToID("_Dimmed");
    MeshRenderer[] skins;
    DemonGait gait;
```

OLD
```
    float danger = -1f, wanted, open, hatGone = -1f, untilDart, untilGrowl, lit;
```
NEW
```
    float danger = -1f, wanted, open, hatGone = -1f, untilDart, untilGrowl, lit, jerk, untilJerk;
    int caught;
```

OLD
```
    [NonSerialized] public bool HasMe;
```
NEW
```
    [NonSerialized] public bool HasMe;
    // The room he is in. Set by the hunter, every frame.
    [NonSerialized] public Transform Room;
    float Blood => Settings.Gore.IsOn ? Mathf.Lerp(BloodBegins, BloodEnds, danger) + BloodOfOne * caught : 0f;
```

OLD
```
        (hatAt, hatTurn) = (Hat.localPosition, Hat.localRotation);
```
NEW
```
        (hatAt, hatTurn) = (Hat.localPosition, Hat.localRotation);
        Flesh.Show(1f, 1f);
        skins = Array.FindAll(GetComponentsInChildren<MeshRenderer>(true), skin => (skin.renderingLayerMask & Own) != 0);
        Splash.Prepare();
```

OLD
```
    void Start() => Mixer.Here.Prepare(Sounds);

```
NEW
```
    void Start() => Mixer.Here.Prepare(Sounds);

    // The next night.
    public void Wash()
    {
        caught = 0;
        Drops.Clean();
    }

```

OLD
```
    public void Move(Vector3 speed, Vector3 lookAt, HunterMood mood) => (this.speed, this.lookAt, this.mood) = (speed, lookAt, mood);
```
NEW
```
    public void Move(Vector3 speed, Vector3 lookAt, HunterMood mood)
    {
        if (mood == HunterMood.Drags && this.mood != HunterMood.Drags) caught++;
        (this.speed, this.lookAt, this.mood) = (speed, lookAt, mood);
    }
```

OLD
```
        scare = new DemonScare(Walker, view.transform, danger, Settings.CalmCamera.IsOn, isFewer);
```
NEW
```
        scare = new DemonScare(Walker, view.transform, danger, Settings.CalmCamera.IsOn, isFewer);
        Flesh.Filter.gameObject.SetActive(true);
        Splash.Filter.gameObject.SetActive(!isFewer);
        Alone(true);
```

OLD
```
        Mixer.Here.Frighten(isFewer ? "Demon growls" : "Demon screams", DemonScare.Silence, null, isFewer ? 1f : ScreamLoud);
    }

```
NEW
```
        Mixer.Here.Frighten(isFewer ? "Demon growls" : "Demon screams", DemonScare.Silence, null, isFewer ? 1f : ScreamLoud);
    }

    // In the scare no lamp of the castle shines on him, and nothing is behind him.
    void Alone(bool isAlone)
    {
        foreach (MeshRenderer skin in skins) skin.renderingLayerMask = isAlone ? Own : Own | Lamps;
        Sheen.enabled = !isAlone;
        Shade.gameObject.SetActive(isAlone);
    }

```

OLD
```
        Shape(open);
```
NEW
```
        Shape(Mathf.Clamp01(open + Jerk(delta, wild)));
```

OLD
```
        gait.Show(delta, danger, speed, lookAt, mood);
```
NEW
```
        gait.Show(delta, danger, speed, lookAt, mood);
        Slime.Show(delta, Parts[Mouth], danger);
```

OLD
```
        foreach (DemonPart part in Parts) part.Show(danger, mouth);
```
NEW
```
        float blood = Blood;
        foreach (DemonPart part in Parts)
        {
            part.Blood = blood;
            part.Show(danger, mouth);
        }
```

OLD
```
        Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
    }

```
NEW
```
        Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
    }

    // Something pulls at his jaw.
    float Jerk(float delta, float wild)
    {
        jerk = Mathf.Lerp(jerk, 0f, 1f - Mathf.Exp(-11f * delta));
        untilJerk -= delta;
        if (untilJerk > 0f || mood == HunterMood.Waits) return jerk;
        (jerk, untilJerk) = (UnityEngine.Random.Range(0.06f, 0.2f) * wild, UnityEngine.Random.value < 0.4f ? 0.13f : UnityEngine.Random.Range(0.6f, 3f));
        return jerk;
    }

```

OLD
```
        if (untilDart <= 0f) (dart, untilDart) = (UnityEngine.Random.insideUnitSphere * Mathf.Lerp(2f, 5f, danger), UnityEngine.Random.Range(0.3f, 1.6f));
```
NEW
```
        if (untilDart <= 0f) (dart, untilDart) = (UnityEngine.Random.insideUnitSphere * Mathf.Lerp(2f, 5f, danger), UnityEngine.Random.Range(0.3f, 1.6f) * Mathf.Lerp(1f, 0.4f, danger));
```

OLD
```
        if (danger < 0.75f) Mixer.Here.Play("Host step", at, Mathf.Lerp(1f, 0.4f, danger)).minDistance = Carries;
```
NEW
```
        if (danger < 0.75f) Mixer.Here.Play("Host step", at, Mathf.Lerp(1f, 0.4f, danger)).minDistance = Carries;
        if (danger >= DemonPart.Stages[2] && Settings.Gore.IsOn && UnityEngine.Random.value < Drips) Drops.Leave(at, Room);
```

OLD
```
        Shape(scare.Open);
```
NEW
```
        Shape(scare.Open);
        Flesh.Show(danger, scare.Open);
```

OLD
```
        Quaternion turn = scare.Show(delta);
```
NEW
```
        Quaternion turn = scare.Show(delta);
        Slime.Show(delta, Parts[Mouth], danger);
        if (Splash.Filter.gameObject.activeSelf) Splash.Show(scare.SinceScream, view.transform.position, turn);
        Shade.transform.position = view.transform.position;
        Shade.transform.localScale = Vector3.one * scare.Seen;
        // After the clock, that sets it every frame.
        Shader.SetGlobalFloat(Dimmed, scare.Dark);
```

OLD
```
        foreach (Transform eye in Eyes) eye.localScale = Vector3.one;
```
NEW
```
        foreach (Transform eye in Eyes) eye.localScale = Vector3.one;
        Flesh.Filter.gameObject.SetActive(false);
        Splash.Filter.gameObject.SetActive(false);
        Alone(false);
        Shader.SetGlobalFloat(Dimmed, 0f);
```

## Assets/Scripts/Night/DemonPart.cs

OLD
```
using System;
```
NEW
```
using System;
using System.Collections.Generic;
```

OLD
```
    const float Least = 0.004f;
```
NEW
```
    const float Least = 0.004f;
    // How much more has to flow before a stain has dried and before a run is as long as it gets.
    const float Dries = 0.4f, Flows = 0.3f, FreshGloss = 0.93f, OldGloss = 0.2f;
    static readonly Color Fresh = new Color(0.125f, 0.0015f, 0.002f), Old = new Color(0.03f, 0.0032f, 0.0024f);
```

OLD
```
    public Mesh[] Shut, Open;
```
NEW
```
    public Mesh[] Shut, Open;
    // How much blood there has to be on him before it is on this point.
    public float[] Late;
    // The last points are runs of blood. Each grows out of the point that is its root.
    public int[] Roots;
```

OLD
```
    float shownDanger = -1f, shownOpen = -1f;
```
NEW
```
    Vector4[] surface;
    float[] gloss;
    float shownDanger = -1f, shownOpen = -1f, shownBlood = -1f;

    // From 0 to about 1.5. Set before Show.
    [NonSerialized] public float Blood;

    // Where a point is now, on the joint it hangs on.
    public Vector3 At(int i) => point[i];
```

OLD
```
            if (from != null) (points[i], normals[i], colors[i]) = (from.vertices, from.normals, from.colors);
        }
```
NEW
```
            if (from != null) (points[i], normals[i], colors[i]) = (from.vertices, from.normals, from.colors);
        }
        var before = new List<Vector4>();
        mesh.GetUVs(0, before);
        (surface, gloss) = (before.ToArray(), before.ConvertAll(s => s.x).ToArray());
```

OLD
```
        if (Mathf.Abs(danger - shownDanger) < Least && Mathf.Abs(open - shownOpen) < Least) return;
```
NEW
```
        if (Mathf.Abs(danger - shownDanger) < Least && Mathf.Abs(open - shownOpen) < Least && Mathf.Abs(Blood - shownBlood) < Least) return;
```

OLD
```
        (shownDanger, shownOpen) = (danger, open);
```
NEW
```
        bool isBleeding = Blood != shownBlood;
        (shownDanger, shownOpen, shownBlood) = (danger, open, Blood);
```

OLD
```
        Mix(k + 1 + half, d);
```
NEW
```
        Mix(k + 1 + half, d);
        Stain();
        Run();
        if (isBleeding) mesh.SetUVs(0, surface);
```

OLD
```
        mesh.SetColors(color);
    }

```
NEW
```
        mesh.SetColors(color);
    }

    // The youngest blood is red and shines, the oldest is a dull crust.
    void Stain()
    {
        for (int i = 0; i < point.Length - Roots.Length; i++)
        {
            float past = Blood - Late[i], much = Mathf.Clamp01(past * 12f), dry = Mathf.Clamp01(past / Dries);
            surface[i].x = Mathf.Lerp(gloss[i], Mathf.Lerp(FreshGloss, OldGloss, dry), much);
            // Folds stay dark under it.
            if (much > 0f) color[i] = Color.Lerp(color[i], Color.Lerp(Fresh, Old, dry) * Mathf.Min(1.4f, 0.2f + 11f * color[i].r), much * 0.92f);
        }
    }

    void Run()
    {
        int first = point.Length - Roots.Length;
        for (int i = 0; i < Roots.Length; i++)
        {
            float grown = Mathf.Clamp01((Blood - Late[first + i]) / Flows);
            // A root is the first point of its run, so it is still where it was.
            if (grown < 1f) point[first + i] = Vector3.Lerp(point[Roots[i]], point[first + i], grown);
        }
    }

```

## Assets/Scripts/Night/DemonScare.cs

OLD
```
    const float Tears = 0.1f, Far = 0.68f, Creeps = 0.44f, Near = 0.29f, Nearer = 0.225f, Inside = 0.05f;
```
NEW
```
    const float Tears = 0.1f, Far = 0.68f, Creeps = 0.44f, Near = 0.29f, Nearer = 0.225f, Inside = 0.05f;
    // How long the light around him takes to die, and how many metres you see before and after.
    const float Dies = 0.2f, SeenBefore = 16f, SeenAfter = 1.5f;
```

OLD
```
    public bool IsBlack => Time >= Black;
```
NEW
```
    public bool IsBlack => Time >= Black;
    public float Dark => Go(0f, Dies);
    public float Seen => Mathf.Lerp(SeenBefore, SeenAfter, Dark);
    public float SinceScream => Time - Screams;
```

OLD
```
    // They swell, and never look at the same spot for long.
    public float Bulge => 1f + Torn * (0.07f + 0.02f * Mathf.Sin(Time * 19f));
    public float Light => Mathf.Lerp(0.6f, 1.5f, Torn) * Mathf.Clamp01(Time / Turned);
```
NEW
```
    // They swell a little.
    public float Bulge => 1f + Torn * (0.02f + 0.01f * Mathf.Sin(Time * 19f));
    public float Light => Mathf.Lerp(0.6f, 1.05f, Torn) * Mathf.Clamp01(Time / Turned);
```

OLD
```
        float turn = Mathf.Floor(Time * 5f + eye * 0.5f);
        return Quaternion.Euler(6f * Mathf.Sin(turn * 12.9f), 9f * Mathf.Sin(turn * 7.7f + eye), 0f);
```
NEW
```
        // Both hold on to you, and shiver; now and then one jumps.
        float turn = Mathf.Floor(Time * 9f + eye * 0.5f), away = Mathf.Repeat(turn, 5f) < 4f ? 0f : 1f, shiver = 0.7f * Mathf.Sin(Time * 97f + eye);
        return Quaternion.Euler(7f * away * Mathf.Sin(turn * 12.9f) + shiver, 11f * away * Mathf.Sin(turn * 7.7f + eye), 0f);
```

## Assets/Scripts/Night/Hunter.cs

OLD
```
        base.Update();
```
NEW
```
        base.Update();
        if (Phase == NightPhase.Home) Look.Wash();
```

OLD
```
        Look.HasMe = HoldsMe;
```
NEW
```
        (Look.HasMe, Look.Room) = (HoldsMe, House.Now.Rooms[drawn.Room].transform);
```

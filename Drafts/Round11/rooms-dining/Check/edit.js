// Makes Edited/ again from Base with the changes of the dining hall: node edit.js
const fs=require('fs'),here=__dirname,base=here+'/../../Base/Assets/Editor/';
function edit(from,list){let s=fs.readFileSync(base+from,'utf8').replace(/\r/g,'');for(const [a,b] of list){const n=s.split(a).length-1;if(n!==1)throw new Error(n+' times: '+a.slice(0,90));s=s.replace(a,()=>b)}fs.writeFileSync(here+'/Edited/'+from.split('/').pop(),s)}
edit('Models/DiningHall.cs',[
['public static class DiningHall','public static partial class DiningHall'],
// paints
['Red = Paint.Of("#76131f", 0.14f).With(Pattern.Cloth, "#38070f", 1f), Gold = Paint.Of("#9a7734", 0.3f, 0.3f).With(Pattern.Cloth, "#54401c", 1.5f), Faded = Paint.Of("#5f1d22", 0.08f).With(Pattern.Cloth, "#2d0d11", 1f)',
 'Red = Paint.Of("#3d1114", 0.05f).With(Pattern.Cloth, "#1a0608", 1f), Gold = Paint.Of("#4a3a20", 0.08f).With(Pattern.Cloth, "#241b0d", 1.5f), Faded = Paint.Of("#34191a", 0.04f).With(Pattern.Cloth, "#170a0a", 1f)'],
['Brass = Paint.Of("#8d6e34", 0.5f, 0.75f)','Brass = Paint.Of("#5a4726", 0.25f, 0.6f)'],
['Pewter = Paint.Of("#8d8a82", 0.55f, 0.8f)','Pewter = Paint.Of("#55524c", 0.25f, 0.6f)'],
['Oak = new Timbers("#4b3324", "#1c110b", 0.6f), Hull = new Timbers("#3b291f", "#160d09", 0.5f), Fine = new Timbers("#4a2a1b", "#1a0e09", 1f, 0.34f), Raw = new Timbers("#7a6248", "#3d2d1f", 0.8f, 0.1f)','Oak = new Timbers("#33241b", "#140c08", 0.6f, 0.1f), Hull = new Timbers("#241a14", "#0e0906", 0.5f, 0.06f), Fine = new Timbers("#331f16", "#120a07", 1f, 0.12f), Raw = new Timbers("#54453a", "#2a2018", 0.8f, 0.05f)'],
['Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f)','Moon = Paint.Of("#5f7694", 0.2f, 0f, 0.35f)'],
['ShieldRed = Paint.Of("#6a1a20", 0.2f)','ShieldRed = Paint.Of("#3c1316", 0.06f)'],
['ShieldPale = Paint.Of("#a59a80", 0.2f)','ShieldPale = Paint.Of("#5f5745", 0.06f)'],
['ShieldGreen = Paint.Of("#2c4a4a", 0.2f)','ShieldGreen = Paint.Of("#1d2b29", 0.06f)'],
// no drawings of the old puzzle
["        // Every guest twice, so that both sides of the table can read it: who, and the sign of the seat.\n        for (int i = 0; i < 8; i++)\n        {\n\n            var plate = new Sculpt();\n            Vector2[] shape = { H(-0.45f, -0.54f), H(0.45f, -0.54f), H(0.49f, -0.08f), H(0.45f, 0f), H(-0.45f, 0f), H(-0.49f, -0.08f) };\n            Stone(plate, Oak.Standing.Times(0.75f), new WallFace(Vector3.zero, Vector3.left, Vector3.forward), 0f, 0.02f, 0.012f, shape);\n            Stone(plate, Oak.Standing.Times(0.6f), new WallFace(Vector3.zero, Vector3.right, Vector3.back), 0f, 0.02f, 0.012f, shape);\n\n            foreach (float side in Sides)\n            {\n                WallFace face = OnBoard(side);\n                Draw(plate, Lit, Guests[i % 4], face, -0.225f, -0.27f, 0.165f, 0.0095f);\n                plate.Tube(Iron, 0.006f, 5, face.At(0f, -0.09f), face.At(0f, -0.45f));\n                plate.Tube(Iron, 0.011f, 6, V(side * 0.33f, -0.03f, 0f), V(side * 0.33f, 0.05f, -0.02f));\n            }\n            float angle = 22.5f + i * 45f;\n            model.Part(\"Guest \" + (i + 1), null, On(angle / 30f, RingRadius + 0.03f, RingLow + 0.03f), plate, Quaternion.Euler(5f, angle, 0f));\n        }\n",""],
// lamps
['"#ffb066", V(0f, 4.75f, TableZ), 17f, 90f, true)','"#d98a4a", V(0f, 4.75f, TableZ), 15f, 44f)'],
['"#7f9fe0", V(0f, 4.6f, 14.6f), 13f, 24f, true, 130f, V(0f, 0.8f, 6f))','"#8098bc", V(0f, 4.6f, 14.6f), 13f, 26f, true, 110f, V(0f, 0.8f, 6f))'],
...[['1','-4.25f','-10f'],['2','4.25f','-10f'],['3','-4.25f','7.6f'],['4','4.25f','7.6f']].map(([n,x,z])=>['"Fire '+n+'", "#ff7a2e", V('+x+', 1.35f, '+z+'), 7.5f, 22f','"Fire '+n+'", "#e2491a", V('+x+', 1.35f, '+z+'), 7.5f, 19f']),
['"Moon left", "#6f8fd0", V(-7.3f, 5f, 1f), 9f, 10f','"Moon left", "#7288a8", V(-6.7f, 4.2f, 1f), 9f, 12f'],
['"Moon right", "#6f8fd0", V(7.3f, 5f, -3.4f), 9f, 10f','"Moon right", "#7288a8", V(6.7f, 4.2f, -2.2f), 9f, 12f'],
['            new RoomPlan.Lamp("Clock window", "#7f9fe0", V(0f, 7.6f, -14.2f), 11f, 16f),\n            new RoomPlan.Lamp("Bounce", "#8a5a3c", V(0f, 8.2f, -3f), 26f, 9f),\n',''],
// dirt
['                if (i > 0 || side < 0f) model.Copy(post, V(side * PostX, 0f, Frames[i]));\n            }\n        }\n','                if (i > 0 || side < 0f) model.Copy(post, V(side * PostX, 0f, Frames[i]));\n            }\n        }\n        model.Part("Dirt", null, Vector3.zero, Dirt());\n        Filth.Over(model, Neglected);\n'],
['        model.Part("Cloth", null, Vector3.zero, TableCloth());\n','        model.Part("Cloth", null, Vector3.zero, TableCloth());\n        model.Part("Spilt", null, Vector3.zero, Spilt());\n        Filth.Over(model, Soaked);\n'],
['(0f, 0.16f, 3, Red, false), (0.16f, 0.8f, 4, Red, false), (0.8f, 0.87f, 2, Gold, false), (0.87f, 0.965f, 2, Red, false), (0.965f, 1f, 2, Gold, false), (0.02f, 1f, 3, Faded, true)','(0f, 0.16f, 3, Linen, false), (0.16f, 1f, 6, Linen, false), (0.02f, 1f, 3, Linen.Times(0.5f), true)'],
['Flat(s, Red.Times(1.08f), Vector3.up, Enumerable.Range(0, pieces * fine)','Flat(s, Linen, Vector3.up, Enumerable.Range(0, pieces * fine)'],
['        yield return At("Place setting", 0f, TableHigh, TableZ + TableHalf - 0.27f, 0f);\n','        yield return At("Dining hall old place", 0f, TableHigh, TableZ + TableHalf - 0.27f, 0f);\n'],
// plan
['        Things = Places().ToArray(),\n    };','        Things = Places().ToArray(),\n        Loots = Stashes().ToArray(),\n        Hides = HidingPlaces().ToArray(),\n    }.With(Furniture());'],
['V(1.9f, 1f, 0.7f), V(0f, corner.Turn, 0f));\n    }','V(1.9f, 1f, 0.7f), V(0f, corner.Turn, 0f));\n        foreach (RoomPlan.Box box in FurnitureSolids()) yield return box;\n    }'],
['        yield return SideWall(-1f).Spot("Puzzle bell cord", U(SideboardZ), 1.8f, -0.2f);\n',''],
['            // Sits below the seat: same place and turn as its chair, and turns along with it.\n            yield return At("Dining hall sign " + (i + 1), side * ChairX, 0f, z, side * -90f);\n            yield return At("Place setting", side * (TableWide - 0.27f), TableHigh, z, side * 90f);\n            yield return At("Name card", side * (TableWide - 0.52f), TableHigh, z, side * 90f);\n',
 '            yield return At(i == EmptyPlate ? "Dining hall dirty plate" : "Dining hall old place", side * (TableWide - 0.27f), TableHigh, z, side * 90f);\n'],
['        yield return At("Name card", 0f, TableHigh, TableZ + TableHalf - 0.52f, 0f);\n',''],
['foreach (float z in new[] { -4.3f, -1.5f, 1.5f, 4.3f }) yield return At("Dome", 0f, TableHigh, TableZ + z);','foreach (float z in Covers) yield return At("Dining hall cover", 0f, TableHigh, z);'],
['foreach (float z in ArmourPlaces(side)) yield return SideWall(side).Spot(knights[knight++ % 2], U(z), 0f, -0.05f);','foreach (float z in ArmourPlaces(side)) yield return z == WalkedOff ? Walker(knights[knight++ % 2]) : SideWall(side).Spot(knights[knight++ % 2], U(z), 0f, -0.05f);'],
['            yield return At("Dining hall chair", side * ChairX, 0f, z, side * -90f);\n','            yield return ChairAt(i);\n'],
// models
['Candlestick(), WoodPile() };','Candlestick(), WoodPile(), Cover(), DirtyPlate(), OldPlace(), Buffet(), HungShield() };'],
['        s.Tube(Fine.Lying, 0.021f, 7, V(-half + 0.05f, 0.13f, 0.02f), V(half - 0.05f, 0.13f, 0.02f));\n',''],
['        Dial(s, f, 0f, 1.12f, 0.12f, 0.04f);\n','        Dial(s, f, 0f, 1.12f, 0.12f, 0.04f);\n        s.Tube(Fine.Lying, 0.021f, 7, V(-0.34f, 0.13f, 0.02f), V(0.34f, 0.13f, 0.02f));\n'],
// sideboard: a drawer in the middle, a door on the right, room on top
['        s.Box(Fine.Lying.Times(0.8f), V(0f, 0.56f, -0.01f), V(half - 0.03f, 0.44f, deep - 0.03f), 0.01f, null, 1);\n','        SideboardBody(s);\n        var door = new Sculpt();\n        Vector3 hinge = V(0.4f, 0.2f, deep);\n'],
['            Block(s, Fine.Standing, f, u - 0.3f, u + 0.3f, 0.2f, 0.94f, -0.05f, -0.002f, 0.012f);\n            var arch','            if (i == 0) continue;\n            Sculpt on = i > 0 ? door : s;\n            WallFace g = i > 0 ? new WallFace(f.Origin - hinge, f.Right, f.Out) : f;\n            Block(on, Fine.Standing, g, u - 0.3f, u + 0.3f, 0.2f, 0.94f, -0.05f, -0.002f, 0.012f);\n            var arch'],
['Stone(s, Fine.Standing.Times(1.25f), f, -0.01f, 0.016f','Stone(on, Fine.Standing.Times(1.25f), g, -0.01f, 0.016f'],
['s.Tube(Fine.Standing.Times(1.1f), ring.Append(ring[0]).Select(p => f.At(','on.Tube(Fine.Standing.Times(1.1f), ring.Append(ring[0]).Select(p => g.At('],
['s.Tube(Iron, Enumerable.Range(0, 13).Select(k => f.At(u + 0.245f','on.Tube(Iron, Enumerable.Range(0, 13).Select(k => g.At(u + 0.245f'],
['s.Lathe(Iron, f.At(u + 0.245f, 0.555f','on.Lathe(Iron, g.At(u + 0.245f, 0.555f'],
['s.Box(Iron, f.At(u - 0.24f, v, 0.002f)','on.Box(Iron, g.At(u - 0.24f, v, 0.002f)'],
['foreach (float x in new[] { -0.7f, 0.02f, 0.42f }) Plate(x, 1.085f, 0.2f);','foreach (float x in new[] { -0.7f, 0.02f }) Plate(x, 1.085f, 0.2f);'],
['foreach ((float x, float size) in new[] { (-0.28f, 1f), (0.82f, 1.25f) })','foreach ((float x, float size) in new[] { (-0.28f, 1f) })'],
['        model.Part("Sideboard", null, Vector3.zero, s);\n','        model.Part("Sideboard", null, Vector3.zero, s);\n        model.Part("Sideboard door", null, hinge, door);\n        model.Part("Sideboard drawer", null, V(0f, 0.74f, -0.2f), SideboardDrawer());\n'],
]);
edit('Sounds/RoomSound.cs',[
['                things.Add(at, log, 0.4f, side);\n            }\n','                things.Add(at, log, 0.4f, side);\n            }\n            // Flies over the food, and the ship above the table that settles.\n            for (float at = R(1f, 3f); at < Loop - 4f; at += R(3f, 7f)) things.Add(at, Fly(R(1.2f, 3.2f)), R(0.04f, 0.09f), R(-0.9f, 0.9f));\n            foreach ((float at, float side) in new[] { (6.3f, 0.5f), (22.9f, -0.4f), (41.1f, 0.1f) }) things.Add(at, Instruments.Creak(1.6f), 0.22f, side);\n'],
['    static Track DiningHall()\n','    // Comes by, turns and is gone: the wings are a saw that never holds its tone.\n    static float[] Fly(float length)\n    {\n        float[] sound = Empty(length);\n        float turn = 0f, tone = R(165f, 215f), seed = R(0f, 9f);\n        for (int i = 0; i < sound.Length; i++)\n        {\n            float t = i / (float)sound.Length, at = i / (float)Rate;\n            turn += tone * (1f + 0.07f * Mathf.Sin(at * 5.3f + seed) + 0.03f * Mathf.Sin(at * 23f)) / Rate;\n            float saw = 2f * (turn - Mathf.Floor(turn)) - 1f, near = Mathf.Sin(t * Mathf.PI);\n            sound[i] = saw * near * near * (0.7f + 0.3f * Mathf.Sin(at * 9f + seed));\n        }\n        return sound;\n    }\n\n    static Track DiningHall()\n'],
]);

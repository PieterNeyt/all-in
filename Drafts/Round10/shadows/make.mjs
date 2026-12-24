// Makes FIXES.md. A pair with several places in one file is written once per place.
import fs from 'fs';
const R='C:/Users/neytp/UnityProjects/Hotel/', out=['# Fewer lamps with a shadow, and less that throws one','','Made by make.mjs from the live Assets of 24-12, after castle, reach, dining, portal and people.'];let file='';
const F=f=>{file='Assets/'+f;out.push('','# '+file)}, B=(o,n)=>{const x=fs.readFileSync(R+file,'utf8').replace(/\r/g,'');const c=x.split(o).length-1;if(c!==1)console.log('MISS',c,file,o.slice(0,80));out.push('','old','```',o.replace(/\n$/,''),'```','new','```',n.replace(/\n$/,''),'```')};
F('Editor/CheapShadows.cs');
B(`// so the simplest shape of every large part throws it, and cobwebs throw none.`,`// so the simplest shape of every large part throws it. What is small, thin as air or flat against wall and floor throws none.`);
B(`    const string Name = "Shadow";
`,`    const string Name = "Shadow";
    // In metres. Hands and feet of a body are smaller than what counts on a table.
    const float Smallest = 0.3f, SmallestOfBody = 0.1f;
    static readonly string[] Flat = { "Painting", "Banner", "Rug", "Floor", "Ceiling", "Threshold", "Place" }, Thin = { "Cobweb", "Dinner dust" };

    static bool Throws(MeshRenderer part, Mesh mesh)
    {
        if (Flat.Contains(part.name) || part.GetComponentsInParent<Transform>(true).Any(t => Thin.Any(t.name.StartsWith))) return false;
        Vector3 size = Vector3.Scale(mesh.bounds.size, part.transform.lossyScale);
        return Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) >= (part.GetComponentInParent<Walker>(true) != null ? SmallestOfBody : Smallest);
    }

    // Everything in a scene, people too.
    public static string Scene(UnityEngine.SceneManagement.Scene scene) => string.Join("\\n", scene.GetRootGameObjects().Select(o => Give(o.transform)));
`);
B(`p.transform.Find(Name) == null && p.shadowCastingMode == ShadowCastingMode.On)`,`p.transform.Find(Name) == null && p.shadowCastingMode != ShadowCastingMode.Off)`);
B(`            bool isWeb = part.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Cobweb"));
            if (isWeb) part.shadowCastingMode = ShadowCastingMode.Off;
            if (isWeb || mesh.lodCount < 2)
            {
                if (!isWeb) after += mesh.GetIndexCount(0) / 3;
                continue;
            }
            part.shadowCastingMode = ShadowCastingMode.Off;
`,`            bool isThrown = Throws(part, mesh);
            if (isThrown && mesh.lodCount < 2)
            {
                after += mesh.GetIndexCount(0) / 3;
                continue;
            }
            // Your own head was only a shadow: OwnBody switches it on when it can be seen.
            if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly) part.enabled = false;
            part.shadowCastingMode = ShadowCastingMode.Off;
            if (!isThrown) continue;
`);
F('Scripts/OwnBody.cs');
B(`        head = Gait.Walker.Head.GetComponentsInChildren<Renderer>(true);`,`        // What CheapShadows added is only ever a shadow.
        head = System.Array.FindAll(Gait.Walker.Head.GetComponentsInChildren<Renderer>(true), r => r.name != "Shadow");`);
B(`    void ShowHead(bool isSeen)
`,`    // A camera that looks at you sees your head, also while you look out of it.
    public void Pose(bool isTaken) => ShowHead(isTaken || !isInside);

    void ShowHead(bool isSeen)
`);
F('Scripts/Album.cs');
B(`    Renderer[] head;
    ShadowCastingMode[] headWas;
`,``);
B(`        head = Stage.Chain.Bodies[Me].Gait.Walker.Head.GetComponentsInChildren<Renderer>();
        headWas = Array.ConvertAll(head, r => r.shadowCastingMode);
        foreach (Renderer part in head) part.shadowCastingMode = ShadowCastingMode.On;
`,`        Stage.Chain.Bodies[Me].Pose(true);
`);
B(`        for (int i = 0; i < head.Length; i++) head[i].shadowCastingMode = headWas[i];
`,`        Stage.Chain.Bodies[Me].Pose(false);
`);
F('Scripts/CastleLamps.cs');
const C=fs.readFileSync(R+'Assets/Scripts/CastleLamps.cs','utf8').replace(/\r/g,'');
const cut=(a,b)=>{const i=C.indexOf(a),j=C.indexOf(b,i);if(i<0||j<0)throw a;return C.slice(i,j)};
B(`// The lamps of the rooms that are shown: at most two throw a shadow, and they go out one by one when nobody moves.`,`// The lamps of the room you are in go out one by one when nobody moves.`);
B(cut(`    const int Most = 2;`,`    public Moving Castle;`),`    const float Glow = 0.12f;

`);
B(`    public Transform Viewer;

`+cut(`    class Lamp\n`,`    Light[] order;`),`    public Transform Viewer;

`);
B(`    float untilLook;
`,``);
B(cut(`    void Awake()`,`    void Dim()`)+`    void Dim()
`,`    void Update()
`);
F('Editor/CastleSetup.cs');
B(`        (lamps.Castle, lamps.Viewer) = (moving, viewer);
`,`        (lamps.Castle, lamps.Viewer) = (moving, viewer);
        var shadows = moving.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (rooms, viewer);
`);
B(`        stage.Cast = nobody.AddComponent<NpcCast>();
`,`        stage.Cast = nobody.AddComponent<NpcCast>();
        CheapShadows.Scene(scene);
`);
F('Editor/HallScene.cs');
B(`        CheapShadows.Give(root);
`,`        CheapShadows.Scene(scene);
        var shadows = way.Castle.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
`);
F('Editor/HuntSetup.cs');
B(`        ClearScreen(Root("Screen"));
`,`        ClearScreen(Root("Screen"));
        var shadows = hall.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (new[] { hall.GetComponent<Room>() }, Root("Partner").GetComponent<Partner>().View.transform);
`);
F('Editor/DinnerSetup.cs');
B(`        net.Cast = NpcSetup.AddCast(new[] { tourist, bro }, partner, host.transform, way.Rooms, way.Doors, null, 19);
`,`        net.Cast = NpcSetup.AddCast(new[] { tourist, bro }, partner, host.transform, way.Rooms, way.Doors, null, 19);
        CheapShadows.Scene(scene);
        var shadows = way.Castle.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
`);
F('Editor/Models/RoomPlan.cs');
B(`        public readonly bool HasShadow;
        public Lamp(string name, string color, Vector3 at, float range, float power, bool hasShadow = false) => (Name, Color, At, Range, Power, HasShadow) = (name, color, at, range, power, hasShadow);
`,`        public readonly bool HasShadow;
        // Degrees, and where it points. Without them it shines all around, which costs six times the shadow.
        public readonly float Wide;
        public readonly Vector3 To;
        public Lamp(string name, string color, Vector3 at, float range, float power, bool hasShadow = false, float wide = 0f, Vector3 to = default) => (Name, Color, At, Range, Power, HasShadow, Wide, To) = (name, color, at, range, power, hasShadow, wide, to);
`);
F('Editor/Models/RoomMaker.cs');
B(`        light.shadows = lamp.HasShadow ? LightShadows.Soft : LightShadows.None;
`,`        light.shadows = lamp.HasShadow ? LightShadows.Soft : LightShadows.None;
        if (lamp.Wide == 0f) return;
        (light.type, light.spotAngle, light.innerSpotAngle) = (LightType.Spot, lamp.Wide, lamp.Wide * 0.7f);
        light.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, lamp.To - lamp.At);
`);
B(`            Flames(placed, lamps.GetComponentsInChildren<Light>());
`,`            HallScene.SizeShadows(lamps);
            Flames(placed, lamps.GetComponentsInChildren<Light>());
`);
F('Editor/HallPlaces.cs');
const H=fs.readFileSync(R+'Assets/Editor/HallPlaces.cs','utf8').replace(/\r/g,'').split('\n');
const line=(has,from,to)=>{const l=H.filter(x=>x.includes(has));if(l.length!==1)console.log('LINE',l.length,has);B(l[0]+'\n',l[0].replace(from,to)+'\n')};
line('V(-9.6f, 1.75f, 2.1f), 9f','9f, 16f','7.5f, 16f');line('V(9.8f, 1.75f, 2.3f), 9f','9f, 16f','7.5f, 16f');line('"Fire light"','9f, 22f','8f, 22f');
line('"Clock light"','5f, 5f','4f, 5f');line('V(side * 12.4f, 2.2f, z), 6f','6f, 5f','5f, 5f');line('Upstairs + 2.2f, 26.3f), 7f','7f, 6f','5.5f, 6f');line('"Window light"','12f, 22f','9f, 22f');
line('V(side * 2.9f, 0.8f, 1.2f), 5f','5f, 4f','4f, 4f');line('V(side * 5.9f, 0.8f, 12.3f), 5f','5f, 4f','4f, 4f');line('"Moon window"','5f, 5f, Moon','4f, 5f, Moon');
B(`        // A lamp that shines all around draws everything six times for its shadows, so only the large ones do.
`,`        // LampShadows lets one of these three throw its shadow at a time.
`);
B(`    // 14 maps of 512 and 6 of 256 just fit in the atlas of 2048. One larger and URP halves them all. The clock hangs high, so it gets the small ones.
`,`    // Two spots of 1024 and six sides of 512 fit in the atlas of 2048. More, and URP halves them all.
`);
B(`light.name == "Great clock light" ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow :`,`light.type == LightType.Spot ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh :`);
F('Editor/Models/Library.cs');
B(`V(0f, 12.2f, 0f), 17f, 420f, true)`,`V(0f, 12.2f, 0f), 17f, 420f, true, 130f, V(0f, 0f, 0f))`);
F('Editor/Models/PortraitGallery.cs');
B(`V(1.2f, 7.7f, -5.5f), 16f, 60f, true)`,`V(1.2f, 7.7f, -5.5f), 16f, 60f, true, 140f, V(0f, 0f, -5.5f))`);
B(`V(-1.2f, 7.7f, 5.5f), 16f, 60f, true)`,`V(-1.2f, 7.7f, 5.5f), 16f, 60f, true, 140f, V(0f, 0f, 5.5f))`);
for(const v of ['V(2.8f, 2.35f, -5.55f)','V(2.8f, 2.35f, 5.55f)','V(-2.8f, 2.35f, -5.55f)','V(-2.8f, 2.35f, 5.55f)'])B(v+', 6.5f, 9f)',v+', 5.5f, 9f)');
F('Editor/Models/BathHouse.cs');
B(`V(0f, 6f, 0f), 14f, 34f, true)`,`V(0f, 6f, 0f), 14f, 34f, true, 140f, V(0f, 0f, 0f))`);
B(`V(-3.4f, 5.7f, 0f), 10f, 11f)`,`V(-3.4f, 5.7f, 0f), 8f, 11f)`);B(`V(3.4f, 5.7f, 0f), 10f, 11f)`,`V(3.4f, 5.7f, 0f), 8f, 11f)`);
F('Editor/Models/Bedroom.cs');
B(`new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true)`,`new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true, 130f, new Vector3(0f, 0.6f, 0.8f))`);
B(`new Vector3(2.4f, 2f, -1.3f), 11f, 22f)`,`new Vector3(2.4f, 2f, -1.3f), 9f, 22f)`);
F('Editor/Models/DiningHall.cs');
B(`V(0f, 4.6f, 14.6f), 13f, 24f, true)`,`V(0f, 4.6f, 14.6f), 13f, 24f, true, 130f, V(0f, 0.8f, 6f))`);
for(const v of ['V(-4.25f, 1.35f, -10f)','V(4.25f, 1.35f, -10f)','V(-4.25f, 1.35f, 7.6f)','V(4.25f, 1.35f, 7.6f)'])B(v+', 9f, 22f)',v+', 7.5f, 22f)');
B(`V(-7.3f, 5f, 1f), 11f, 10f)`,`V(-7.3f, 5f, 1f), 9f, 10f)`);B(`V(7.3f, 5f, -3.4f), 11f, 10f)`,`V(7.3f, 5f, -3.4f), 9f, 10f)`);B(`V(0f, 7.6f, -14.2f), 13f, 16f)`,`V(0f, 7.6f, -14.2f), 11f, 16f)`);
F('Scripts/PerfTour.cs');
B(`        Renderer[] drawn = UnityEngine.Object.FindObjectsByType<Renderer>().Where(r => r.enabled).ToArray();
`,`        // It would switch the shadows on again halfway through a measurement.
        foreach (LampShadows chooser in UnityEngine.Object.FindObjectsByType<LampShadows>()) chooser.enabled = false;
        Renderer[] drawn = UnityEngine.Object.FindObjectsByType<Renderer>().Where(r => r.enabled).ToArray();
`);
B(`        yield return Against(scene, "hard shadows",`,`        void Shadows(Func<Light, bool> stays) { for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = stays(lamps[i]) ? shadows[i] : LightShadows.None; }
        yield return Against(scene, "no shadow all around", () => Shadows(l => l.type != LightType.Point), () => Shadows(l => true));
        yield return Against(scene, "no shadow of spots", () => Shadows(l => l.type != LightType.Spot), () => Shadows(l => true));
        Renderer[] shapes = drawn.Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToArray();
        ShadowCastingMode[] modes = shapes.Select(r => r.shadowCastingMode).ToArray();
        // What is left then is only the reading of the maps.
        yield return Against(scene, "nothing throws a shadow", () => { foreach (Renderer r in shapes) if (r.shadowCastingMode == ShadowCastingMode.On) r.shadowCastingMode = ShadowCastingMode.Off; else r.enabled = false; }, () => { for (int i = 0; i < shapes.Length; i++) (shapes[i].shadowCastingMode, shapes[i].enabled) = (modes[i], true); });
        yield return Against(scene, "soft shadows high", () => Soft(3), () => Soft(0));
        yield return Against(scene, "hard shadows",`);
fs.writeFileSync('FIXES.md',out.join('\n')+'\n');

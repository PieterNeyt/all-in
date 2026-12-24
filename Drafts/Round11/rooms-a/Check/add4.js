const fs=require('fs');const ed=(p,...rs)=>{const f=__dirname+'/'+p;let t=fs.readFileSync(f,'utf8');for(const [a,b] of rs){if(t.split(a).length!==2)throw p+': '+a;t=t.replace(a,()=>b)}fs.writeFileSync(f,t)};
ed('Edited/RoomPlan.cs',['    // A piece of furniture with everything',`    // A floor that is heard Reach metres away, also below somebody who crouches. At is the middle.
    public readonly struct Loud
    {
        public readonly Vector3 At, Size;
        public readonly float Reach;
        public Loud(Vector3 at, Vector3 size, float reach) => (At, Size, Reach) = (at, size, reach);
    }

    // A piece of furniture with everything`],['    public Hide[] Hides = Array.Empty<Hide>();\n\n    public string Name;','    public Hide[] Hides = Array.Empty<Hide>();\n    public Loud[] Louds = Array.Empty<Loud>();\n\n    public string Name;']);
ed('../Assets/Editor/Models/RoomPlaces.cs',['    static Transform Place(',`    // Apart, because the tool that checks a room outside Unity has no hunter.
    public static void AddLoud(Transform root, RoomPlan plan)
    {
        foreach (RoomPlan.Loud loud in plan.Louds)
        {
            var floor = Place(root.Find("Spots"), "Loud floor", loud.At, 0f).gameObject.AddComponent<LoudFloor>();
            (floor.Size, floor.Reach) = (loud.Size, loud.Reach);
        }
    }

    static Transform Place(`]);
ed('Edited/RoomMaker.cs',['            RoomPlaces.Add(root.transform, plan);','            RoomPlaces.Add(root.transform, plan);\n            RoomPlaces.AddLoud(root.transform, plan);']);
ed('edit1.js',['Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(-2.15f, 0f, -8.3f), 90f) },','Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(-2.15f, 0f, -8.3f), 90f) },\n        // The wet end of the runner.\n        Louds = new[] { new RoomPlan.Loud(V(0f, 0.3f, 7.1f), V(2.6f, 1f, 3.6f), 4f) },']);
const g='new RoomPlan.Hide(HideKind.Gap, V(-3.2f, 0f, 7.2f), 90f) },';
ed('edit3.js',[g,g+'\n        // The planks beside the runner.\n        Louds = Array.ConvertAll(new[] { -1f, 1f }, side => new RoomPlan.Loud(V(side * 2.3f, 0.3f, 0f), V(2.4f, 1f, 23f), 4f)),']);

// The loot and the furniture in the three plans, always from the game's own files.
const fs=require('fs'),here=__dirname,root=here+'/../../Base';
function edit(name,pairs){let t=fs.readFileSync(root+'/Assets/Editor/Models/'+name,'utf8').replace(/\r/g,'');
  for(const [a,b] of pairs){if(t.split(a).length!==2)throw new Error(name+': '+(t.split(a).length-1)+' x '+a.slice(0,90));t=t.replace(a,()=>b)}
  fs.writeFileSync(here+'/Edited/'+name,t)}
const open=(n,s,x,y,z,turn)=>`            new RoomPlan.Loot(${n}, StashKind.Open, global::Size.${s}, V(${[x,y,z].map(v=>v+'f').join(', ')}), ${turn}f),\n`;
edit('Corridors.cs',[[`                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
            }).ToArray(),
    };`,`                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
            }).ToArray(),
        Loots = new[]
        {
${open(8,'Medium',1.6,0.01,-8.3,-90)}${open(9,'Medium',1.6,0.01,-4.075,-90)}${open(10,'Medium',1.6,0.01,5.525,-90)}${open(11,'Medium',1.6,0.01,6.8,-90)}${open(12,'Medium',1.58,0.01,0.2,-90)}${open(13,'Medium',-1.4,0.01,1.5,90)}${open(14,'Small',0.1,0.026,5.35,24)}        },
    }.With(Hideouts.Cupboard(V(-1.89f, 0f, -6.975f), 90f), Hideouts.Cupboard(V(-1.89f, 0f, 5.525f), 90f), Hideouts.Chest(1, V(-1.88f, 0f, -2.625f), 86f), Hideouts.Console(2, 3, V(1.88f, 0f, -5.525f), -90f),
        Hideouts.WoodenBench(4, V(-1.86f, 0f, -4.075f), 90f), Hideouts.LowCabinet(5, V(1.88f, 0f, 4.075f), -90f), Hideouts.SideTable(6, 0, V(1.88f, 0f, -1.27f), -90f), Hideouts.Bin(7, V(-1.88f, 0f, 8.3f), 90f));`]]);
edit('PortraitGallery.cs',[[`        Things = Hang().ToArray(),
    };`,`        Things = Hang().ToArray(),
        Loots = new[]
        {
${open(6,'Medium',0,0.5,-3.8,90)}${open(7,'Medium',0,0.5,3.8,90)}${open(11,'Medium',2.8,0.01,8.9,-60)}${open(12,'Medium',-2.9,0.01,-9,120)}        },
    }.With(Hideouts.Cupboard(V(-3.3f, 0f, -7.27f), 90f), Hideouts.Cupboard(V(3.3f, 0f, 3.82f), -90f), Hideouts.Cupboard(V(-3.3f, 0f, 7.27f), 90f), Hideouts.Chest(1, V(3.3f, 0f, -3.82f), -86f), Hideouts.Console(2, 3, V(-3.3f, 0f, -3.82f), 90f),
        Hideouts.ShowCase(4, V(3.3f, 0f, 7.27f), -90f), Hideouts.LowCabinet(5, V(-3.3f, 0f, 3.82f), 90f), Hideouts.WoodenBench(8, V(3.3f, 0f, -7.27f), -90f), Hideouts.SideTable(9, 0, V(-3.3f, 0f, 5.55f), 90f), Hideouts.Bin(10, V(3.1f, 0f, 5.55f), -90f));`]]);
edit('ChairRoom.cs',[[`            new RoomPlan.Spot("Cobweb strands", V(4.2f, 6f, -2.45f), 60f),
        }).ToArray(),
    };`,`            new RoomPlan.Spot("Cobweb strands", V(4.2f, 6f, -2.45f), 60f),
        }).ToArray(),
`+`        Loots = new[]
        {
            new RoomPlan.Loot(8, StashKind.Open, Size.Medium, Up(-0.4f, 0.2f), 20f),
            new RoomPlan.Loot(10, StashKind.Open, Size.Medium, Up(0.6f, 6.1f), 80f),
            new RoomPlan.Loot(11, StashKind.Open, Size.Medium, V(3.2f, 0.01f, -6.1f), 30f),
            new RoomPlan.Loot(12, StashKind.Open, Size.Small, Up(1.25f, 4.9f), 40f),
        },
    }.With(Hideouts.Cupboard(V(1.6f, 0f, -7.4f), 0f), Hideouts.Cupboard(V(-4.6f, 0f, -7.4f), 0f), Hideouts.Cupboard(V(4.8f, 0f, -7.4f), 0f), Hideouts.Chest(1, V(5.8f, 0f, -7.35f), 0f), Hideouts.Console(2, 3, V(2.8f, 0f, -7.4f), 0f),
        Hideouts.LowCabinet(5, V(-5.65f, 0f, -7.35f), 0f), Hideouts.Column(6, V(1.7f, Floor(0.2f), 0.2f), 30f), Hideouts.SideTable(7, 0, V(0.5f, Floor(2.2f), 2.1f), 184f), Hideouts.WoodenBench(9, V(0.6f, Floor(-0.7f), -0.9f), 10f));

    static Vector3 Up(float x, float z) => V(x, Floor(z) + 0.02f, z);

    // Where the cupboards stand and where one gets to them.
    static bool IsCleared(Vector3 at) => at.z < -5.6f && (at.x < -3.1f || at.x > 0.7f);`],['public static readonly Seat[] Seats = Seating();','public static readonly Seat[] Seats = Seating().Where(s => !IsCleared(s.At)).ToArray();']]);

using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

// What the cart of the cleaning lady has to go through: sizes of the rooms, heights of the doors, and how large the cart is.
public static class CartRooms
{
    public static string Tell()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        var said = new StringBuilder("\n");
        var house = Object.FindAnyObjectByType<House>();
        for (int i = 0; i < house.Rooms.Length; i++)
        {
            Room room = house.Rooms[i];
            if (room == null) continue;
            var ports = Enumerable.Range(0, NightRing.Ports(i)).Select(p => room.transform.InverseTransformPoint(room.At(NightRing.PortName(i, p)).position)).Select(p => $"({p.x:0.00} {p.y:0.00} {p.z:0.00})");
            Transform solid = i == 0 ? room.transform : room.transform.Find("Solid");
            int boxes = solid.GetComponentsInChildren<BoxCollider>().Count(b => !b.isTrigger && b.GetComponentInParent<Door>() == null), others = room.GetComponentsInChildren<Collider>().Count(c => !(c is BoxCollider) && !c.isTrigger), outside = room.GetComponentsInChildren<BoxCollider>().Count(b => !b.isTrigger && !b.transform.IsChildOf(solid) && b.GetComponentInParent<Door>() == null);
            said.AppendLine($"{i} {room.Name} size {room.Bounds.size} ports {string.Join(" ", ports)} boxes {boxes}, boxes outside Solid {outside}, other colliders {others}, renderers {room.GetComponentsInChildren<MeshRenderer>().Length}, hooks {room.GetComponentsInChildren<Hook>(true).Length}, hides {room.GetComponentsInChildren<HidePlace>(true).Length}");
        }
        Transform cart = Object.FindAnyObjectByType<MaidLook>(FindObjectsInactive.Include).Cart;
        foreach (MeshRenderer part in cart.GetComponentsInChildren<MeshRenderer>(true))
        {
            var points = part.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => cart.InverseTransformPoint(part.transform.TransformPoint(v))).ToArray();
            said.AppendLine($"{part.name}: x {points.Min(p => p.x):0.000}..{points.Max(p => p.x):0.000} y {points.Min(p => p.y):0.000}..{points.Max(p => p.y):0.000} z {points.Min(p => p.z):0.000}..{points.Max(p => p.z):0.000}");
        }
        foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include).Take(60).GroupBy(d => $"{d.Opening} w{d.Widest} one-way {d.IsOneWay} leaves {d.Leaves.Length} folds {d.Folds.Length}").Select(g => g.First())) said.AppendLine($"door {door.name}: {door.Opening} widest {door.Widest} one-way {door.IsOneWay} leaves {door.Leaves.Length} folds {door.Folds.Length}");
        return said.ToString();
    }
}

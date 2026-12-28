using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Bounced light that goes along when its room moves. RoomBounce worked it out; Clay.shader reads it for everything inside, people too.
[ExecuteAlways]
public class RoomLight : MonoBehaviour
{
    // As many as ROOMS in Clay.shader: the nearest ones.
    const int Most = 8;
    // Into the wall around it, so that a doorway gets the light of both its rooms.
    const float Reach = 0.25f;
    static readonly int Atlas = Shader.PropertyToID("_RoomLight"), Shape = Shader.PropertyToID("_RoomShape"), Count = Shader.PropertyToID("_RoomCount"), Into = Shader.PropertyToID("_RoomInto"), Half = Shader.PropertyToID("_RoomHalf"), Page = Shader.PropertyToID("_RoomPage"), PowerOf = Shader.PropertyToID("_RoomPower"), NumberOf = Shader.PropertyToID("_RoomNumber"), LeastOf = Shader.PropertyToID("_RoomLeast");

    // Four blocks next to each other, see RoomBounce.Pixels.
    public Texture3D Grid;
    public Vector3 Middle, Size;
    public float Cell;
    // Goes down together with the lamps.
    [Range(0f, 1f)] public float Power = 1f;
    // How much stronger than it was worked out.
    public float Gain = 1f;
    // Linear. Reaches every corner, from above a little more than from below.
    [ColorUsage(false, true)] public Color Least = Color.clear;
    // The light of another room as in a mirror.
    public bool IsMirrored;
    // Of the room, and one more, when rooms can stand in the same place (House); 0 lights everything.
    [NonSerialized] public int Number;

    static readonly List<RoomLight> rooms = new List<RoomLight>();
    static readonly List<Texture3D> pages = new List<Texture3D>();
    // The first slice of each grid.
    static readonly Dictionary<Texture3D, int> first = new Dictionary<Texture3D, int>();
    static readonly Matrix4x4[] into = new Matrix4x4[Most];
    static readonly Vector4[] half = new Vector4[Most], page = new Vector4[Most], least = new Vector4[Most];
    static readonly float[] power = new float[Most], number = new float[Most];
    static Texture3D atlas;
    Room room;

    void OnEnable()
    {
        room = GetComponent<Room>();
        rooms.Add(this);
        if (rooms.Count == 1) RenderPipelineManager.beginContextRendering += Send;
    }

    void OnDisable()
    {
        rooms.Remove(this);
        if (rooms.Count > 0) return;
        RenderPipelineManager.beginContextRendering -= Send;
        Shader.SetGlobalInteger(Count, 0);
    }

    static void Send(ScriptableRenderContext context, List<Camera> cameras)
    {
        // While the only camera draws into a texture, the screen has none.
        if (cameras.Count == 0) return;
        // A room that was made again gets a new grid; a room that is switched off keeps its page.
        if (atlas == null || pages.Any(p => p == null) || rooms.Any(r => !first.ContainsKey(r.Grid))) Gather();
        Vector3 eye = cameras[0].transform.position;
        if (rooms.Count > Most) rooms.Sort((a, b) => a.Far(eye).CompareTo(b.Far(eye)));
        int count = 0;
        foreach (RoomLight own in rooms)
        {
            if (count == Most) break;
            // A room that is not shown may be anywhere, even inside another. Beside you it still lights the doorway in between.
            if (own.room != null && !own.room.IsShown && !own.room.IsBeside) continue;
            float scale = 1f / own.Cell;
            into[count] = Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-own.Middle) * (own.IsMirrored ? Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) * own.transform.worldToLocalMatrix : own.transform.worldToLocalMatrix);
            half[count] = (own.Size / 2f + Vector3.one * Reach) * scale;
            half[count].w = own.Cell;
            page[count] = new Vector4(own.Grid.width / 4, own.Grid.height, own.Grid.depth, first[own.Grid]);
            number[count] = own.Number;
            least[count] = own.Least * own.Power;
            power[count++] = own.Gain * own.Power;
        }
        Shader.SetGlobalInteger(Count, count);
        Shader.SetGlobalMatrixArray(Into, into);
        Shader.SetGlobalVectorArray(Half, half);
        Shader.SetGlobalVectorArray(Page, page);
        Shader.SetGlobalFloatArray(PowerOf, power);
        Shader.SetGlobalVectorArray(LeastOf, least);
        Shader.SetGlobalFloatArray(NumberOf, number);
        Shader.SetGlobalTexture(Atlas, atlas);
        Shader.SetGlobalVector(Shape, new Vector4(atlas.width, atlas.height, atlas.depth, 0f));
    }

    float Far(Vector3 eye)
    {
        Vector3 q = transform.InverseTransformPoint(eye) - Middle;
        return Vector3.Max(new Vector3(Mathf.Abs(q.x), Mathf.Abs(q.y), Mathf.Abs(q.z)) - Size / 2f, Vector3.zero).sqrMagnitude;
    }

    // All grids behind each other in one texture, because a shader cannot choose between textures.
    static void Gather()
    {
        pages.RemoveAll(p => p == null);
        pages.AddRange(rooms.Select(r => r.Grid).Distinct().Where(g => !pages.Contains(g)));
        if (atlas != null) DestroyImmediate(atlas);
        int wide = pages.Max(p => p.width / 4), high = pages.Max(p => p.height);
        atlas = new Texture3D(wide * 4, high, pages.Sum(p => p.depth), TextureFormat.RGBAHalf, false) { name = "Room light", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        NativeArray<ulong> all = atlas.GetPixelData<ulong>(0);
        first.Clear();
        int slice = 0;
        foreach (Texture3D grid in pages)
        {
            NativeArray<ulong> own = grid.GetPixelData<ulong>(0);
            int count = grid.width / 4;
            for (int z = 0; z < grid.depth; z++)
                for (int y = 0; y < grid.height; y++)
                    for (int block = 0; block < 4; block++)
                        NativeArray<ulong>.Copy(own, ((z * grid.height + y) * 4 + block) * count, all, (((slice + z) * high + y) * 4 + block) * wide, count);
            first[grid] = slice;
            slice += grid.depth;
        }
        atlas.Apply(false);
    }
}

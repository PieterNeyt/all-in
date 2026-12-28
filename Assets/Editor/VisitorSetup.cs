using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static RoomPuzzleSetup;

// Editor: who knocks on the door of the bedroom between two nights, waiting out of sight, and what they leave behind. Called by NightSetup after LastDaySetup, which copies the bedroom.
public static class VisitorSetup
{
    static readonly Vector3 stands = new Vector3(0.5f, 0f, -2.8f), hangs = new Vector3(-1.66f, 1.88f, -4.44f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string Models() => string.Join("\n", VisitorModels.All().Select(m => Model.Report(m, m.name == VisitorModels.Teller ? 15000 : 10000)));

    public static void Add(House house)
    {
        Transform own = Place(house.Rooms[NightRing.Bedroom].transform, "Visitors", Vector3.zero, Quaternion.identity);
        var visitors = own.gameObject.AddComponent<Visitors>();
        visitors.Place = Place(own, "Where they stand", stands, Quaternion.identity);
        var solid = visitors.Place.gameObject.AddComponent<CapsuleCollider>();
        (solid.center, solid.radius, solid.height, solid.enabled) = (V(0f, 1.1f, 0f), 0.36f, 2.2f, false);
        visitors.Solid = solid;
        visitors.Teller = Put(VisitorModels.Teller, own, stands, Quaternion.identity);
        visitors.Photographer = Put(VisitorModels.Photographer, own, stands, Quaternion.identity);
        visitors.Shoes = Put(VisitorModels.Shoes, own, Vector3.zero, Quaternion.identity);
        visitors.CardSolids = new Collider[3];
        for (int i = 0; i < 3; i++)
        {
            Transform card = Of(visitors.Teller, "Card " + i);
            var box = card.gameObject.AddComponent<BoxCollider>();
            (box.size, box.center) = (V(0.175f, 0.05f, 0.25f), V(0f, 0.02f, 0f));
            Touch(card.gameObject, visitors, i);
            visitors.CardSolids[i] = box;
        }
        visitors.Photo = AddPicture(own);
    }

    static VisitorPhoto AddPicture(Transform own)
    {
        var photo = Place(own, "Picture of everybody", Vector3.zero, Quaternion.identity).gameObject.AddComponent<VisitorPhoto>();
        photo.Stranger = Put(VisitorModels.Stranger, photo.transform, Vector3.zero, Quaternion.identity);
        photo.Frame = Put(VisitorModels.Frame, photo.transform, hangs, Quaternion.Euler(0f, 0f, 1.5f));
        photo.Eye = Place(photo.transform, "Lens", stands + V(0f, 1.62f, 0.4f), Quaternion.identity).gameObject.AddComponent<Camera>();
        (photo.Eye.clearFlags, photo.Eye.backgroundColor, photo.Eye.nearClipPlane, photo.Eye.farClipPlane, photo.Eye.depth, photo.Eye.enabled) = (CameraClearFlags.SolidColor, Color.black, 0.1f, 25f, -5f, false);
        UniversalAdditionalCameraData data = photo.Eye.GetUniversalAdditionalCameraData();
        (data.renderPostProcessing, data.renderShadows, data.requiresColorOption, data.requiresDepthOption) = (false, true, CameraOverrideOption.Off, CameraOverrideOption.Off);
        photo.Flash = Place(photo.transform, "Powder light", stands + V(0f, 2f, 0f), Quaternion.identity).gameObject.AddComponent<Light>();
        (photo.Flash.type, photo.Flash.range, photo.Flash.color, photo.Flash.shadows, photo.Flash.enabled) = (LightType.Point, 11f, new Color(1f, 0.93f, 0.8f), LightShadows.None, false);
        // A quad is seen from its -z.
        GameObject print = GameObject.CreatePrimitive(PrimitiveType.Quad);
        print.name = "Print";
        Object.DestroyImmediate(print.GetComponent<Collider>());
        print.transform.SetParent(photo.Frame, false);
        print.transform.SetLocalPositionAndRotation(V(0f, 0f, 0.017f), Quaternion.Euler(0f, 180f, 0f));
        print.transform.localScale = V(VisitorModels.Picture.x, VisitorModels.Picture.y, 1f);
        photo.Picture = print.GetComponent<MeshRenderer>();
        photo.Picture.sharedMaterial = Paper();
        photo.Picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return photo;
    }

    // Lit by nothing, so as dark as paper in this room is.
    static Material Paper()
    {
        const string path = Model.Folder + "/Picture print.mat";
        var paper = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (paper == null) AssetDatabase.CreateAsset(paper = new Material(Shader.Find("Universal Render Pipeline/Unlit")), path);
        paper.color = new Color(0.42f, 0.4f, 0.37f);
        EditorUtility.SetDirty(paper);
        return paper;
    }
}

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor: makes the guest book and lays it on the desk of the open hall. HallScene does the same when it makes the hall again.
public static class BookSetup
{
    // Next to the bell, turned to whoever stands in front of the desk.
    static readonly Vector3 Place = new Vector3(-8.98f, 1.02f, 15.3f);

    [MenuItem("Hotel/Parts/Guest book")]
    public static void Add()
    {
        foreach (Guestbook old in Object.FindObjectsByType<Guestbook>()) Object.DestroyImmediate(old.gameObject);
        GameObject oldRest = GameObject.Find("Place of the book");
        if (oldRest != null) Object.DestroyImmediate(oldRest);
        Physics.SyncTransforms();
        Vector3 place = Place;
        if (!Physics.Raycast(place + Vector3.up, Vector3.down, out RaycastHit desk, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) throw new System.InvalidOperationException("There is no desk for the guest book.");
        Transform rest = new GameObject("Place of the book").transform;
        // Shut and on its back: the front lies up, 0.02 above the desk.
        rest.SetPositionAndRotation(desk.point + Vector3.up * 0.021f, Quaternion.LookRotation(Vector3.down, Vector3.left) * Quaternion.Euler(0f, 0f, 7f));

        var model = (GameObject)PrefabUtility.InstantiatePrefab(GuestbookModel.Build());
        model.name = "Guest book";
        Transform Part(string name) => model.GetComponentsInChildren<Transform>().First(t => t.name == name);
        var box = model.AddComponent<BoxCollider>();
        (box.center, box.size) = (new Vector3(0.12f, 0f, 0f), new Vector3(0.27f, 0.34f, 0.06f));
        var book = model.AddComponent<Guestbook>();
        (book.Left, book.Spine, book.Leaf, book.LeftPage, book.RightPage) = (Part("Left"), Part("Spine"), Part("Leaf"), Part("Left page"), Part("Right page"));
        (book.Solid, book.Desk, book.Castle, book.Clay) = (box, rest, Object.FindAnyObjectByType<Fixed>(), Model.Clay());
        book.transform.SetPositionAndRotation(rest.position, rest.rotation);
        book.Left.localRotation = Quaternion.Euler(0f, -180f, 0f);
        book.Spine.localRotation = Quaternion.Euler(0f, -90f, 0f);
        book.Leaf.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(model.scene);
    }
}

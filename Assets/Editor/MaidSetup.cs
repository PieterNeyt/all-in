using UnityEditor;
using UnityEngine;

// Editor: puts the cleaning lady in the scene of the nights. Called by NightSetup, after the hunter.
public static class MaidSetup
{
    public static void Add()
    {
        var maid = new GameObject("The maid").AddComponent<Maid>();
        maid.Floor = maid.gameObject.AddComponent<MaidFloor>();
        GameObject Of(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
        (maid.Floor.Dirt, maid.Floor.Wet, maid.Floor.Sign) = (Of("Blood pool"), Of("Wet spot"), Of("Wet floor sign"));
        maid.Look = CastleSetup.Put("Cleaning lady", null).GetComponent<MaidLook>();
    }
}

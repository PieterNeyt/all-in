using System;
using UnityEngine;

// The trees: they breathe, and what is far away has no bark. What the wall hides is not drawn at all.
public class WoodsPlaceTrees : WoodsPart
{
    [Serializable]
    public class Tree
    {
        // Far: the light version, from LightFrom metres on. Swells: the parts of the near one that breathe, all with the middle of the stem as their origin.
        public GameObject Near, Far;
        public Transform[] Swells;
        public Vector3 At;
        public float Size, LightFrom;
        [NonSerialized] public bool IsLight;
    }

    // How much thicker a stem is when it is full, and metres between coming near and going away again.
    const float Swell = 0.045f, Between = 1.5f;
    // Whoever is before the first cannot see what lies behind the wall, and past the second nothing that lies before it.
    const float SeesBehind = 40f, SeesBefore = 69f;
    // From the throat only what stands around the mouth is to be seen, and until this near to the end nobody sees bark.
    const float SeesFromThroat = 24f, Out = -5f;

    public Tree[] Trees;
    public GameObject Before, Behind;

    public override void Show(WoodsMoment now)
    {
        WoodsPlaceBreath.Run(now);
        Turn(Before, now.Eye.z < SeesBefore);
        Turn(Behind, now.Eye.z > SeesBehind);
        foreach (Tree tree in Trees)
        {
            float far = Vector3.Distance(tree.At, now.Eye);
            tree.IsLight = far > tree.LightFrom + (tree.IsLight ? -Between : 0f) || now.Eye.z < Out;
            bool isSeen = now.Stage != WoodsStage.Throat || tree.At.z < SeesFromThroat;
            Turn(tree.Near, isSeen && !tree.IsLight);
            Turn(tree.Far, isSeen && tree.IsLight);
            float wide = 1f + Swell * WoodsPlaceBreath.At(tree.At);
            var size = new Vector3(wide, 1f, wide);
            if (tree.IsLight) tree.Far.transform.localScale = size * tree.Size;
            else foreach (Transform part in tree.Swells) part.localScale = size;
        }
    }

    public override void Leave() { }

    static void Turn(GameObject thing, bool isOn)
    {
        if (thing.activeSelf != isOn) thing.SetActive(isOn);
    }
}

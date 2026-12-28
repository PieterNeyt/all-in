using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Whoever is alone in the woods has no friend to see the bark on, so the pools show it on himself: a copy of your own body, far aside in the mist, seen from as deep below the water as you look from above it.
public class WoodsPlaceMirror : WoodsPart
{
    // Where the copy stands, in the space of the woods, and how many lines the picture has.
    static readonly Vector3 Aside = new Vector3(-320f, 0f, 0f);
    const int Lines = 360;
    // Metres to the middle of a pool, and how far down you look before there is something to see.
    const float Near = 5f, Down = -0.15f;

    static readonly int SelfId = Shader.PropertyToID("_WoodsSelf"), SelfOnId = Shader.PropertyToID("_WoodsSelfOn");

    public Camera Eye;
    // The middle of every pool behind the wall.
    public Vector3[] Pools;

    readonly List<(Transform copy, Transform real)> pairs = new List<(Transform, Transform)>();
    WoodsBark bark;
    WoodsBarkSuit suit;
    RenderTexture picture;

    public override void Show(WoodsMoment now)
    {
        bool isAlone = now.IsFrom(WoodsStage.Rim) && now.Stage < WoodsStage.Chase && Woods.Now.RootCount == 1 && Woods.Now.PlaceOf(Crew.Now.Me) == 0;
        bool isSeen = isAlone && now.Ahead.y < Down && Pools.Any(p => Vector3.Distance(p, now.Eye) < Near);
        if (isSeen && picture == null) Make();
        if (picture == null) return;
        Shader.SetGlobalFloat(SelfOnId, isSeen ? 1f : 0f);
        Eye.enabled = isSeen;
        pairs[0].copy.gameObject.SetActive(isSeen);
        if (isSeen) Follow();
    }

    public override void Leave()
    {
        Shader.SetGlobalFloat(SelfOnId, 0f);
        if (picture == null) return;
        Eye.enabled = false;
        Eye.targetTexture = null;
        suit.TakeOff();
        Destroy(pairs[0].copy.gameObject);
        picture.Release();
        Destroy(picture);
        picture = null;
        pairs.Clear();
    }

    void Make()
    {
        Camera view = Crew.Now.View;
        picture = new RenderTexture(Mathf.RoundToInt(Lines * view.aspect), Lines, 16, RenderTextureFormat.ARGB32) { name = "Yourself in the water" };
        Shader.SetGlobalTexture(SelfId, picture);
        Eye.targetTexture = picture;
        GameObject copy = Instantiate(TripSkins.Now.Friends[Crew.Now.Me], transform);
        copy.name = "Yourself in the water";
        House.Mark(copy.transform, -1);
        Pair(copy.transform, Crew.Now.Mine.GetComponentInChildren<OwnBody>(true).Gait.Walker.transform);
        bark = Woods.Now.Parts.OfType<WoodsBark>().First();
        suit = new WoodsBarkSuit(bark.Barks[Crew.Now.Me], copy.transform, false);
    }

    void Pair(Transform copy, Transform real)
    {
        pairs.Add((copy, real));
        foreach (Transform part in copy)
        {
            Transform other = real.Find(part.name);
            if (other != null) Pair(part, other);
        }
    }

    void Follow()
    {
        Vector3 aside = transform.TransformVector(Aside);
        pairs[0].copy.SetPositionAndRotation(pairs[0].real.position + aside, pairs[0].real.rotation);
        for (int i = 1; i < pairs.Count; i++) pairs[i].copy.SetLocalPositionAndRotation(pairs[i].real.localPosition, pairs[i].real.localRotation);
        suit.Show(bark.Grown);
        Camera view = Crew.Now.View;
        Vector3 at = view.transform.position + aside;
        at.y = 2f * transform.position.y - at.y;
        Eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Over(view.transform.forward), Over(view.transform.up)));
        (Eye.fieldOfView, Eye.aspect) = (view.fieldOfView, view.aspect);
    }

    // As the water turns it over.
    static Vector3 Over(Vector3 way) => new Vector3(way.x, -way.y, way.z);
}

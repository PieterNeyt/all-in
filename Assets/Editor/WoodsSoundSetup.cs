using UnityEngine;

// Editor: what is heard in the woods. After WoodsSound.Make and MixerSetup.
public static class WoodsSoundSetup
{
    public static WoodsPart[] Add(Transform woods)
    {
        var sounds = new GameObject("Sounds").AddComponent<WoodsSounds>();
        sounds.transform.SetParent(woods, false);
        return new WoodsPart[] { sounds };
    }
}

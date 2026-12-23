using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: puts both players and the chain in a scene. For two computers, leave Partner out and give the far body a RemoteBody.
public static class PlaySetup
{
    // The player is finished already: eye with camera, feet, sounds and hint. The other body copies from it.
    public static Partner AddPartner(Player player, Vector3 place, float turn)
    {
        var view = player.Eye.GetComponent<Camera>();
        player.Eye = NewEye(player);
        view.transform.SetParent(player.Eye, false);
        view.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        view.name = "View";

        var other = new GameObject("Second player").AddComponent<Player>();
        other.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        other.Who = player.Who == Speaker.Nerd ? Speaker.Driver : Speaker.Nerd;
        (other.Wood, other.Stone, other.Hint) = (player.Wood, player.Stone, player.Hint);
        other.Eye = NewEye(other);
        other.Feet = Object.Instantiate(player.Feet, other.transform);
        other.Feet.name = "Feet";
        // The steps of somebody else come from where they walk.
        other.Feet.spatialBlend = 1f;

        var chain = new GameObject("Chain").AddComponent<Chain>();
        chain.Bodies = new[] { Body(player, view), Body(other, view) };
        chain.Material = chain.Bodies[0].GetComponentsInChildren<Renderer>(true).First().sharedMaterial;
        chain.Sound = new GameObject("Clinks").AddComponent<AudioSource>();
        chain.Sound.transform.SetParent(chain.transform, false);
        (chain.Sound.playOnAwake, chain.Sound.spatialBlend, chain.Sound.minDistance) = (false, 1f, 0.8f);

        var partner = new GameObject("Partner").AddComponent<Partner>();
        (partner.Bodies, partner.View, partner.Chain) = (new[] { player, other }, view, chain);
        return partner;
    }

    static Transform NewEye(Player player)
    {
        Transform eye = new GameObject("Eye").transform;
        eye.SetParent(player.transform, false);
        eye.localPosition = Vector3.up * player.EyeHeight;
        return eye;
    }

    static OwnBody Body(Player player, Camera view)
    {
        string model = player.Who == Speaker.Nerd ? "1 The IT nerd" : "2 The big one";
        OwnBody body = FriendSetup.AddOwnBody(player, $"{Model.Folder}/{model}.prefab", player.Who);
        body.View = view;
        // Others see this face.
        body.Gait.Face = body.Gait.Walker.gameObject.AddComponent<Face>();
        body.Gait.Face.Find();
        return body;
    }
}

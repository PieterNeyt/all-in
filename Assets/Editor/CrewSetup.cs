using UnityEditor;
using UnityEngine;

// Editor: the four bodies of the night and the one camera. Without Partner, Chain and NetStage.
public static class CrewSetup
{
    static readonly string[] Models = { "2 The big one", "1 The IT nerd", "3 The tiny tourist", "4 The gym bro" };

    public static string ModelOf(Speaker who) => $"{Model.Folder}/{Models[(int)who]}.prefab";

    // The player is finished already, with its camera as the Eye and with its Hint (HallScene.Me); the others copy from it.
    // Starts: four points on the floor of the bedroom, below that room, z the way they look.
    public static Crew Add(Player player, Transform[] starts)
    {
        var crew = new GameObject("Crew").AddComponent<Crew>();
        (crew.View, crew.Starts, crew.Bodies) = (player.Eye.GetComponent<Camera>(), starts, new Player[Crew.Most]);
        for (int i = 0; i < Crew.Most; i++)
        {
            Player body = i == 0 ? player : new GameObject().AddComponent<Player>();
            (body.name, body.Who, body.Hint, body.HasControl) = (Plan.Names[i], (Speaker)i, player.Hint, false);
            Transform eye = new GameObject("Eye").transform;
            eye.SetParent(body.transform, false);
            eye.localPosition = Vector3.up * body.EyeHeight;
            body.Eye = eye;
            body.transform.SetPositionAndRotation(starts[i].position, starts[i].rotation);
            OwnBody own = FriendSetup.AddOwnBody(body, ModelOf(body.Who), body.Who);
            own.View = crew.View;
            // Others see this face.
            own.Gait.Face = own.Gait.Walker.gameObject.AddComponent<Face>();
            own.Gait.Face.Find();
            StorySetup.AddVoice(own.Gait, body.Who);
            crew.Bodies[i] = body;
        }
        crew.View.name = "View";
        crew.Glow = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/NightGlow.shader");
        crew.View.transform.SetParent(player.Eye, false);
        crew.View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        return crew;
    }
}

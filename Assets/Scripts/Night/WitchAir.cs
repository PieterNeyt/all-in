using UnityEngine;

// The stair down to the witch room: water drips somewhere in the dark, and now and then somebody says a word right behind whoever is on it. Every computer has its own.
public class WitchAir : MonoBehaviour
{
    const float DripsFrom = 1.2f, DripsTo = 4.5f, WhispersFrom = 9f, WhispersTo = 26f, Behind = 0.7f;

    public Room Room;
    // In places of the room: the ground at both ends of the stair, and how high its vault is above that.
    public Vector3 Foot, Head;
    public float High;

    float drips = DripsFrom, whispers = WhispersFrom;

    void Update()
    {
        if (!Room.IsShown || House.Now.Here != NightRing.Ritual) return;
        if ((drips -= Time.deltaTime) < 0f)
        {
            drips = Random.Range(DripsFrom, DripsTo);
            // More of it at the bottom, and heard where it leaves the vault.
            Vector3 at = Vector3.Lerp(Foot, Head, Random.value * Random.value) + Vector3.up * (High - 0.2f);
            Mixer.Here.Play("Stone drips", transform.TransformPoint(at), Random.Range(0.25f, 0.6f));
        }
        Transform eye = Crew.Now.View.transform;
        Vector3 own = transform.InverseTransformPoint(eye.position);
        if (own.z < Foot.z || own.z > Head.z || (whispers -= Time.deltaTime) > 0f) return;
        whispers = Random.Range(WhispersFrom, WhispersTo);
        Mixer.Here.Play("Whisper beside", eye.position - eye.forward * Behind, 0.35f);
    }
}

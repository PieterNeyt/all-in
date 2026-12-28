using UnityEngine;

// A floor that gives you away, unless you crouch: wet carpet, loose planks.
public class LoudFloor : MonoBehaviour
{
    const float Between = 1.2f;

    public Vector3 Size;
    public float Reach;

    float gone;

    void Update()
    {
        // The rooms also stand in the old scenes, where nobody hunts.
        if (Hunter.Now == null) return;
        Player me = Crew.Now.Mine;
        Vector3 at = transform.InverseTransformPoint(me.transform.position);
        if (me.InAir || me.Crouched > 0.5f || Mathf.Abs(at.x) > Size.x / 2f || Mathf.Abs(at.y) > Size.y / 2f || Mathf.Abs(at.z) > Size.z / 2f) return;
        gone += new Vector2(me.Speed.x, me.Speed.z).magnitude * Time.deltaTime;
        if (gone < Between) return;
        gone = 0f;
        Hunter.Now.Noise(House.Now.SpotOf(me.transform.position), Reach);
    }
}

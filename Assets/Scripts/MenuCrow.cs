using System.Collections;
using UnityEngine;

// Sits at the board you choose and looks at you, a little too long.
public class MenuCrow : MonoBehaviour
{
    const float HopTime = 0.3f;

    public Transform Head, WingL, WingR;
    public AudioSource Voice;

    Transform perch;
    Vector3 from;
    float hop = 1f, untilLook, turn, nod, tilt, wantedTurn, wantedNod, wantedTilt;
    bool isGone;

    public void Sit(Transform peg)
    {
        if (perch == peg) return;
        if (perch != null) hop = 0f;
        (from, perch) = (transform.position, peg);
    }

    public void Caw()
    {
        Voice.pitch = Random.Range(0.92f, 1.08f);
        Voice.Play();
    }

    // Up and over the wall, before the gate is open.
    public IEnumerator Leave()
    {
        isGone = true;
        Caw();
        Vector3 start = transform.position, away = start + new Vector3(9f, 14f, 24f);
        Quaternion heading = transform.rotation, ahead = Quaternion.LookRotation(away - start);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f)
        {
            transform.position = Vector3.Lerp(start, away, t * t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.2f;
            transform.rotation = Quaternion.Slerp(heading, ahead, t * 5f);
            Spread(1f, Time.time * 34f);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (isGone || perch == null) return;
        hop = Mathf.Min(1f, hop + Time.deltaTime / HopTime);
        transform.position = Vector3.Lerp(from, perch.position, Mathf.SmoothStep(0f, 1f, hop)) + Vector3.up * Mathf.Sin(hop * Mathf.PI) * 0.16f;
        Spread(Mathf.Sin(hop * Mathf.PI), Time.time * 40f);
        // A bird's head does not glide: it jumps, and then stands still.
        untilLook -= Time.deltaTime;
        if (untilLook < 0f)
        {
            untilLook = Random.Range(0.5f, 3.2f);
            bool isAtYou = Random.value < 0.4f;
            (wantedTurn, wantedNod, wantedTilt) = isAtYou ? (70f, -4f, Random.Range(-18f, 18f)) : (Random.Range(-60f, 60f), Random.Range(-12f, 22f), 0f);
        }
        float quick = 1f - Mathf.Exp(-26f * Time.deltaTime);
        (turn, nod, tilt) = (Mathf.Lerp(turn, wantedTurn, quick), Mathf.Lerp(nod, wantedNod, quick), Mathf.Lerp(tilt, wantedTilt, quick));
        Head.localRotation = Quaternion.Euler(nod, turn, tilt);
    }

    void Spread(float open, float beat)
    {
        float lift = open * (78f + Mathf.Sin(beat) * 38f);
        WingL.localRotation = Quaternion.Euler(0f, 0f, -lift);
        WingR.localRotation = Quaternion.Euler(0f, 0f, lift);
    }
}

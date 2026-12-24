using System;
using UnityEngine;

// What drips off him and stays on the floor. The same few drops over and over; they lie in the room, because rooms are put elsewhere.
[Serializable]
public class DemonDrops
{
    const int Most = 24;
    const float High = 0.004f;

    // Hidden; the others are copies of it.
    public GameObject Drop;

    readonly Transform[] all = new Transform[Most];
    // Since the last cleaning.
    int left;

    public void Leave(Vector3 floor, Transform room)
    {
        int i = left++ % Most;
        if (all[i] == null) all[i] = UnityEngine.Object.Instantiate(Drop).transform;
        Transform drop = all[i];
        drop.SetParent(room, false);
        drop.SetPositionAndRotation(floor + new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), High, UnityEngine.Random.Range(-0.12f, 0.12f)), Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
        drop.localScale = Vector3.one * UnityEngine.Random.Range(0.5f, 1.3f);
        drop.gameObject.SetActive(true);
    }

    public void Clean()
    {
        for (int i = 0; i < Mathf.Min(left, Most); i++) all[i].gameObject.SetActive(false);
        left = 0;
    }
}

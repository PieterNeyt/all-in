using System.Collections.Generic;
using UnityEngine;

// Owner: net. The one to four people who play. A body has the number of its Speaker: Driver 0, Nerd 1, Tourist 2, Bro 3.
public class Crew : MonoBehaviour
{
    public const int Most = 4;
    public static Crew Now { get; private set; }

    // By number. The body of whoever does not play is switched off.
    public Player[] Bodies;

    public int Me => throw new System.NotImplementedException();
    public Player Mine => Bodies[Me];
    // The numbers of those who play now.
    public IReadOnlyList<int> Playing => throw new System.NotImplementedException();
    // Where a body is, also when its room does not stand on this computer.
    public RoomSpot At(int body) => throw new System.NotImplementedException();
    public BodyState StateOf(int body) => throw new System.NotImplementedException();
    // From 0 to 1, also of whoever is far away. For the ears of the hunter.
    public float Loudness(int body) => throw new System.NotImplementedException();
}

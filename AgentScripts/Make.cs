using System;
using System.Threading.Tasks;
using UnityEngine;

public static class Make
{
    public static string Room() => Lineup.Room();

    // One at a time with a pause, so it can be followed live.
    public static async Task<string> Friends()
    {
        string report = "";
        for (int i = 0; i < People.Friends.Length; i++)
        {
            report += Lineup.Show(People.Build(People.Friends[i]), new Vector3(i * 1.15f, 0f, 0f), 15000) + "\n";
            await Task.Delay(800);
        }
        return report;
    }

    public static async Task<string> Rest()
    {
        string report = "";
        foreach ((Func<GameObject> build, Vector3 place, int budget) in new (Func<GameObject>, Vector3, int)[]
        {
            (PorterKeys.Build, new Vector3(4.8f, 0f, 0f), 20000),
            (ClockModel.Build, new Vector3(6.3f, 1.55f, 0f), 3000),
            (ClockModel.BuildLaughing, new Vector3(7.2f, 1.55f, 0f), 6000),
            (Furniture.Bed, new Vector3(9.2f, 0f, -0.6f), 3000),
            (Furniture.Nightstand, new Vector3(10.7f, 0f, 0f), 3000),
            (Furniture.Suitcase, new Vector3(11.7f, 0f, 0f), 3000),
            (Furniture.Toilet, new Vector3(12.8f, 0f, 0f), 3000),
            (Host.Build, new Vector3(14.3f, 0f, 0f), 15000),
            (Van.Build, new Vector3(17.2f, 0f, 0f), 15000),
        })
        {
            report += Lineup.Show(build(), place, budget) + "\n";
            await Task.Delay(800);
        }
        return report;
    }
}

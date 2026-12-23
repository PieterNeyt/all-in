using System;
using System.Threading.Tasks;
using UnityEngine;

// The outside world. Models only makes the models, Scene puts them together.
public static class Outside
{
    static readonly (string name, Func<GameObject> build, int budget)[] Everything =
    {
        ("nature", () => Nature.Autumn("Autumn orange", "#d9731f", "#a8481a", 10f, 3.3f, 1500, 1), 9000),
        ("nature", () => Nature.Autumn("Autumn orange far", "#d9731f", "#a8481a", 10f, 3.3f, 330, 1), 3000),
        ("nature", () => Nature.Autumn("Autumn yellow", "#e0a52e", "#b8741f", 11f, 2.8f, 1500, 2), 9000),
        ("nature", () => Nature.Autumn("Autumn yellow far", "#e0a52e", "#b8741f", 11f, 2.8f, 330, 2), 3000),
        ("nature", () => Nature.Autumn("Autumn red", "#b83a1c", "#7d2417", 9f, 3f, 1500, 3), 9000),
        ("nature", () => Nature.Autumn("Autumn red far", "#b83a1c", "#7d2417", 9f, 3f, 330, 3), 3000),
        ("nature", () => Nature.Pine("Pine", 15f, 2.9f, 13, 1), 1200),
        ("nature", () => Nature.Pine("Pine far", 14f, 3.1f, 7, 3), 600),
        ("nature", Nature.DeadTree, 1200), ("nature", Nature.Rock, 300), ("nature", Nature.Grass, 100), ("nature", Nature.Litter, 100), ("nature", Nature.Bird, 50),
        ("road", Roadside.Lantern, 600), ("road", Roadside.Sign, 2500),
        ("reviewer", Reviewer.Build, 150000),
        ("reviewer", Reviewer.Before, 150000),
        ("yard", Yard.Pumpkin, 1000), ("yard", Yard.Gargoyle, 3000), ("yard", Yard.Pedestal, 100), ("yard", Yard.Fountain, 1500), ("yard", Yard.Luggage, 7000), ("yard", Yard.Torch, 600), ("yard", Yard.Barrel, 400), ("yard", Yard.Grave, 200),
        ("yard", () => Yard.OldCar("Old car blue", "#4a6272", 1), 2500), ("yard", () => Yard.OldCar("Old car red", "#7a352c", 5), 2500), ("yard", () => Yard.OldCar("Old car cream", "#a3977a", 9), 2500),
        ("cast", () => People.Build(People.Friends[0]), 150000), ("cast", () => People.Build(People.Friends[1]), 150000), ("cast", () => People.Build(People.Friends[2]), 150000), ("cast", () => People.Build(People.Friends[3]), 150000),
        ("case", () => Furniture.Suitcase("Suitcase brown", "#8a5426"), 6000), ("case", () => Furniture.Suitcase("Suitcase teal", "#2f6f78"), 6000), ("case", () => Furniture.Suitcase("Suitcase pink", "#b83f5e"), 6000), ("case", () => Furniture.Suitcase("Suitcase green", "#4d5a38"), 6000), ("case", () => Furniture.Suitcase("Suitcase black", "#26242c"), 6000),
        ("host", Host.Build, 150000), ("van", Van.Build, 80000), ("castle", Castle.Build, 250000), ("land", Land.Build, 55000),
    };

    // One group by name, or all.
    public static async Task<string> Models(string group)
    {
        // The open scene draws the meshes that are about to be replaced.
        foreach (Scatter scatter in UnityEngine.Object.FindObjectsByType<Scatter>()) scatter.enabled = false;
        string report = "";
        Model.ForFilm = true;
        try
        {
        foreach ((string name, Func<GameObject> build, int budget) in Everything)
        {
            if (group != "all" && group != name) continue;
            report += Model.Report(build(), budget) + "\n";
            await Task.Yield();
        }
        }
        finally
        {
            Model.ForFilm = false;
        }
        return report;
    }

    public static string Scene() => Arrival.Build();

    public static void Preview(float at) => Arrival.Preview(at);

    public static string Sound() => OpeningSound.Make();
}

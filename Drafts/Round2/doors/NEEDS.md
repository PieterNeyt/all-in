# What doors needs in files of others

## Drafts/Round2/pace/Assets/Editor/StorySetup.cs (agent 1): the frame of the hall door belongs to both sides
With the hall hidden, its frame disappears around the shut door too. Below its port, `Fixed` shows it as long as one of both sides is seen.

Old:
```
        Transform upper = hall.GetComponentsInChildren<Transform>().First(t => t.name == "Upper door R");
```
New:
```
        Transform upper = hall.GetComponentsInChildren<Transform>().First(t => t.name == "Upper door R");
        upper.SetParent(hall.At("UpperRight"), true);
```

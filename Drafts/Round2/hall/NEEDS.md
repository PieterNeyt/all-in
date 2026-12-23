# What hall needs in files of others

The desk moved to the door and the good chairs to the fire. Everything here belongs to that move, so take it over together with the hall, before `HallScene.Build` runs. The last two stand on their own.

## Assets/Editor/BookSetup.cs
- old `new Vector3(-8.98f, 1.02f, 15.3f)`
- new `new Vector3(-8.18f, 1.02f, 5.7f)`

## Assets/Editor/CarrySetup.cs
- old `V(-9.1f, 1.7f, 16.3f)`
- new `V(-8.3f, 1.7f, 6.7f)`
- old `V(-9.15f, 1.7f, 13.4f)`
- new `V(-8.35f, 1.7f, 4.15f)`

## Assets/Scripts/HuntRules.cs
- old `DeskBell = new Vector3(-9f, 1.1f, 14.2f)`
- new `DeskBell = new Vector3(-8.2f, 1.1f, 4.6f)`
- old `LeftTable = new Vector3(-9.2f, 0.7f, 4.5f)`
- new `LeftTable = new Vector3(-8.35f, 0.7f, 17.1f)`
- old `Desk = new Vector3(-9f, 1.13f, 15.9f)`
- new `Desk = new Vector3(-8.2f, 1.13f, 6.3f)`
- old `new HuntSpot(HuntKind.High, -12.86f, 2.13f, 15f, Numbers)`
- new `new HuntSpot(HuntKind.High, -12.86f, 2.13f, 5.3f, Numbers)`
- old `new HuntSpot(HuntKind.Low, -8.23f, 0.03f, 3.3f, Chair)`
- new `new HuntSpot(HuntKind.Low, -9.63f, 0.03f, 13.75f, Chair)`
- old `new HuntSpot(HuntKind.Low, -8.53f, 0.03f, 5.7f, Chair)`
- new `new HuntSpot(HuntKind.Low, -9.63f, 0.03f, 16.25f, Chair)`

## Assets/Scripts/Arrive.cs: the hall is there when you come in
The hall is loaded, but this script holds a black picture in front of it for 3.8 seconds, after `Passage` has already opened its own.
- old `Darkness = 1.2f, Fade = 2.6f`
- new `Darkness = 0.3f, Fade = 0.9f`

## Assets/Editor/Models/Stonework.cs (agent 5), `Runner`: the brown triangle of rugs.png
The two sides of the loose corner are the wrong way round: `Soft` looks along d/dr x d/dc, so the red one faces the floor and the pale back faces you.
- old `HallFurniture.Soft(flap, Red, 6, 7, (r, c) => Curled(r, c, 0f), (r, c) => 1f - 0.2f * r);`
- new `HallFurniture.Soft(flap, Red, 6, 7, (r, c) => Curled(r, 1f - c, 0f), (r, c) => 1f - 0.2f * r);`
- old `HallFurniture.Soft(flap, Backing, 6, 7, (r, c) => Curled(r, 1f - c, 0.012f), (r, c) => 0.9f);`
- new `HallFurniture.Soft(flap, Backing, 6, 7, (r, c) => Curled(r, c, 0.012f), (r, c) => 0.9f);`

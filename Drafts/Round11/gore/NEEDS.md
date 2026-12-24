# gore: needs
## Put in
1. Merge in the order of parts2.txt (gore after `seen`): compiles with 0 errors.
2. `Demon.Build()` (menu Hotel/Night/The demon) MUST run: the scripts have new fields and the prefab has new parts. Without it he throws errors.
3. No room, hall, sound or ScareModels has to be made again. The scene holds him as a prefab, so it should follow; if his "Slime" or "Splash" is missing in the scene, run `bash AgentScripts/night.sh scene`.
4. Look at once in the game: a scare, a drag, a walk past at 3 m, "Jump scares: Fewer" and "Gore: Less".

## CHOICES
- "Level 3" is the third stage of DemonPart, danger 0.8. Floor drops start there, 24 at most.
- Catches are counted on every computer by itself, so no network message changed. Whoever joins later sees less blood until the next night.
- "Gore: Less" takes away stains, runs and floor drops. What is painted on teeth, gums and gashes stays.
- In the scare no lamp of the castle shines on him (Light Layers: `DemonLook.Lamps`, `Own`, `Unlit`), a black ball (`Shade`) closes round the player from 16 to 1.5 m in 0.2 s, and `_Dimmed` goes to 1. Tuning: `Dies`, `SeenBefore`, `SeenAfter` in DemonScare. Layer 2 (`Unlit`) must stay without lamps.
- Blood on the picture: 16 flat splats left and right, spread over 0.95 s, only as light as their own colour (`Glass` in DemonGore). No slime drops there any more.
- Arms: 17 points round and round ends; from the third stage the forearms are bare. Paid for with fewer triangles in slime, eyes and cuff rings.
- The scare lamp went from 1.5 to 1.05, because it bleached the wet flesh.
- Eyes from the third stage on: 20% smaller, deeper, lids over them, the right one narrower. `DemonSkull.Hood`, `Sag`, `Shrunk`; the white in the scare is `#525c42` in DemonHorns.
- Tuning: `BloodBegins`, `BloodEnds`, `BloodOfOne`, `Drips` in DemonLook, the lamp in `DemonScare.Light`.

## WANTS
- While the jaw snaps shut in the scare (1.07 s) a thin line of the right eyeball shows under its lower lid.
- The meat hanging from the upper gum shines a bit like plastic.

## NOT proven
- Nothing ran in Unity: all pictures and numbers come from the drawing tool.
- Frame time. In plain .NET slime costs 0.04 ms a frame and the open mouth 0.27 to 0.32 ms, was 0.17. Slime makes no garbage per frame there (19 KB once).
- Garbage of blood, splash and floor drops was not measured.
- Floor drops on stairs, and in a room that is switched off or moved.
- The scare after this change: the black ball, the Light Layers and the splats were not seen in Unity. The drawing tool does not draw the ball. A wall nearer than 1.5 m stays in the picture, lit only by its lamps.
- Two computers.

# Seamless: what to run, in this order

Replaces `Passage.cs`; the other files in Assets are new. No scene or prefab has to be built again. `Black` on Arrive and WakeUp stays as a field because their builders fill it.

```
node AgentScripts/fixes.js Drafts/Round8/seamless/FIXES.md
cp -r Drafts/Round8/seamless/Assets/. Assets/
node AgentScripts/fixes.js Drafts/Round8/seamless/FIXES.md really
bash AgentScripts/go.sh
bash AgentScripts/exe.sh build release
STAY=8 bash AgentScripts/exe.sh solo Dinner
STAY=8 bash AgentScripts/exe.sh two Dinner
```

Does a block not fit because another round went in first: correct it in `Check/make.js`, run `node Drafts/Round8/seamless/Check/make.js`, and `bash Drafts/Round8/seamless/Check/check.sh` compiles everything on a copy.

## What only running can prove

1. FIRST: a voice line while a scene waits. Voice.cs uses Resources.Load while Castle (from the bedroom on) or Dinner (from the strokes of midnight on) is held at 90 %. If the game hangs or the scene comes too early there: take out the two `Session.Prepare` lines in Story.cs and Evening.cs. Then loading begins at Session.Go, still while everybody plays, only the wait before the change gets longer.
2. `exe_change_Hall.png`: the picture of the film must be upright and have the same brightness. Upside down: Cover.Hang. Too light or dark: the format of the RenderTexture in Cover.Shoot.
3. `longest frame of the change` and `picture held` in the lines of exe.sh. That is how long the picture stands still.
4. The tour does not stand in the bedroom or at the table, so it gets the lids. The same-room change needs one real run: Hall to the end, and Castle on time at the table, alone and with TryTwo.
5. A guest that comes in during Castle, CONTINUE with two, and the host leaving while the guest loads.

## For whoever makes a change of his own (scare, dinner)

`Session.Take("Dinner", new MyCover())` on BOTH computers at the same moment of the state. MyCover is a `Cover`: Shut (movement before), Wait (every frame between), Open, Clear. It draws on the canvas it gets. `Session.Prepare("Dinner")` some 20 s earlier; Evening does it at midnight already. Without a Cover of its own a late Dinner gets the lids of EyesCover.

`Teller.BlinkBlack` is now 0.45, `SurelyBlack` and `ScareShow.Black` 0.25. Do not write 0.6 yourself: use the constants. The blinks of the parts after dinner keep their length (`Teller.BlinkLasts`).

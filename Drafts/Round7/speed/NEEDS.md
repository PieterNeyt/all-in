# speed: what must be run, in this order

Nothing here is measured in the game yet. Keep a change only when its numbers say so. No game open while measuring; plugged in; three runs each, compare the middle one.

`exe.sh` draws at 1280x720. That says nothing about a full screen, so measure like this (from the project folder):

    go() { "Temp/TryAll/All In Tour.exe" -logFile "$(pwd -W)/Temp/Shots/speed_$1.log" -screen-fullscreen 1 -screen-width 1920 -screen-height 1080 -tour solo "$2" "$3" "$(pwd -W)/Temp/Shots"; grep -aE "TOUR (passed|wrong|STOPPED)|Auto quality|shadow atlas" "Temp/Shots/speed_$1.log" | cut -c1-300; }

## 0. Before

    node AgentScripts/fixes.js Drafts/Round7/speed/EXETOUR.md really   # ExeTour, not my file: says level, scale and seconds of dark
    bash AgentScripts/go.sh && bash AgentScripts/exe.sh build release
    QUALITY=2 go before_high Home 20
    cp Temp/Shots/exe_Hall.png Temp/Shots/hall_before.png

This gives fps, worst frame and "there after" (from the order to go until the eyes open) per scene. If High is above 60 fps everywhere, Auto will never do anything on this computer.

## 1. Shadows of the hall

    node AgentScripts/fixes.js Drafts/Round7/speed/FIXES.md really
    cp Drafts/Round7/speed/AgentScripts/*.cs AgentScripts/
    cp Drafts/Round7/speed/Assets/Scripts/AutoQuality.cs Assets/Scripts/
    bash AgentScripts/go.sh
    unity command --project-path . script run --file AgentScripts/AutoLevel.cs --entry AutoLevel.Make </dev/null
    unity command --project-path . script run --file AgentScripts/HallShadows.cs --entry HallShadows.Make --timeout 200 </dev/null
    bash AgentScripts/exe.sh build release
    QUALITY=2 go after_high Home 20

AutoLevel must run before the build: without it the last level is High, and Auto would then scale High without FSR.
HallShadows changes the saved scenes Hall and Hunt, so the hall need not be built again; a later build of the hall does the same by itself.

- Good when: the line about the shadow atlas "by 4 to make 20" is gone, `exe_Hall.png` has sharper shadows than `hall_before.png`, and Hall loses less fps than you want to pay. It draws three times as many shadow pixels.
- Too expensive: only the chandelier at 512, the rest at 256 (`light.name == "Chandelier light"` for Medium).
- Cause: chandelier, cloak and clock lamps shine all around (6 maps each) and there are 2 moons: 20 maps. Each asks 1024 (the standard of URP), 20 do not fit in 2048, so URP divides all by 4: 256.
- The castle has at most two lamps with shadows (CastleLamps), so at most 12 maps, by 2: 512. That line may stay and is no problem. The log of the players holds the line only once, so that "20" also came from the castle is not proven. When the castle is built again its clock lamp goes from 512 to 256.

## 2. Auto

    go auto Home 60
    QUALITY=1 go medium Castle 20

- Good when: scenes that were below 60 fps in `before_high` come close to 60, and each scene has only a few "Auto quality" lines, not up and down.
- Look at `exe_Castle.png` of High and Auto side by side: FSR sharpens a little, also at full size. Too sharp: in Auto_RPAsset "Override FSR Sharpness" on, and lower.
- By hand: walk in the hall for two minutes on Auto and look for a blink at each step (TAA starts again when the size changes).
- "now at 1.00" right after "now at 0.90": smaller did not help, the processor is the slow one there. Then Auto cannot help and draw calls are the next thing to look at.

Who already chose a quality keeps it. This computer has High saved, so choose Auto once in the settings. In the Editor Auto does nothing, but the standard there becomes Auto (full size) too, unless something is saved.

## 3. First time that a sound plays

All 542 short sounds have preload off and load in background off, so each is unpacked on the main thread when it plays for the first time.

    unity command --project-path . script run --file AgentScripts/SoundCost.cs --entry SoundCost.Measure --timeout 200 </dev/null

- Nothing above 4 ms: change nothing.
- Otherwise, only for Assets/Sounds (144 sounds, about 70 MB unpacked), they come with the scene while it is dark:

      unity command --project-path . script run --file AgentScripts/SoundCost.cs --entry SoundCost.Preload --timeout 580 </dev/null

  then build and `QUALITY=2 go preload Home 20`: "there after" may not grow more than you accept, and memory grows by at most about 70 MB.
- The 398 voices are loaded by name when somebody speaks, so Preload does not help them. If Measure shows them above 4 ms tell me; that needs a change in Voice.cs.

## 4. Shaders at first sight (no change made)

No warm-up of shaders is set (GraphicsSettings: no collection, no preloaded shaders). Whether that costs anything: compare "worst frame" per scene of the very first run on a computer that never had the game with the second run there. Large only the first time: then record a GraphicsStateCollection and warm it up in the menu. A rebuild on this computer proves nothing, because the driver keeps its shaders.

## 5. Passages (no change made)

Scenes already load in the background; putting them in place happens on the main thread, in the dark. A passage lasts at least 0.45 s shutting, and the opening takes 1.5 s more, by design. "there after" of step 0 shows whether loading adds much.

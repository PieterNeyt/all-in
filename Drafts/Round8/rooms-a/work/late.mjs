import {edit} from './e.mjs';
edit('Assets/Scripts/LibraryGame.cs',[
[`Fails => State.Wrong;`,`Fails => State.Wrong + State.Mistakes + State.Held;`],
[`return "It is stuck. Somebody stronger";`,`return Prompts.Other(Me == Thin ? "Stuck. Only the big one gets it out" : "Only the tall one can reach this");`],
[`        if (IsUpstairs && !IsDone) Climbed(delta);`,`        if (!IsUpstairs || IsDone) return;
        // One explains, the other one has to hear it.
        if (State.IsLit && !IsAlone) RoomTalk.Work();
        Climbed(delta);`],
]);
edit('Assets/Scripts/GalleryGame.cs',[
[`Fails => State.Caught;`,`Fails => State.Caught + State.Wrong;`],
[`"Take it off the wall" : "Too heavy for you";`,`"Take it off the wall" : Prompts.Other("Only the big one can lift this");`],
[`        if (PromptOf(handle) == "") return;`,`        string prompt = PromptOf(handle);
        if (prompt == "" || handle >= Carpet && Prompts.IsRefusal(prompt)) return;`],
]);
edit('Assets/Scripts/ClockGame.cs',[[`return "Stuck. A small clock still runs";`,`return Prompts.No("Stuck. A small clock on the wall still runs");`]]);

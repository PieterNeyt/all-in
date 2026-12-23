import {edit} from './e.mjs';
edit('Assets/Scripts/GalleryGame.cs',[
[`State.Hung > 1 + i / 2`,`State.Hung > 1 + i`],
[`The two empty chairs at the supper are taken, one for every photo after the first.`,`The empty chair at each supper is taken after the second and the third photo.`],
[`        wasPosed = State.IsPosed;
    }`,`        wasPosed = State.IsPosed;
        Reserved.SetActive(!IsDone);
        Plate.SetActive(IsDone);
    }`],
[`RoomTalk.Tell("carried");
        Reserved.SetActive(!IsDone);
        Plate.SetActive(IsDone);
`,`RoomTalk.Tell("carried");
`],
[`            Vector3 goes = sitterRests[Low[i]] + sitter.localRotation * Vector3.forward * off;`,`            // After enough wrong ones it cannot keep still.
            if (Low[i] == State.Target && off == 0f && State.Hung == GalleryRules.Portrait && State.Wrong >= GalleryRules.Patience && Mathf.Repeat(Time.time, 4f) < 0.5f) off = 0.03f * Mathf.Abs(Mathf.Sin(Time.time * 25f));
            Vector3 goes = sitterRests[Low[i]] + sitter.localRotation * Vector3.forward * off;`],
]);

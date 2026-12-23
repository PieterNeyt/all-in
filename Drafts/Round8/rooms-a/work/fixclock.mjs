import {edit} from './e.mjs';
edit('Assets/Scripts/ClockGame.cs',[
[`        earFor = 4f;
        for (int i = 0; i < 3; i++) Sound("Heartbeat", Stage.Me.Eye.position + Stage.Me.Eye.forward * 0.6f, 0.9f, 0.8f).PlayDelayed(i * 1.1f);
`,`        earFor = 4f;
        Beat();
`],
[`    protected override void Judge(ClockAsk ask, int body)`,`    void Beat() => Sound("Heartbeat", Stage.Me.Eye.position + Stage.Me.Eye.forward * 0.6f, 0.9f, 0.8f);

    protected override void Judge(ClockAsk ask, int body)`],
[`        earFor -= delta;`,`        float before = earFor;
        earFor -= delta;
        if (earFor > 0f && Mathf.FloorToInt(earFor) < Mathf.FloorToInt(before)) Beat();`],
]);

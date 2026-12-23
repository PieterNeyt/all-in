// The game ends for now at the door of the dining hall, with TO BE CONTINUED. (Dinner.TellFrom)
const fs = require('fs'), p = 'Assets/Scripts/Dinner.cs';
let t = fs.readFileSync(p, 'utf8'); const crlf = t.includes('\r\n'); t = t.replace(/\r\n/g, '\n');
const put = (a, b) => { if (t.split(a).length !== 2) throw 'MISS ' + a.slice(0, 50); t = t.replace(a, () => b); };
put('            yield return Play((DinnerStep)step);\n\n', '            yield return Play((DinnerStep)step);\n            // The night is not ready for guests yet: until then it stops at the door.\n            if (step == (int)DinnerStep.Reward) yield return Stop();\n');
put('    IEnumerator Play(DinnerStep step) => step switch\n', `    IEnumerator Stop()
    {
        for (float t = 0f; !IsAnybodyIn(Entrance) && !IsAnybodyIn(Arched); t += Time.deltaTime)
        {
            if (t > 20f)
            {
                t = 0f;
                Table.Hint("The key fits the door you came through", 5f);
            }
            yield return null;
        }
        Table.Change(s => s.IsContinued = true);
        while (true) yield return null;
    }

    IEnumerator Play(DinnerStep step) => step switch
`);
fs.writeFileSync(p, crlf ? t.replace(/\n/g, '\r\n') : t);

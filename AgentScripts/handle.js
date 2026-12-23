const fs = require('fs');
const edit = (p, pairs) => { let t = fs.readFileSync(p, 'utf8'); const crlf = t.includes('\r\n'); t = t.replace(/\r\n/g, '\n'); for (const [a, b] of pairs) { if (t.split(a).length !== 2) throw p + ' : ' + a.slice(0, 60); t = t.replace(a, () => b); } fs.writeFileSync(p, crlf ? t.replace(/\n/g, '\r\n') : t); };
const body = `public class Handle : MonoBehaviour, IUsable
{
    public Component Owner;
    public int Number;

    public string Prompt => ((IHandled)Owner).PromptOf(Number);

    public void Use(Player player) => ((IHandled)Owner).Use(Number);
}
`;
edit('Assets/Scripts/RoomGame.cs', [[body + '\n', '']]);
fs.writeFileSync('Assets/Scripts/Handle.cs', 'using UnityEngine;\n\n// In a file of its own name: the built game crashes on a scene with a component that has none.\n' + body);
edit('Assets/Scripts/Dinner.cs', [['            yield return Play((DinnerStep)step);\n\n', '            yield return Play((DinnerStep)step);\n            // The night is not ready for guests yet: until then it stops at the door.\n            if (step == (int)DinnerStep.Reward) yield return Stop();\n']]);

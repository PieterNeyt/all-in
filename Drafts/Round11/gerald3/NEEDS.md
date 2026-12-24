# gerald3: needs
## In this order
1. `gerald3` behind the last part in parts.txt. It takes over `Assets/Resources/Parts/gerald.json` from gerald2.
2. Voices: `VoiceSound.MakeNew()`. It makes 212 new ones, all `gerald.*` in LINES.md except the twelve that were there: greet.1, idle.1 3 4 6 7, buy.1 2 3, sell.1 2 3. Without a voice he moves his mouth in silence. Never babble them with anything but this code.
3. `GeraldSetup.Add` again, so the scene of the night: there is a new solid "Face to poke". No model changes.

The voices are about 133 MB of wav in LFS (calculated: 48 kHz stereo, like the others). If that is too much, take whole lines out of `Check/lines.txt` and run `node Drafts/Round11/gerald3/Check/make.js`.

## Clashes with a part that is not in parts.txt yet
`balance` changes the line in Shop.Judge where is paid. Put balance BEFORE gerald3, and in gerald3/FIXES.md change that one block:
- OLD becomes `if (IsSold(ware) || IsWaiting(ware) || !Night.Now.Pay(PriceOf(ware.Good))) return;`
- in NEW, `Night.Now.Pay(Goods.Of(ware.Good).Coins)` becomes `Night.Now.Pay(PriceOf(ware.Good))`.
`lag` changes Shop too: it fits when it comes BEFORE gerald3, not after. `frame`, `voice` and `finale` were read and not tried together with this.
`fun` touches other lines of NightWords. It shows who was caught for 7 s; Gerald starts about it after 6 s.

## What was found in the code
- 5 idle, 3 buy and 3 sell lines, each drawn blindly: one in five (idle) or one in three (buy, sell) was the same as the last one.
- What he bought or sold, who was caught and an empty basket made no difference. Without enough coins, nothing at all happened.
- Whatever he had to say while he was startled was lost, and when he fell silent the words on the screen went on.
- He never stops anybody from playing, and no prompt goes away: it stands above the subtitle (Hud.ShowPrompt). Only the lessons in the corner wait.

## How it works now
- An occasion is a trigger in gerald.json: `sell.<Good>`, `buy.<Good>`, `caught.<Speaker>`. He takes from the half he has not said for the longest time; what he said and how far his story is are kept with the game.
- At most two pieces of story an evening, only while the door is shut after a night, always in the same order. A piece that is cut off he tells again.
- He never talks over himself, and small talk waits until the friends are quiet. The same kind of remark waits 5 s.

## CHOICES
- A very good evening: 20 coins and 25 a player. Taken from the simulation of balance, not from people who play.
- His face has only the word "Gerald" under the dot, without a key, so that it does not take the prompt from the goods below it.
- Nothing he says names the front door, or what the dynamite is for.
- His story is filled in here, from the film, his model and one another. The team has not seen it.

## NOT proven
- Compiled and simulated only (`Check/Talk.cs`, 400 games). Not seen in Unity: the gestures, whether the face can be clicked between the bars, the voices.
- Nothing was tried with two computers.

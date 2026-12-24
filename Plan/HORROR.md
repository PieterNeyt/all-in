# HORROR: the new heart of the game (24-12)

The user, literally: "en meer horror we willen ook meer naar horror gaan en ook die ai spelers meer verwerken nu zie je die enkel maar jah, het is een horror escaperoom horror aspect is te weinig in voorgekomen ook de escaperoom kaartjes aan de juiste stoel zetten? aight goeie HORROR escaperoom. doe met monsters en enge geluiden en echte consequenties etc doe mimics pure zware psychologische horror"

Still valid: nothing past the dining hall. No puzzles before dinner (Plan/FEEDBACK-24-12.md), about 2.5 minutes of walking. No gambling, no lost body parts, no AI voices, own models, own sounds, game text English and short, nobody excluded, one text at a time, 120 fps. The host stays polite and dry; the fear is no longer a joke.

## What is going on
Nineteen chairs. Fifteen guests never left. They sat so long that they forgot who they were. They have no face of their own any more, so they borrow one: they are **the Stayed**. In candle light they sit still. In the dark, or when nobody looks, they do not. Tonight one of them has got up, to have somebody's place: **the Copy**. It wants a chair with a name. Whoever it replaces takes its empty chair for good.

## The one truth
**The chain.** What hangs on your chain is your friend. Everything else that looks like your friend may be the Copy. Never explained in text; they find out.

## Tells of a Copy (always the same, so that they can be learned; never listed on the screen)
1. No reflection: a silver lid or mirror shows the chair or room without it.
2. It never blinks, and breathes in only.
3. It does what you did, a moment later (steps, turning the head, crouching).
4. It says something you heard before tonight, in the same words.
A Copy never has all tells visible at once; the reflection always works.

## Before dinner (scene Hall and Castle)
- First half minute quite ordinary. Then slowly wrong. At most one great fright, three or four clear sightings of host or Copy together.
- Barnaby (bro) and Pip (tourist) are really there now: they walk along for a while, look, are afraid, hide behind you, are found in a room, go missing. They are only heard when they are there (feedback) or when it is meant to frighten.
- **The knock**: once, a friend begs behind a shut door to be let in, while the same friend stands behind you (or was seen elsewhere). Open, or leave it. Both choices have a consequence.
- **The other one**: at the far end of a corridor your partner stands and waves. Your partner is on your chain.
- **The late step**: your steps have an echo that stops one step too late.
- **Your own words**: with voice chat on, a short piece of what one of you said earlier comes softly from an empty room. Kept in memory of that evening only, never on disk, never sent anywhere beyond the two of you, can be switched off, told once in the settings and before the first use of the microphone.
- Late for dinner: somebody already sits in your chair.

## The dinner: THE HEADCOUNT (replaces cards at chairs completely)
After the toast the host leaves laughing and slams the door. The candles die. When they burn again, all chairs are taken: fifteen Stayed with napkins over their faces, heads down. And one friend too many: two Barnabys or two Pips, both begging you to believe them. Host, through the door: "Nineteen chairs. I count twenty. One of you is not staying."
1. **Look.** The silver lids are mirrors. Under most lids lies something of a guest who stayed; under one, something breathes. Taking a lid from under the hands of a Stayed makes noise. Noise turns heads. They move when nobody looks and when candles go out: one of you watches, the other works, and you change when you like (alone: the computer watches). Candles burn down: a clock that you see and need no numbers for.
2. **Doubt.** Hold a lid before both friends. The Copy avoids it, talks, says the other one is wrong. The real one knows something from tonight that only you did together (from what really happened in the walk), the Copy only repeats.
3. **Choose.** Push a silver lid down before one of the two: "Served." Right: the Copy unfolds. Wrong: the real friend is pulled under the table, does not come back this evening, and the Copy smiles with a real mouth; you go on with one friend less, and it hunts anyway.
4. **Run.** The Copy hunts in the hall: over the table, under the table, along the walls, slower in light, and it knows how your friend walks. The key hangs around its neck or lies on the empty chair it left. Hide under the table, hold your breath, put candles out or light them, pull the chandelier down on it. Open the door together.
5. **Caught.** Whoever is caught is sat down: a chair, a napkin over the face, a view of cloth and breathing. The other can free them, with noise. Hands come closer meanwhile. Both sat down: "Breakfast will be served." The dinner begins again, but one of the fifteen now wears your face, and one candle burns less. Third time the room helps more. Never endless, never an empty screen longer than 4 seconds.
6. Out: the threshold, then the page of the secret notes, TO BE CONTINUED. Who is missing is shown by an empty chair and a coat that stays on its hook. What was lost stays lost for this evening.

## Real consequences
Kept in one shared state for the evening, `Fate` (class, serialised, over the network by whoever decides, survives scene changes):
`Copied` who the Copy is (0 Barnaby, 1 Pip) · `KnockOpened` · `Lost[2]` friend gone · `SatDown[2]` how often a player was caught · `LateChair` · `Tries` · `CandlesLess` · `Shared[]` ids of moments the friends really lived with you.
Opening to the Copy: it has been among you and knows more, talks better. Leaving the real friend: that friend sits at the table but trusts you less (sits still, does not help). Nothing makes the evening impossible.

## Means of fear, in this order
Silence, waiting, a known thing that is slightly wrong, doubt about your partner, being seen, being followed, being held. Loud frights: at most two in the whole evening. No fast flashing (photosensitive), always a way to switch heavy effects down (setting "Gentle" exists or is made).

## Who makes what
- `stayed` : the figures: the Stayed (cheap, 15 at once), the Copy of Barnaby and Pip and of the two players (seen from afar), its unfolded form, their poses and movement (procedural like Gait/HostPoses).
- `headcount` : rules and play of the dinner, owner of Fate.cs, being caught, freeing, hunting, computer partner there, alone and with two.
- `stalk` : hall and castle: friends that take part, the knock, the other one, the late step, being late.
- `dread` : all sound and the picture of fear: synthesised sounds, breathing, own words, silence, music, unease on the screen.

## Hard rule (user, literally: "en die lampen schoonvegen is het domste idee da ik ooit heb gehoord van escaperoom het moet hoorror zijn echt visuele psychologische horror")
No chores. No wiping boards, no signs, no cards at chairs, no matching of symbols, no codes. Remove those completely. Every single action in the dining hall has to be frightening in itself: something you do not want to do, while you see something you do not want to see. Test for each action: would somebody hold their breath, look away or shout at their friend? If not, it goes out.
VISUAL first: what you see tells it, not a text and not only a sound. A face that is right except for one thing. A napkin that is breathed in. A row of guests that all look the other way, except one. In the mirror there is one less than in the room. A shadow that does not do what the body does. Your friend at the far end while your friend is on your chain. Fifteen heads that have turned since you last looked, without a sound. Long, still, readable pictures; dark, but the thing itself in just enough light. No gore for its own sake.

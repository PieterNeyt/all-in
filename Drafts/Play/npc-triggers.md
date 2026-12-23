# Triggers of the friends (Npc.cs)

For lines whose id starts with `npc.`. `trigger` is one of the names below; `speaker` is Bro or Tourist. A line is never said twice in a game, so more lines per trigger is better than more variants (a variant counts as a line of its own). `x` is one of the things listed at the bottom; a line for only `look` or `ahead` fits every thing. `scene` may be empty (fits everywhere) or a room name; a line for the room they are in goes first.

| Trigger | When | Wanted lines (Bro / Tourist) |
|---|---|---|
| `look.x` | walked up to a thing and looks at it; the tourist has just photographed it with flash, the bro poses for it, winks at it or flexes | 2 / 2 per thing |
| `scared.x` | the bro got frightened by the thing he was showing off to (armour, mirror, portrait) and jumped back | 3 / 0 |
| `play.squats` | the bro finished a set of squats out of boredom | 3 / 0 |
| `play.lift` | the bro tested whether something is heavy, and it did not move | 3 / 0 |
| `play.pictures` | the tourist looks through the pictures already taken | 0 / 3 |
| `idle` | nothing happened for a long while | 3 / 3 |
| `reply` | short answer to whatever the other friend just said, 1 to 5 words | 5 / 5 |
| `after.<id>` | answer to exactly the line with that id by the other friend; goes before `reply` | as you like |
| `room.enter` | comes into a room for the first time; use `scene` for a line about one room | 1 per room / 1 per room |
| `corridor.enter` | comes into a corridor for the first time | 2 / 2 |
| `sound.knock` | a knock, scrape or footsteps somewhere near | 2 / 2 |
| `sound.bang` | a loud bang or a door that falls shut | 2 / 2 |
| `sound.scream` | a scream | 1 / 1 |
| `sound.clock` | the great clock has just struck | 2 / 2 |
| `sound.stone` | rooms are moving: stone drags, the floor trembles | 2 / 2 |
| `host.near` | the host stands too close; said after stepping back | 2 / 2 |
| `host.gone` | the host was here a moment ago and is not any more | 1 / 1 |
| `player.bump` | the player walks into them | 2 / 2 |
| `player.stare` | the player looks them in the face for seconds | 2 / 2 |
| `follow.lost` | they were left behind and are catching up | 2 / 2 |
| `mistake.back` | walked on in the wrong direction, noticed it and comes back | 2 / 2 |
| `sit.down` | sits down somewhere | 1 / 1 |
| `tug` | the players tug the chain within 8 m, in the same room | 3 / 3 |
| `ahead.x` | HORROR, very rare: the player is walking towards a thing but has not touched it yet. The friend already says something about it, flat, as if it had already happened ("It was locked.") | 1 / 1 per thing |
| `wall.after` | HORROR, very rare: stared at a wall for exactly 3 seconds and goes on as if nothing happened. Something perfectly normal | 2 / 2 |

Things (`x`): `portrait`, `armour`, `mirror`, `clock`, `chair`, `book`, `food`, `bed`, `bath`, `window`, `door`, `carpet`, `heavy` (chest, barrel, cupboard), `candle`, `statue`.

# What works for a trailer in this genre
Measured with ffmpeg on the films themselves, 24-12-2026. "Inference" is what I make of it.

## Films
| Film | Length | What it does |
|---|---|---|
| Lethal Company | 52.3 s, 18 cuts | a few short cards, title at about 46 s, monsters hardly seen, muzak and then low hits 3.4 s apart, silence before the title. -21.1 LUFS, range 17 |
| R.E.P.O. (release) | 64.4 s | friends and loot first, monsters in glimpses in the last third, title about 58 s and one joke after it. -10.5 LUFS |
| Content Warning | 69.2 s, 13 cuts | the first 20 s are one shot, title about 64 s. -16.9 LUFS |
| Chained Together, PEAK | 90 and 91 s | longer, one idea |
| R.E.P.O. monster update, Phasmophobia announcement | 121 and 222 s | for people who know the game already |

## Rules of Steam (partner.steamgames.com/doc/store/trailer)
Up to 1920x1080, 30 or 60 pictures a second, 5000 kbit/s or more, mp4 with H.264 and AAC, 16:9. The first trailer is mainly the game itself. Many watch without sound. Steam makes a short film of six moments of one second. Less than 10 s to win somebody.

## Advice of trailer makers
- No logos first, the best not after 30 s, highs and lows (gamedeveloper.com, "worst trailer mistakes").
- Game first, 90 s or shorter, attention drops after 5 s, more cutting is not better (Derek Lieu, 2023).

## Music
Lethal Company: drones and lo-fi muzak by its own maker (a2zsoundtrack.com). In all of them voices of friends carry more than music. A hole before the title in most.

## What this film takes from it (inference)
- 52 s: as Lethal Company, the shortest of them. Our old one was 90 s with 43 shots; this has 23, of which 17 pictures.
- Second 0 is already a joke with danger in it; no logo. Readable without sound: every joke is in the picture.
- Him: eyes in the back at 0 s, whole at 36 s for 1.5 s, never close with an open mouth. The scare of the game is not given away.
- Laugh, fear, laugh, fear; silence before the name; one joke after it.
- No line about a shop: there is no page yet.

## What was wrong with the old one, with picture numbers
| Seen | Pictures | Cause | Now |
|---|---|---|---|
| another picture flashes in | 687-689, 807-809 | pieces of the opening film ran over a cut of that film | no pieces of other films; check: no jump inside a shot |
| text not there, or half | 150-167, 810, 1500, 2550 | letters were written one by one, the whole text stood 0.3 to 0.7 s | whole at once; check: 0.7 s and 0.25 s a word |
| text over an edge or a chest | red stamp, words of 40 px | nothing measured it | cards.html stops outside the safe area; check measures the film |
| words missing | seen in the animatic of this film | ffmpeg starts its filters again when two shots mark their colour points differently ("center" for cards, "left" for shots) and then loses the words. The old files have the same difference | all "left"; check: every line has to be found |
| heads cut off | 1290, 2045-2069, 2460-2549 | camera moved in while people walked | the heads are measured in every shot |
| black at cuts | 276-299, 2142-2159, 4745-4769, 5367-5399 | lamps went out before the cut | check: black only where plan.mjs says so |
| first pictures doubled | 0-1 | B-frames: the picture started 0.033 s late | -bf 0; check: starts at 0 |
| too fast to see | shots 31-35 | 0.5 s each | shortest is 1.0 s |

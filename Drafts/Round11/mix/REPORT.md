# Mix of the night
**Measured and calculated, not heard.** The wav files went through the real `Head`, `Echo` and `Limiter` of the game outside Unity (`bash Drafts/Round11/mix/Check/run.sh`, cases in `Check/cases.txt`). Volume, distance and walls are worked out by hand from the code.

Assumed: game volume 100%, headphones setting on, Unity makes a stereo sound mono as (left + right) / 2 (if not, all placed sounds shift up to 3 dB together against music and scream), a friend with an ordinary microphone, Vorbis not counted. Walls are simplified: a shut door counts as 1 to 1.1 "behind", the far room is 60 m with three shut doors.

Loudness is LUFS over the loudest 0.4 s; the beds are averages. Short clicks (steps) sound a bit clearer than their number. Empty "after" means unchanged.

## Answers
- **Is the scare the loudest?** Yes, before and after. It was too loud: -1.7, 15 above a friend's voice, and 1.9 dB over the top when a friend shouts at the same time (it clipped). Now -6.2: 10 above a friend at 2 m, 5 above the bang of the door, 9 above your own horn, no clipping in that sum (-0.5 dB). The loudest single things after it are the bang and the friends' scream. How many decibels reach the ear depends on the volume of the player, so "not painful" is only relative.
- **Sudden, after silence?** The scream is at half its height within 0.5 ms. Of the 0.85 s before it, music and air need 0.25 s to go, so about 0.6 s is quiet; the echo of the hall and friends' voices go on.
- **Friends' scream at -24?** Right for the far end (-23.4), now -19.8, about 16 above the air. But in the same room and through an open door it was -5 and clipped (peak +1): now about -10.
- **Do you hear him coming?** Before: early in the night no, his step at 8 m (-44) was 11 under music and air together (-32). Now -34 against -36, just above; at 15 m (-38) just below. Halfway the night -29 at 8 m, at the end -24. His hunting growl was -35 to -30 at 8 m, now -25 to -22.
- **From which side?** The breath, horns and porcelain: yes. His heavy step: hardly, see NEEDS 1. With headphones the time difference is still there.
- **Friends' voices?** -17 at 2 m, -21 at 7 m, -26 at 12 m: above steps, breath and loot. Behind a shut door at 8 m -37, about as loud as the air; music and air go down while somebody talks. His step at the end of the night stays 3 to 5 under a friend at the same distance.
- **Silence between?** No, music and air always run. Softer now, and see NEEDS.
- **The clock outside the hall** was -38, under the air, although it is the only clock: now -28.
- **Missing files:** none for any name that is written in a call. **Made but not used in the night:** `Body dragged` and the sounds of the old parts. `Saw` and `Press comes down` are named nowhere.

## Table
| what | loudest 0.4 s | peak dB | right ear over left, first 22 ms | after: loudest | peak |
|---|---|---|---|---|---|
| bed: Music calm in the hall | -34.9 | -22.3 | 0.7 | -39.6 | -27.0 |
| bed: Hall air | -35.7 | -15.8 | 0.1 | -38.8 | -18.9 |
| bed: Room library | -37.2 | -19.2 | -5.7 | -40.3 | -22.3 |
| bed: Corridor draught | -34.0 | -19.3 | -3.6 | -37.1 | -22.4 |
| bed: Room dining hall | -35.0 | -15.6 | -2.3 | -38.1 | -18.7 |
| hall clock tick 8 m | -41.4 | -23.9 | 4.5 | | |
| own step stone walk | -36.3 | -14.7 | 0.0 | | |
| own step stone run | -31.9 | -10.3 | 0.0 | | |
| own step wood walk | -34.5 | -18.3 | 0.0 | | |
| own step crouched | -40.5 | -24.3 | 0.0 | | |
| friend step walk 5 m | -41.2 | -24.8 | 0.5 | -37.7 | -21.3 |
| door creak 1.5 m | -29.3 | -14.7 | 0.1 | -29.3 | -14.7 |
| door shuts 1.5 m | -19.2 | -6.6 | 0.1 | -19.2 | -6.6 |
| door creak 10 m | -40.9 | -25.1 | 3.7 | -34.9 | -19.0 |
| door shuts 10 m | -31.3 | -19.5 | 2.3 | -25.3 | -13.5 |
| loot picked up | -40.4 | -29.6 | 0.1 | -36.0 | -25.2 |
| loot put down | -50.9 | -31.8 | 0.0 | -43.0 | -23.9 |
| loot falls clang | -27.5 | -12.9 | 0.0 | -24.4 | -9.8 |
| loot falls thud | -26.8 | -10.8 | 0.0 | -23.7 | -7.7 |
| porcelain breaks | -33.4 | -18.1 | 0.0 | -30.3 | -15.0 |
| porcelain breaks 8 m | -41.5 | -24.3 | 9.3 | -32.4 | -15.2 |
| cutlery falls | -35.8 | -20.5 | 0.0 | -32.7 | -17.4 |
| chair falls 3 m | -26.5 | -10.1 | 1.0 | | |
| coins of Gerald 2 m | -26.5 | -16.5 | 0.0 | | |
| own horn | -9.8 | -1.5 | -0.0 | -15.0 | -6.7 |
| music box carried | -30.1 | -23.2 | 0.0 | | |
| clock strike hall 8 m | -23.5 | -11.8 | 0.0 | | |
| clock strike hall 20 m | -24.5 | -13.4 | 0.0 | | |
| clock strike elsewhere | -37.7 | -25.0 | 0.0 | -28.2 | -15.5 |
| host step d0 3 m | -36.1 | -19.1 | 1.0 | -30.6 | -13.7 |
| host step d0 8 m | -43.7 | -27.6 | 1.0 | -33.8 | -17.7 |
| host step d0 15 m | -48.3 | -33.1 | 1.0 | -38.4 | -23.2 |
| demon step d0.5 3 m | -32.1 | -16.0 | 0.2 | -26.5 | -10.4 |
| demon step d0.5 8 m | -39.4 | -24.6 | 0.2 | -29.4 | -14.5 |
| demon step d0.5 15 m | -43.9 | -29.5 | 0.2 | -33.9 | -19.4 |
| demon step d1 3 m | -25.0 | -8.9 | 0.2 | -21.5 | -5.4 |
| demon step d1 8 m | -32.3 | -17.4 | 0.2 | -24.3 | -9.5 |
| demon step d1 15 m | -36.8 | -22.4 | 0.2 | -28.8 | -14.4 |
| demon step d1 8 m shut door | -40.2 | -25.6 | 0.2 | -32.2 | -17.7 |
| horns come through 8 m | -30.4 | -16.1 | 3.5 | -22.5 | -8.1 |
| growl hunt d0 8 m | -35.3 | -22.0 | 0.8 | -25.3 | -11.9 |
| growl hunt d1 8 m | -30.1 | -16.8 | 0.8 | -22.2 | -8.8 |
| breath d0 3 m | -29.7 | -19.6 | 4.2 | | |
| breath d1 3 m | -20.5 | -10.5 | 4.2 | -23.6 | -13.6 |
| drag: step d0.5 1 m | -29.2 | -12.9 | 0.0 | -27.1 | -10.8 |
| drag: breath d0.5 1.5 m | -21.4 | -12.4 | 0.1 | -23.4 | -14.5 |
| scream victim | -1.7 | -1.2 | 0.0 | -6.2 | -5.7 |
| fewer: growl victim | -17.1 | -3.3 | -0.0 | | |
| scream friend same room 5 m | -5.0 | 1.0 | 0.0 | -10.7 | -4.7 |
| scream friend next room open | -5.4 | 1.2 | 0.0 | -10.2 | -3.7 |
| scream friend next room shut | -19.4 | -10.0 | 0.0 | -17.7 | -8.3 |
| scream friend far 60 m 3 shut | -23.4 | -13.9 | 0.0 | -19.8 | -10.4 |
| door banging 1.2 m | -29.4 | -15.2 | 0.3 | | |
| breath behind | -33.6 | -24.9 | 0.0 | | |
| strain | -38.5 | -27.3 | -0.0 | -32.4 | -21.3 |
| great bang 6 m | -20.9 | -12.1 | 0.0 | -11.3 | -2.6 |
| friend voice 2 m | -16.5 | -6.1 | -0.0 | | |
| friend voice 7 m | -20.6 | -9.9 | -0.0 | | |
| friend voice 12 m | -25.9 | -15.1 | -0.0 | | |
| friend voice 8 m shut door | -37.4 | -26.3 | -0.0 | | |
| friend horn 8 m | -20.8 | -10.5 | -0.0 | -18.0 | -7.7 |

## How others do it
Two short searches (summaries read, not the whole pages) gave principles, no numbers for loudness or ducking and nothing technical on voice in Lethal Company or Phasmophobia. The numbers above are my own choice.
- Silence or taken-away room sound before a scare raises the tension: https://splice.com/blog/horror-video-games-sound-design/
- Near silence with single cues works better than complete silence: https://www.wayline.io/blog/silence-is-scary-sound-design-horror-games
- Map loudness against intensity; without differences it tires: https://gamedeveloper.com/audio/dynamics-of-narrative
- Voices that fade with distance and walls are what makes it work, by players: https://steamcommunity.com/app/1966720/discussions/0/4032473196483465464

# Store page, draft (24-12-2026)
Nothing is published. The name is a working title, see NAME.md. Everything below describes the plan of the night game; **take out what is not in the build on the day of the review**. Valve compares the page with the build.

## Short description
Plain text, a few hundred characters at most, no line breaks, no "out now" ([rules](https://partner.steamgames.com/doc/store/page/description)). This one is 220 characters.

> A co-op horror comedy for 1 to 4 bad guests. Loot a crooked castle, carry the skeleton home between you and be back in your room before twelve. The host is very polite. Until the clock strikes. Then he is something else.

Shorter, 104 characters:

> Rob a castle with your friends. Be back in bed before twelve. The host only stays polite until midnight.

## About this game
**You checked in. You are not allowed to check out.**

The door of your room is locked, the host smiles too widely, and a prisoner at your window buys anything you can carry. So you go out at night and you steal the furniture.

**Loot the castle.** Silver spoons fit in your pocket. The skeleton, the golden chair and the grandfather clock do not: you hug them, you cannot run, and you see half of where you are going.

**Be back before twelve.** A night takes five minutes. The great clock in the hall counts them. At first the host only walks around. Every minute he changes, and when the clock strikes he is a full demon and nearly impossible to outrun.

**He hears you.** You talk to each other by proximity voice: close by you are loud, far away you are gone. He listens too. Whisper, or tell your best joke from inside a cupboard and find out.

**Leave no friend behind.** Whoever he catches is dragged off by one ankle. Hit him with a broom or blow a horn before he is gone. Too late? Your friend is tied to a bed and somebody has to untie him.

**Sell it to Gerald.** He hangs outside your window, behind bars, and he pays. Buy a torch, a horn, a broom, or a way through the next locked door.

### Features
- 1 to 4 players online, or alone and very quiet
- Four guests with their own size, face and hiding places
- Six rooms that change places every night, from a gallery that looks back to a hall with far too many chairs
- One enemy who changes from a polite host into a demon, step by step
- Things that are heavy, awkward and worth it
- Proximity voice chat that he can hear
- Keyboard and mouse, or a gamepad; every key can be changed

## Check these claims before the page goes live
| Claim | State |
|---|---|
| "online" | Today only the same network or Tailscale. Needs a relay, see PLAN.md. Say "Online Co-op" only when it works. |
| He hears the voice | In the plan. Test with real microphones. |
| 1 to 4 players | Tests with four still run. |
| Rooms change places | In the plan and the code. Check in the build. |
| Rewards, dynamite, the great door | Left out on purpose: the team decided that the game never says that this is the goal. |

## Boxes to tick in Steamworks
Single-player, Online Co-op, LAN Co-op (it exists now), Partial Controller Support (only call it Full after the whole menu was tested with a gamepad). Not: Remote Play Together, Cloud, Achievements, Workshop: not built. Languages: English interface and subtitles. Full Audio: do not tick, the characters babble and speak no language.

## Tags
At least 5, up to 20; the first five must give the picture alone and the order counts ([rules](https://partner.steamgames.com/doc/store/tags)). Taken from what Lethal Company and R.E.P.O. carry.

1. Online Co-Op 2. Horror 3. Comedy 4. Co-op 5. First-Person 6. Multiplayer 7. Stealth 8. Funny 9. Survival Horror 10. Exploration 11. Dark Humor 12. Time Management 13. Atmospheric 14. Demons 15. PvE 16. Stylized 17. Gothic 18. Singleplayer 19. 3D 20. Indie

Do not use: Procedural Generation (rooms are made by hand and only change places), Roguelike, Gambling.

## Pictures and film
- At least 5 screenshots, 1920x1080, only real play, four of them fit for all ages ([rules](https://partner.steamgames.com/doc/store/assets/standard)). The animatic and the drawn pictures of KEYART.md may **not** be used as screenshots.
- Suggested: skeleton in the corridor; the library; Gerald at the window with prices; the clock at five to twelve; the demon in the gallery; chairs.
- Fourthplay pictures are too dark for a small screenshot. Take new ones after the light parts are in.

## Mature content
Valve requires that everything in the build is told, also what cannot be reached ([content survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)). The project still holds old story parts that are switched off: remove them from the build or describe them too. The exact questions are only visible after signing up, so the ticks below are an expectation.

**Expected ticks:** some violence and gore, general mature content. **Expected no:** nudity, sexual content, adults only, real money gambling.

**Text for the page:**

> The game is a horror comedy with sudden scares, loud screams and a demon with a distorted face. Player characters are grabbed, dragged away and tied to a bed. There are bones, dirt, dried blood and dark, narrow rooms. There are no graphic killings and no sexual content.

**Warning for the start of the game and under the description:** jumpscares, flickering light, sudden loud sound, being chased, being tied up, tight spaces, skeletons and blood stains, players you do not know can speak to you.
Still to check: the flicker of lamps and the scare against the usual limit of three flashes a second ([WCAG 2.3.1](https://www.w3.org/WAI/WCAG21/Understanding/three-flashes-or-below-threshold.html)). Offer a setting "fewer flashes" if it fails.

**Age:** the same survey makes ratings for several countries. Our guess is 12 or 16, not measured.

## AI disclosure
The rule, as Valve writes it: tell about AI that makes content "that ships with your game, and is consumed by players", with artwork, sound, narrative and localisation as examples. "Efficiency gains" are not what the section is about. There are two kinds, pre-generated and live-generated ([content survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), clarified in [January 2026](https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/)).

For us: models, sounds, music, pictures and texts are **pre-generated: yes**. Live-generated: **no**. Code alone may fall under efficiency, but our models and sounds come out of that code, so we tell it all. The text is shown on the page.

> All models, textures, sounds and music in this game are made by code, and that code was written with the help of AI tools. AI tools also helped with the texts in the game, the game code and the pictures on this page. We decided what to make, and we chose, changed and tested the result. No AI runs while you play: nothing is generated live, and the voices you hear are your friends. The characters do not use AI voices.

The team must confirm every sentence, the last four most of all. In June 2026 19.5% of the Next Fest demos carried such a text ([Engadget](https://engadget.com/2195840/around-a-fifth-of-steam-next-fest-demos-have-a-generative-ai-disclosure)). Some players avoid them; hiding it is worse, because Valve asks for the truth in the contract.

## System requirements: STILL TO MEASURE
Do not publish these. Only the first column is known, the rest is a starting point for the test.

| | Known | Guess to test: minimum | Guess to test: recommended |
|---|---|---|---|
| System | 64-bit Windows | Windows 10 | Windows 11 |
| Processor | | Core i5-6600 | Core i7-8700 |
| Memory | | 8 GB | 16 GB |
| Graphics | | GTX 970 | GTX 1070 |
| Disk | zip is 434 MB now | 2 GB | 2 GB |
| Network | needed for co-op | broadband | broadband |
| Sound | microphone for voice | | |

The guesses for processor and graphics are those of [R.E.P.O.](https://store.steampowered.com/app/3241660/REPO/), not of us. Measured on our own computer: 48 to 65 frames a second (CHANGES.md, 12.38). That is not comfortably fast, so a GTX 970 is far from certain.
How to measure: the same tour through all rooms on two old computers of friends, 1920x1080, lowest and middle quality. Minimum = 30 frames a second in the worst room at the lowest quality; recommended = 60 at middle.

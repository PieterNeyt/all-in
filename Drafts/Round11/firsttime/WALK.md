# The first evening of four friends, read from the code (nothing was played)
Numbers are those of FIXES.md. "See" = on the screen, "Think" = what a new player concludes, "Takes" = what it really takes.

## Menu and lobby
| Moment | See | Think | Takes | |
|---|---|---|---|---|
| First start | Page about the brightness, then the signpost | Clear | DONE | |
| Signpost | NEW NIGHT, WITH A FRIEND, HOW TO PLAY... | NEW NIGHT is the game | NEW NIGHT is alone, always as the Big One. Four people need WITH A FRIEND | open A |
| Opening | OPEN FOR THIS NETWORK; "opening with a code needs Unity Cloud" | A code will come | There is no code (cloudProjectId is empty), only an address. From four houses only with Tailscale on every computer | 16, open B |
| Friend | "with a code or an address", KNOCK | Asks for a code | Type the address of the host, KNOCK | 16 |
| Body | Four names, "you", "a friend" | Click a name | Works, but does nothing without a word once you or the friend are ready | 16 |
| Ready | READY for guests, the host sees "Waiting until everybody is ready", then START | Clear | | |

## The bedroom, first night
| Moment | See | Think | Takes | |
|---|---|---|---|---|
| Eyes open | "We have to get out of here. I don't trust that man.", W A S D Walk | To the door | E or left click | |
| Door | "Open", rattle, "Locked." | **Stuck.** Nothing says there is a key, or that it is here | Search six places (Open, Lift, Pull out), then "Take the key" | 1 |
| A friend finds it | The others hear a click | They go on searching | One key is for everybody | 1 |
| Gerald | "Bring me things", a price on every ware | What is a Spell for? | The use was nowhere | 6 |
| Talking | The hint for V came last in the list, after minutes | Silence | Hold V | 12 |

## The hall and the first night
| Moment | See | Think | Takes | |
|---|---|---|---|---|
| Door open | He stares, everybody stands in the hall | Good | E or Space of ANY player skips it for all | open C |
| Clock runs | "Night 1", 3.5 seconds | **No idea** that a clock runs, how long, or that you must be home | 5 minutes, strokes of the clock, home with the door SHUT | 3 |
| Where to go | "Boarded up", "It does not move" | | The two doors upstairs | open D |
| Locked rooms | "Sealed", "Welded shut", "Boarded up" | Something is needed, but what? With the tool in another slot: the same words | The tool in the hand, then E (seal) or hold E | 7 |
| Rug, portrait | "Open" | Open what? | One click | 10 |
| Slots | Three frames 1 2 3 at the bottom right, "G Lay it down" the first times | Clear | 1 2 3 or the wheel, G | |
| Large thing | "Take the golden chair" | Then no run, jump, slots or cupboard, without a word | G puts it down | 9, 14 |
| Pockets full | "Your pockets are full" | Clear, not what to do | G | open E |
| Hiding | "Hide", inside "E Come out" (with a tool in the hand it said "Blow"; solved in review-rooms) | Clear | Low places only the Big One, gaps only the Nerd: it said "Too low for you." | 8 |
| Hunted | He stops and turns to you, growls; near by he breathes faster. No sign on the screen, as it should be | Clear when he is seen. Behind a wall: only the growl | HOW TO PLAY now names the growl | 14 |
| Noise | Only in HOW TO PLAY | Running is free | Crouch: 1 m, walk 4 m, run 10 m | 12 |

## Caught
| Moment | See | Think | Takes | |
|---|---|---|---|---|
| Dragged | Scare, black, the floor | Good | A horn or a broom of a friend within the 8 seconds; only the horn says so now | 6 |
| In the bed | **Nothing at all.** No key works | The game hangs, or I am out | A friend holds E for 3 seconds | 4 |
| The friends | Nothing, when they were elsewhere | They do not know | Go home and untie | 4 |
| At the bed | "E hold: Untie" | Clear; letting go starts again | | |
| Alone | Caught is night over | | | 3 |

## Home, selling, the next night
| Moment | See | Think | Takes | |
|---|---|---|---|---|
| Back in the room | The door stays open, no word | **I am safe.** The clock goes on, and after midnight he reaches in | Shut the door yourself: "Close" | 3 |
| Shut, a friend outside | Nothing | Why does the night not end? | Selling already works, the money was hidden until the night was over | 3 |
| Night over | Only the number of coins | Did we make it? | Sell, buy, open the door | 3 |
| Basket, loot in another slot or empty hands | **No word at all** | It is decoration | The thing in the hand, door shut, E; or lay it in with G | 5 |
| Bought | The thing lies on the plank | Buying did not work? | A second click: "Take the torch" | open F |
| Tool in the hand | "E Light / Put them on / Blow / Hit" until used once, with nothing under the dot | Clear | | |
| Opening the door | "Open" | **Just looking.** The next 5 minutes begin for everybody at once | | 2 |
| Second and third night | "Night 2", rooms lie elsewhere | Clear with the new lines | | 3 |
| Somebody joins late | "You join them when the door is shut again" | The door was shut, still waiting | They wait for the end of the night | 11 |

## Pause and settings
- Alone the time stands still, but the card said "He does not pause." (15)
- HANDS and WALKING listed seven keys that do nothing in the nights: Focus, Tug the chain, Point, Suitcase, Guest book, Your note, Other body. Next page and Page before choose the slot on a gamepad. (13)
- Looked at and found gone from the nights: the dinner words on the red doors (that block is removed by CastleSetup.PrepareHall), the chain, the host's story, two players. The old lines in castle.json and notes.json are not called by any script in Scripts/Night.

## Open, for whoever owns it
- **A. Menu (MenuScene.cs, scene to be made again):** the board says WITH A FRIEND while it is for up to four; NEW NIGHT means a new game. Better WITH FRIENDS and NEW GAME; then also in Lobby.Doors and build/README-part.md.
- **B. Pieter:** link the project to Unity Cloud, or every player needs Tailscale. This is the first thing that can stop the evening.
- **C. NightStare / Night.Skip:** one click of anybody skips the stare for all, right after the click on the door. Only the host, or only after about 2 seconds.
- **D. Hall:** nothing leads to the two doors upstairs, and the nearest big doors are locked. A light above those doors is enough; not a text.
- **E. Bags.PromptFor:** "Your pockets are full" could be "Your pockets are full. Put something down". Choosing a slot with both arms full does nothing, without a word.
- **F. Shop / GeraldShop:** bought is not taken: the thing stays on the plank until a second click.
- **G. Bell on the desk:** "Ring" rings loudly, but the hunter does not hear it. Every new player will try it. Hunter.Noise would make it true.
- **H. Hunter:** friends elsewhere learn of a catch only when somebody lies tied, not in the 8 seconds when they could help.

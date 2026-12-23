# For agent 1 (pace)

## lines.json, by id
Remove (about what nobody sees, or without a trigger now): `npc.tourist.answer.5`, `npc.tourist.follow.lost.1`, `npc.tourist.follow.lost.2`, `npc.bro.idle.3`, `npc.tourist.answer.6`, `npc.bro.answer.7`, `npc.bro.wall.after.1`, `npc.bro.wall.after.2`, `npc.tourist.wall.after.1`, `npc.tourist.wall.after.2`

New text (no names; "He" with no host in sight was unclear):
- `npc.bro.answer.1`: He is holding it at you.
- `npc.bro.look.bed.1`: A bed like that, and I have to share it.
- `npc.bro.answer.6`: Next for what? Next for what?
- `npc.bro.reply.1`: No.
- `npc.bro.follow.lost.1`: Never leave me alone. With him. Never leave me.

Add, when a player stands at the door of the friends:
```
    {"id":"npc.bro.guard.1","speaker":"Bro","scene":"","trigger":"guard","text":"Full. One bed, two of us, and I sleep wide.","variants":[]},
    {"id":"npc.bro.guard.2","speaker":"Bro","scene":"","trigger":"guard","text":"Your room is that way. This one is taken.","variants":[]},
    {"id":"npc.bro.guard.3","speaker":"Bro","scene":"","trigger":"guard","text":"Nobody gets past me. Many have asked.","variants":[]},
```

## StorySetup.cs, AddStory: the bro stands right behind the leaf and fills the doorway
Old: `In(way.Friends, "Bro", V(2f, 0f, 0f), 180f)`
New: `In(way.Friends, "Bro", V(0.5f, 0f, -2.4f), 180f)`

The invisible wall for players is yours (`FriendsOnly` + `KeepOut`); this folder leans on it and adds no second one. One `GoInto` per friend, not every frame.

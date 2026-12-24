# Everything written on the screen: changes to existing files

On the live Assets with castle, reach, dining, portal, people and watch in. First copy the new files (see NEEDS.md). Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/words/FIXES.md`

## Assets/Resources/Parts/castle.json

OLD
```
    {"id":"castle.hour21.1","speaker":"Host","scene":"castle","trigger":"","text":"Nine. All that walking. It makes such a difference.","variants":[]},
```
NEW
```
    {"id":"castle.hour21.1","speaker":"Host","scene":"castle","trigger":"","text":"Nine. Do keep walking. It makes you tender.","variants":[]},
```

OLD
```
    {"id":"castle.hour21.3","speaker":"Host","scene":"castle","trigger":"","text":"Only the red doors stay where they are. They are heavy.","variants":[]},
    {"id":"castle.midnight.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. Follow the candles to the red doors. Do not let it get cold. Again.","variants":[]},
```
NEW
```
    {"id":"castle.hour21.3","speaker":"Host","scene":"castle","trigger":"","text":"Only the black doors stay put. They know what is behind them.","variants":[]},
    {"id":"castle.midnight.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. Follow the candles. Do not let it get cold. Again.","variants":[]},
```

OLD
```
    {"id":"castle.stain2.1","speaker":"Driver","scene":"castle","trigger":"","text":"Smells like gravy. Why does it smell like gravy?","variants":[]},
```
NEW
```
    {"id":"castle.stain2.1","speaker":"Driver","scene":"castle","trigger":"","text":"Smells like gravy. Worse: I am hungry.","variants":[]},
```

OLD
```
    {"id":"castle.discuss.1","speaker":"Host","scene":"castle","trigger":"","text":"Discuss it. I have all night. So does the night.","variants":[]},
    {"id":"castle.served.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. I know you are in here.","variants":[]},
```
NEW
```
    {"id":"castle.discuss.1","speaker":"Host","scene":"castle","trigger":"","text":"Do discuss it. The chain has heard worse.","variants":[]},
    {"id":"castle.served.1","speaker":"Host","scene":"castle","trigger":"","text":"Your chair is asking for you. I know you are in here.","variants":[]},
```

## Assets/Resources/Parts/dinner.json

OLD
```
    {"id":"dinner.sit.1","speaker":"Tourist","scene":"dining","trigger":"","text":"Come and sit! There is nobody on those two plates!","variants":[]},
```
NEW
```
    {"id":"dinner.sit.1","speaker":"Tourist","scene":"dining","trigger":"","text":"Come and sit! Those two plates are nobody!","variants":[]},
```

OLD
```
    {"id":"dinner.armour.1","speaker":"Bro","scene":"dining","trigger":"","text":"Do not look now. The third saucepan is staring at me.","variants":[]},
```
NEW
```
    {"id":"dinner.armour.1","speaker":"Bro","scene":"dining","trigger":"","text":"Do not look now. That saucepan is staring at me.","variants":[]},
```

OLD
```
    {"id":"dinner.noteating.1","speaker":"Host","scene":"dining","trigger":"dinner.noteating","text":"Not hungry? It does not mind waiting. It has stopped minding.","variants":[]},
```
NEW
```
    {"id":"dinner.noteating.1","speaker":"Host","scene":"dining","trigger":"dinner.noteating","text":"Not hungry? It has stopped minding.","variants":[]},
```

OLD
```
    {"id":"dinner.anychair.2","speaker":"Bro","scene":"dining","trigger":"","text":"Not this one. I got it warm. It took all evening.","variants":[]},
```
NEW
```
    {"id":"dinner.anychair.2","speaker":"Bro","scene":"dining","trigger":"","text":"Not this one. It took all evening to get it warm.","variants":[]},
```

OLD
```
    {"id":"dinner.toast.2","speaker":"Tourist","scene":"dining","trigger":"","text":"To us! Wait. Are we the guests or the dinner?","variants":[]},
```
NEW
```
    {"id":"dinner.toast.2","speaker":"Tourist","scene":"dining","trigger":"","text":"To us! Wait. The guests or the dinner?","variants":[]},
```

OLD
```
    {"id":"dinner.fallen.1","speaker":"Tourist","scene":"dining","trigger":"dinner.fallen","text":"The lamp came down to look at us! It has drawings on it!","variants":[]},
    {"id":"dinner.fallen.2","speaker":"Bro","scene":"dining","trigger":"","text":"And that chair fell over. There is a sign under it. The same sign!","variants":[]},
    {"id":"dinner.seat.1","speaker":"Host","scene":"dining","trigger":"dinner.seat","text":"Four guests tonight. Every card has its own chair.","variants":[]},
```
NEW
```
    {"id":"dinner.fallen.1","speaker":"Tourist","scene":"dining","trigger":"dinner.fallen","text":"The lamp came down to look at us! It has drawings!","variants":[]},
    {"id":"dinner.fallen.2","speaker":"Bro","scene":"dining","trigger":"","text":"And that chair has a sign under it. The same one!","variants":[]},
    {"id":"dinner.seat.1","speaker":"Host","scene":"dining","trigger":"dinner.seat","text":"Four guests. Every card has its own chair.","variants":[]},
```

OLD
```
    {"id":"dinner.take.1","speaker":"Bro","scene":"dining","trigger":"dinner.take","text":"There is a card on that plate. Grab it before somebody eats it.","variants":[]},
```
NEW
```
    {"id":"dinner.take.1","speaker":"Bro","scene":"dining","trigger":"dinner.take","text":"There is a card on that plate. Quick, before I eat it.","variants":[]},
```

OLD
```
    {"id":"dinner.foot.1","speaker":"Bro","scene":"dining","trigger":"dinner.foot","text":"Every chair has a sign below. Tip them all. Not mine.","variants":[]},
    {"id":"dinner.drawings.1","speaker":"Tourist","scene":"dining","trigger":"dinner.drawings","text":"The lamp is so dirty! Wipe it! Everybody has a picture on it!","variants":[]},
    {"id":"dinner.same.1","speaker":"Tourist","scene":"dining","trigger":"dinner.same","text":"The lamp and the chair have the same sign! They match!","variants":[]},
```
NEW
```
    {"id":"dinner.foot.1","speaker":"Bro","scene":"dining","trigger":"dinner.foot","text":"Every chair has a sign below. Tip them. Not mine.","variants":[]},
    {"id":"dinner.drawings.1","speaker":"Tourist","scene":"dining","trigger":"dinner.drawings","text":"The lamp is so dirty! Wipe it! We are all on it!","variants":[]},
    {"id":"dinner.same.1","speaker":"Tourist","scene":"dining","trigger":"dinner.same","text":"The lamp and the chair have the same sign!","variants":[]},
```

OLD
```
    {"id":"dinner.idle.1","speaker":"Bro","scene":"dining","trigger":"dinner.idle","text":"I would help, but I am very comfortable. And very scared.","variants":[]},
```
NEW
```
    {"id":"dinner.idle.1","speaker":"Bro","scene":"dining","trigger":"dinner.idle","text":"I would help, but I am very comfortable. And scared.","variants":[]},
```

OLD
```
    {"id":"dinner.pee.1","speaker":"Tourist","scene":"dining","trigger":"dinner.pee","text":"I have to pee, but I do not want to miss anything!","variants":[]},
```
NEW
```
    {"id":"dinner.pee.1","speaker":"Tourist","scene":"dining","trigger":"dinner.pee","text":"I have to pee, but I might miss something!","variants":[]},
```

OLD
```
    {"id":"dinner.pushed.1","speaker":"Bro","scene":"dining","trigger":"","text":"Push from the legs! That is all I know about life.","variants":[]},
```
NEW
```
    {"id":"dinner.pushed.1","speaker":"Bro","scene":"dining","trigger":"","text":"Push from the legs! That is all I know.","variants":[]},
```

## Assets/Resources/lines.json

OLD
```
    {"id":"hall.1","speaker":"Tourist","scene":"hall","trigger":"event.doorshut","text":"Look! Somebody lit all the candles.","variants":[]},
```
NEW
```
    {"id":"hall.1","speaker":"Tourist","scene":"hall","trigger":"event.doorshut","text":"Candles! Somebody knew we were coming.","variants":[]},
```

OLD
```
    {"id":"hall.3","speaker":"Tourist","scene":"hall","trigger":"","text":"Then who lit the candles?","variants":[]},
    {"id":"hall.4","speaker":"Bro","scene":"hall","trigger":"","text":"Fans, Pip.","variants":[]},
    {"id":"sofa.1","speaker":"Bro","scene":"hall","trigger":"after.quiet","text":"Pip. That sofa is looking at my arms.","variants":[]},
```
NEW
```
    {"id":"hall.3","speaker":"Tourist","scene":"hall","trigger":"","text":"Then who lit them?","variants":[]},
    {"id":"hall.4","speaker":"Bro","scene":"hall","trigger":"","text":"Fans.","variants":[]},
    {"id":"sofa.1","speaker":"Bro","scene":"hall","trigger":"after.quiet","text":"That sofa is looking at my arms.","variants":[]},
```

OLD
```
    {"id":"lift.1","speaker":"Bro","scene":"hall","trigger":"after.quiet","text":"Nobody sits. We lift.","variants":[]},
    {"id":"lift.2","speaker":"Tourist","scene":"hall","trigger":"","text":"Is it moving?","variants":[]},
    {"id":"lift.3","speaker":"Bro","scene":"hall","trigger":"","text":"No. But now it respects me.","variants":[]},
    {"id":"cases.1","speaker":"Tourist","scene":"hall","trigger":"after.quiet","text":"Suitcases! Everybody must still be here.","variants":[]},
    {"id":"cases.2","speaker":"Bro","scene":"hall","trigger":"","text":"Pip, wait. I count worse when you are far.","variants":[]},
    {"id":"bell.1","speaker":"Tourist","scene":"hall","trigger":"after.quiet","text":"And a bell! Shall we ring it?","variants":[]},
    {"id":"bell.2","speaker":"Bro","scene":"hall","trigger":"","text":"Not me. Bells ring back.","variants":[]},
    {"id":"squats.1","speaker":"Bro","scene":"hall","trigger":"after.quiet","text":"I will do my twenty now. To be safe.","variants":[]},
    {"id":"squats.2","speaker":"Bro","scene":"hall","trigger":"","text":"One. Two. Nine.","variants":[]},
    {"id":"squats.3","speaker":"Tourist","scene":"hall","trigger":"","text":"You missed a few.","variants":[]},
    {"id":"squats.4","speaker":"Bro","scene":"hall","trigger":"","text":"My legs remember them. Eighteen. Nineteen.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"rules.2","speaker":"Host","scene":"hall","trigger":"","text":"Three rules. One: dinner is at midnight. Be hungry.","variants":[]},
```
NEW
```
    {"id":"rules.2","speaker":"Host","scene":"hall","trigger":"","text":"Dinner is at midnight. Do be hungry.","variants":[]},
```

OLD
```
    {"id":"rules.5","speaker":"Host","scene":"hall","trigger":"","text":"Two: the front door is only for coming in.","variants":[]},
    {"id":"rules.6","speaker":"Host","scene":"hall","trigger":"","text":"Three: if your room is not where you left it, wait.","variants":[]},
    {"id":"rules.7","speaker":"Tourist","scene":"hall","trigger":"","text":"Wait for what?","variants":[]},
```
NEW
```
    {"id":"rules.5","speaker":"Host","scene":"hall","trigger":"","text":"The front door is only for coming in.","variants":[]},
    {"id":"rules.6","speaker":"Host","scene":"hall","trigger":"","text":"If your room is not where you left it, wait.","variants":[]},
    {"id":"rules.7","speaker":"Tourist","scene":"hall","trigger":"","text":"For what?","variants":[]},
```

OLD
```
    {"id":"rules.9","speaker":"Bro","scene":"hall","trigger":"","text":"Fourteen. Is there a gym?","variants":[]},
```
NEW
```
    {"id":"rules.9","speaker":"Bro","scene":"hall","trigger":"","text":"Is there a gym?","variants":[]},
```

OLD
```
    {"id":"stairs.1","speaker":"Host","scene":"stairs","trigger":"reach.stairs","text":"This way, please. Two rooms, in pairs.","variants":[]},
    {"id":"stairs.2","speaker":"Bro","scene":"stairs","trigger":"","text":"Every step is a squat, Pip. Say it.","variants":[]},
    {"id":"stairs.3","speaker":"Tourist","scene":"stairs","trigger":"","text":"Every step is a squat.","variants":[]},
```
NEW
```
    {"id":"stairs.1","speaker":"Host","scene":"stairs","trigger":"reach.stairs","text":"Two rooms, in pairs. This way.","variants":[]},
```

OLD
```
    {"id":"clock.1","speaker":"Bro","scene":"stairs","trigger":"reach.clock","text":"Bro. That is a massive clock.","variants":[]},
    {"id":"clock.2","speaker":"Host","scene":"stairs","trigger":"","text":"It is never wrong. Only early.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"clock.4","speaker":"Host","scene":"stairs","trigger":"","text":"It looks at everybody. It likes to keep count.","variants":[]},
```
NEW
```
    {"id":"clock.4","speaker":"Host","scene":"stairs","trigger":"","text":"It is counting you.","variants":[]},
```

OLD
```
    {"id":"corridor.5","speaker":"Tourist","scene":"corridor","trigger":"","text":"Look, somebody forgot their coats!","variants":[]},
    {"id":"corridor.6","speaker":"Host","scene":"corridor","trigger":"","text":"They did not need them any more.","variants":[]},
    {"id":"corridor.7","speaker":"Bro","scene":"corridor","trigger":"","text":"What is even in that suitcase?","variants":[]},
    {"id":"corridor.8","speaker":"Host","scene":"corridor","trigger":"","text":"Do not tell me. I like to guess.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"friends.1","speaker":"Host","scene":"friends","trigger":"reach.friends","text":"This one is for the two of you. The door sticks.","variants":[]},
```
NEW
```
    {"id":"friends.1","speaker":"Host","scene":"friends","trigger":"reach.friends","text":"This one is for you two. The door sticks. Eventually.","variants":[]},
```

OLD
```
    {"id":"friends.4","speaker":"Bro","scene":"friends","trigger":"","text":"Exactly. Teamwork.","variants":[]},
    {"id":"banging.1","speaker":"Bro","scene":"friends","trigger":"event.friendsshut","text":"Bro. It is locked. Bro?","variants":[]},
    {"id":"banging.2","speaker":"Host","scene":"friends","trigger":"","text":"Old doors.","variants":[]},
```
NEW
```
    {"id":"banging.2","speaker":"Host","scene":"friends","trigger":"","text":"Old doors.","variants":[]},
    {"id":"banging.1","speaker":"Bro","scene":"friends","trigger":"event.friendsshut","text":"Bro. It is locked. Bro?","variants":[]},
```

OLD
```
    {"id":"yours.2","speaker":"Bro","scene":"corridor","trigger":"","text":"I am being very brave in here!","variants":[]},
    {"id":"yours.3","speaker":"Tourist","scene":"corridor","trigger":"","text":"You are under the bed!","variants":[]},
    {"id":"bed.1","speaker":"Host","scene":"bedroom","trigger":"reach.bed","text":"Welcome to your room.","variants":[]},
    {"id":"room.1","speaker":"Host","scene":"bedroom","trigger":"after.quiet","text":"The door shuts by itself. I only watch.","variants":[]},
```
NEW
```
    {"id":"bed.1","speaker":"Host","scene":"bedroom","trigger":"reach.bed","text":"Your room. One bed. You will be close soon enough.","variants":[]},
```

OLD
```
    {"id":"room.3","speaker":"Host","scene":"bedroom","trigger":"","text":"From the round window you see guests arrive.","variants":[]},
    {"id":"room.4","speaker":"Host","scene":"bedroom","trigger":"","text":"I have never seen one leave.","variants":[]},
```
NEW
```
    {"id":"room.3","speaker":"Host","scene":"bedroom","trigger":"","text":"From the window you can see guests arrive.","variants":[]},
    {"id":"room.4","speaker":"Host","scene":"bedroom","trigger":"","text":"I have yet to see one leave.","variants":[]},
```

OLD
```
    {"id":"chair.3","speaker":"Host","scene":"bedroom","trigger":"","text":"One of you talks in their sleep. We get on well.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"ready.1","speaker":"Host","scene":"bedroom","trigger":"after.quiet","text":"Comfortable? Good. Then one small thing.","variants":[]},
```
NEW
```
    {"id":"ready.1","speaker":"Host","scene":"bedroom","trigger":"after.quiet","text":"Comfortable? We can fix that.","variants":[]},
```

OLD
```
    {"id":"dinner.1","speaker":"Host","scene":"bedroom","trigger":"event.dinner","text":"Dinner is at midnight.","variants":[]},
```
NEW
```
    {"id":"dinner.1","speaker":"Host","scene":"bedroom","trigger":"event.dinner","text":"Midnight. Be on time, or be fetched.","variants":[]},
```

OLD
```
    {"id":"npc.bro.look.armour.2","speaker":"Bro","scene":"","trigger":"look.armour","text":"Strong, silent, never leaves the house. Marry me.","variants":[]},
```
NEW
```
    {"id":"npc.bro.look.armour.2","speaker":"Bro","scene":"","trigger":"look.armour","text":"Strong, silent, never goes out. Marry me.","variants":[]},
```

OLD
```
    {"id":"npc.bro.scared.armour.2","speaker":"Bro","scene":"","trigger":"scared.armour","text":"It said no. It has no mouth, and it said no.","variants":[]},
```
NEW
```
    {"id":"npc.bro.scared.armour.2","speaker":"Bro","scene":"","trigger":"scared.armour","text":"It has no mouth, and it said no.","variants":[]},
```

OLD
```
    {"id":"npc.bro.look.clock.1","speaker":"Bro","scene":"","trigger":"look.clock","text":"Does not stop, makes noise all night. Relatable.","variants":[]},
```
NEW
```
    {"id":"npc.bro.look.clock.1","speaker":"Bro","scene":"","trigger":"look.clock","text":"Makes noise all night. Relatable.","variants":[]},
```

OLD
```
    {"id":"npc.tourist.look.book.1","speaker":"Tourist","scene":"","trigger":"look.book","text":"The guest book! \"Never left. Never left. NEVER LEFT.\"","variants":[]},
```
NEW
```
    {"id":"npc.tourist.look.book.1","speaker":"Tourist","scene":"","trigger":"look.book","text":"\"Never left. Never left. NEVER LEFT.\"","variants":[]},
```

OLD
```
    {"id":"npc.tourist.look.book.2","speaker":"Tourist","scene":"","trigger":"look.book","text":"Everybody checked in. Nobody checked out. Great reviews!","variants":[]},
```
NEW
```
    {"id":"npc.tourist.look.book.2","speaker":"Tourist","scene":"","trigger":"look.book","text":"Everybody checked in. Great reviews!","variants":[]},
```

OLD
```
    {"id":"npc.bro.look.carpet.2","speaker":"Bro","scene":"","trigger":"look.carpet","text":"Soft, red, walked all over. I feel you, carpet.","variants":[]},
```
NEW
```
    {"id":"npc.bro.look.carpet.2","speaker":"Bro","scene":"","trigger":"look.carpet","text":"Soft, and walked all over. I feel you, carpet.","variants":[]},
```

OLD
```
    {"id":"npc.bro.look.heavy.2","speaker":"Bro","scene":"","trigger":"look.heavy","text":"I lift this on Tuesdays. Today is not Tuesday.","variants":[]},
```
NEW
```
    {"id":"npc.bro.look.heavy.2","speaker":"Bro","scene":"","trigger":"look.heavy","text":"I lift this on Tuesdays. It is not Tuesday.","variants":[]},
```

OLD
```
    {"id":"npc.tourist.play.pictures.3","speaker":"Tourist","scene":"","trigger":"play.pictures","text":"I am never in the picture. Somebody has to take it.","variants":[]},
```
NEW
```
    {"id":"npc.tourist.play.pictures.3","speaker":"Tourist","scene":"","trigger":"play.pictures","text":"I am never in the picture. Yet!","variants":[]},
```

OLD
```
    {"id":"npc.bro.corridor.enter.1","speaker":"Bro","scene":"","trigger":"corridor.enter","text":"Long, dark, going nowhere. Like my dating life.","variants":[]},
```
NEW
```
    {"id":"npc.bro.corridor.enter.1","speaker":"Bro","scene":"","trigger":"corridor.enter","text":"Long, dark, going nowhere. My dating life.","variants":[]},
```

OLD
```
    {"id":"npc.bro.sound.stone.2","speaker":"Bro","scene":"","trigger":"sound.stone","text":"Bro. That room was over there. That room was over there.","variants":[]},
```
NEW
```
    {"id":"npc.bro.sound.stone.2","speaker":"Bro","scene":"","trigger":"sound.stone","text":"That room was over there. It was over there.","variants":[]},
```

OLD
```
    {"id":"npc.bro.player.bump.2","speaker":"Bro","scene":"","trigger":"player.bump","text":"Warn a guy. I nearly hit you. With a scream.","variants":[]},
```
NEW
```
    {"id":"npc.bro.player.bump.2","speaker":"Bro","scene":"","trigger":"player.bump","text":"I nearly hit you. With a scream.","variants":[]},
```

OLD
```
    {"id":"npc.tourist.player.bump.2","speaker":"Tourist","scene":"","trigger":"player.bump","text":"No pushing! There is castle enough for everybody!","variants":[]},
```
NEW
```
    {"id":"npc.tourist.player.bump.2","speaker":"Tourist","scene":"","trigger":"player.bump","text":"No pushing! There is castle enough!","variants":[]},
```

OLD
```
    {"id":"npc.bro.follow.lost.1","speaker":"Bro","scene":"","trigger":"follow.lost","text":"Never leave me alone. With him. Never leave me.","variants":[]},
```
NEW
```
    {"id":"npc.bro.follow.lost.1","speaker":"Bro","scene":"","trigger":"follow.lost","text":"Never leave me alone. With him.","variants":[]},
```

## Assets/Scripts/Arrive.cs

OLD
```
        yield return Explain();
    }

    // With the keys of this player.
    IEnumerator Explain()
    {
        string K(Do what) => Prompts.Key(what);
        var line = new KeyLine("All keys", Keys.transform, Vector2.zero, 18);
        for (float t = 0f; t < 12f; t += Time.deltaTime)
        {
            line.Show($"{K(Do.Forward)}{K(Do.Left)}{K(Do.Back)}{K(Do.Right)} Walk      {K(Do.Run)} Run      {K(Do.Jump)} Jump      {K(Do.Crouch)} Crouch      {K(Do.Use)} Use      {K(Do.Focus)} Focus");
            yield return null;
        }
        line.Show("");
```
NEW
```
```

## Assets/Scripts/Carrying.cs

OLD
```
    // What the two have to know about going up, being up and getting off.
    public string Together
    {
        get
        {
            if (State.IsLifted)
            {
                bool isAbove = Me == Shoulders.Above;
                string who = Shoulders.Wobbling > 0.5f ? "Slower, or you both fall." : !isAbove || IsAlone ? "You steer." : "Your friend steers. You look and reach.";
                return $"{who}      {Shoulders.WayDown} {(isAbove ? "Get off" : "Put your friend down")}";
            }
            if (State.Asker == 0) return "";
            if (State.Asker == Me + 1) return "Asked. Your friend has to say yes.";
            return (Me == Shoulders.Below ? "Your friend wants to sit on your shoulders." : "Your friend offers you a seat on the shoulders.") + $"      Look at them and press {Prompts.Key(Do.Use)}";
        }
    }
```
NEW
```
    // What the two have to know about going up and being up.
    public string Together => State.IsLifted ? Shoulders.Wobbling > 0.5f ? "Slower" : ""
        : State.Asker == 0 ? ""
        : State.Asker == Me + 1 ? "Asked. Now wait politely"
        : Me == Shoulders.Below ? "Your friend wants a ride" : "Your friend offers a ride";
    public string WayDown => State.IsLifted ? Shoulders.WayDown : "";
```

OLD
```
        return HasCase && Mine(CarryWhere.Case) < 0 ? $"Put {thing.Name} in the suitcase" : Prompts.No($"You carry enough.      {Prompts.Key(Do.Put)} Lay something down");
```
NEW
```
        return HasCase && Mine(CarryWhere.Case) < 0 ? $"Put {thing.Name} in the suitcase" : Prompts.No("Your hands are full");
```

OLD
```
        return Me == Shoulders.Below ? isInvited ? "Yes, climb up" : "Offer your shoulders" : isInvited ? "Yes, climb up there" : "Ask to climb up";
```
NEW
```
        return Me == Shoulders.Below ? isInvited ? "Lift them up" : "Offer a ride" : isInvited ? "Climb up" : "Ask for a ride";
```

## Assets/Scripts/Dinner.cs

OLD
```
        DinnerStep.Table => Now.Seats[Array.IndexOf(Net.Bodies, Net.Me)] < 0 ? "There are two empty plates in the middle of the table" : "",
        DinnerStep.Toast => $"{Prompts.Key(Do.Forward)} Stand up and leave the table",
```
NEW
```
        DinnerStep.Table => Now.Seats[Array.IndexOf(Net.Bodies, Net.Me)] < 0 ? "Two empty plates, in the middle. Yours" : "",
        DinnerStep.Toast => $"{Prompts.Key(Do.Forward)} Get up, politely",
```

OLD
```
        DinnerStep.Reward => "The key fits the door you came through",
        DinnerStep.WayBack => "The key fits the door you came through. The great hall has left: now it is a corridor, with your room at the end",
        DinnerStep.Goodnight => "Your friends stop at their door, in the corridor",
        DinnerStep.Sleep => "You are so tired. There is a bed in your room",
```
NEW
```
        DinnerStep.Reward => "The key fits the way you came",
        DinnerStep.WayBack => "The key fits the way you came. The way itself does not",
        DinnerStep.Goodnight => "Your friends are at their door",
        DinnerStep.Sleep => "You are so tired. There is a bed",
```

OLD
```
        if (card < 0) return "Lift the lids on the table. Below each lies a card";
```
NEW
```
        if (card < 0) return "Under each lid lies a card";
```

OLD
```
            DinnerPart.Board => $"Wipe the boards of the chandelier. One of them shows the {guest}, and the sign of the chair",
            DinnerPart.Chair => $"The {guest} belongs at the {sign}. Look under the chairs for that sign",
            _ => $"Put the card with the {guest} at the chair with the {sign}",
```
NEW
```
            DinnerPart.Board => $"Wipe the lamp. Find the {guest} and its sign",
            DinnerPart.Chair => $"Find the {sign} under a chair",
            _ => $"The {guest} sits at the {sign}",
```

OLD
```
    string FifthHint => Now.Board < DinnerRules.Reachable ? "The bell rings behind the sideboard. Push it aside" : Now.Pulls == 0 ? "Pull the cord that hung behind the sideboard" : "The last lid is up as long as somebody holds the cord. The other one takes the key";
```
NEW
```
    string FifthHint => Now.Board < DinnerRules.Reachable ? "Something rings behind the sideboard. Push" : Now.Pulls == 0 ? "Pull the cord" : "One holds the cord. The other takes the key";
```

OLD
```
            if (t > 20f)
            {
                t = 0f;
                Table.Hint("The key fits the door you came through", 5f);
            }
            yield return null;
```
NEW
```
            if (t > 20f)
            {
                t = 0f;
                Table.Hint("The key fits the way you came", 5f);
            }
            yield return null;
```

OLD
```
        if (Now.Seats[0] < 0) Table.Hint("There are two empty plates in the middle of the table", 6f);
```
NEW
```
        if (Now.Seats[0] < 0) Table.Hint("Two empty plates, in the middle. Yours", 6f);
```

OLD
```
                Table.Hint("The key fits the door you came through", 5f);
```
NEW
```
                Table.Hint("The key fits the way you came", 5f);
```

## Assets/Scripts/DinnerTable.cs

OLD
```
        DinnerUse.Lid => State.CardUnder(thing.Which) >= 0 ? "You have a card already" : "",
        DinnerUse.Snorer => "It sleeps. Not this one",
```
NEW
```
        DinnerUse.Lid => State.CardUnder(thing.Which) >= 0 ? "One card at a time" : "",
        DinnerUse.Snorer => "Asleep. Leave it",
```

## Assets/Scripts/Door.cs

OLD
```
    public string Prompt => Time.time - tried < 2.5f ? Prompts.No(Answer) : Now.IsOpen ? "Close" + Chained : "Open";
```
NEW
```
    public string Prompt => Time.time - tried < 2.5f ? Prompts.No(Answer) : Now.IsOpen ? "Close" + Chained : Waits != "" ? Prompts.No(Waits) : "Open";
```

OLD
```
    [NonSerialized] public string Chained = "";
```
NEW
```
    [NonSerialized] public string Chained = "";
    // Why it does not open yet, although it is not locked.
    [NonSerialized] public string Waits = "";
```

## Assets/Scripts/Evening.cs

OLD
```
            if (CastleRules.IsServed(Now)) return isInHall ? "Dinner is served. Go in through the big red doors" : "Midnight. Take the door with the candles above it, to the big red doors";
            return "Look around. Dinner is at midnight, behind the big red doors in the great hall";
```
NEW
```
            if (CastleRules.IsServed(Now)) return isInHall ? "The black doors. They are open for you" : "Follow the candles";
            return "Nothing to solve. Look around. Dinner comes to everybody";
```

## Assets/Scripts/Focus.cs

OLD
```
        hint.Show(held < FocusRules.HintAfter ? "" : words);
```
NEW
```
        hint.Show(held < FocusRules.HintAfter || words == "" || !Reading.May(Claim.Asked) ? "" : words);
```

## Assets/Scripts/Guestbook.cs

OLD
```
    bool isShownOpen, isLeftOld = true, isRightOld = true, isPressed, isBelow, hasExplained;
```
NEW
```
    bool isShownOpen, isLeftOld = true, isRightOld = true, isPressed, isBelow;
```

OLD
```
            if (State.Holder == BookState.Desk) Tell("The guest book is still on the desk.", 2.5f);
```
NEW
```
            if (State.Holder == BookState.Desk) Tell("The guest book is on the desk", 2.5f);
```

OLD
```
            else Tell("Your friend has the guest book.", 2.5f);
```
NEW
```
            else Tell("Your friend has it", 2.5f);
```

OLD
```
            else Tell("Nobody close enough to give the book to.", 2f);
```
NEW
```
            else Tell("Nobody near enough to take it", 2f);
```

OLD
```
            if (IsMine && !hasExplained)
            {
                hasExplained = true;
                Tell($"{Prompts.Key(Do.Book)} Read      {Prompts.Key(Do.Book)} hold: Give it to your friend", 7f);
            }
```
NEW
```
```

## Assets/Scripts/Guide.cs

OLD
```
using System.Collections.Generic;
```
NEW
```
```

OLD
```
using UnityEngine.UI;
```
NEW
```
```

OLD
```
// Tells the two what the castle wants from them, on each computer from the state both have: the paper of the host, when dinner is,
// one line about the door you look at, and one when something changed.
```
NEW
```
// The plan of the castle in a corner of the screen, on each computer from the state both have. It comes by itself when the evening begins
// and when the rooms move for the first time; after that only on its key. Everybody can walk on while it is there.
```

OLD
```
    const float FirstLook = 2.5f, FirstRead = 9f, Reach = 2.6f, SignAt = 66f, NewsAt = 270f, NewsLasts = 6f;
```
NEW
```
    const float FirstLook = 5f, FirstRead = 7f, Moved = 4f;
```

OLD
```
    GameObject page;
    RectTransform corner;

    Text dinner, signWords, newsWords;
    Image sign, news;

```
NEW
```
```

OLD
```
    readonly Queue<string> waiting = new Queue<string>();

    // What was shown last.
    int visited, hour, room;
    float untilPaper, open, newsLeft;
```
NEW
```
    int hour;
    float untilPaper, open;
```

OLD
```
    bool IsOpen => open > 0f;
```
NEW
```
```

OLD
```
    void Awake()
    {

        paper = new GuidePaper(transform);
        page = Paper.Screen("Guide", Hud.Order).gameObject;
        page.transform.SetParent(transform, false);

        // Below the watch, where the slots are in the scenes that have things to carry.
        corner = Paper.Block("Dinner", page.transform, Vector2.zero, new Vector2(HudRules.Wide, HudRules.Slot), Paper.Sheet).rectTransform;
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
        dinner = Paper.Write(corner, "", 14, Vector2.zero, new Vector2(HudRules.Wide - 12f, HudRules.Slot - 6f), TextAnchor.MiddleCenter, Paper.Ink);

        (sign, signWords) = Strip("Sign", SignAt, 17);
        (news, newsWords) = Strip("News", NewsAt, 19);
        page.SetActive(false);
    }

    (Image, Text) Strip(string name, float at, int size)
    {
        Image strip = Paper.Block(name, page.transform, new Vector2(0f, at), Vector2.zero, Paper.Sheet);
        strip.gameObject.SetActive(false);
        return (strip, Paper.Write(strip.transform, "", size, Vector2.zero, new Vector2(1000f, 30f), TextAnchor.MiddleCenter, Paper.Ink));
    }

    static void Write(Image strip, Text text, string words)
    {
        if (strip.gameObject.activeSelf != (words != "")) strip.gameObject.SetActive(words != "");
        if (words == "" || words == text.text) return;
        text.text = words;
        strip.rectTransform.sizeDelta = new Vector2(text.preferredWidth + 32f, text.fontSize + 15f);
    }
```
NEW
```
    void Awake() => paper = new GuidePaper(transform);
```

OLD
```
        bool isShown = stage != null && castle != null && Now.IsBegun && !Now.IsOver && stage.Me.HasControl;
        if (page.activeSelf != isShown) page.SetActive(isShown);
        if (!isShown)
```
NEW
```
        if (stage == null || castle == null || !Now.IsBegun || Now.IsOver || !stage.Me.HasControl)
```

OLD
```
        if (!isBegun) Meet();
        Follow();

        ShowPaper();
        ShowCorner();
        ShowNews();
        Write(sign, signWords, IsOpen ? "" : SignOfDoor());

    }

    // Everything as it is now, without news about how it came to be.
    void Meet()
    {
        (isBegun, hasMoved) = (true, Now.Hour > Ring.Evening);
        (visited, hour, room) = (Now.Visited, Now.Hour, Now.Room);
        (untilPaper, newsLeft) = (FirstLook, 0f);
        waiting.Clear();
    }

    void Follow()
    {

```
NEW
```
        if (!isBegun) (isBegun, hasMoved, hour, untilPaper) = (true, Now.Hour > Ring.Evening, Now.Hour, FirstLook);
        HoldBack();

        bool wasOpen = open > 0f;
        open -= Time.deltaTime;
        if (untilPaper > 0f && (untilPaper -= Time.deltaTime) <= 0f) open = FirstRead;
```

OLD
```
            string news = GuideRules.Struck(Now.Hour, !hasMoved, Keys.Cap(Do.Note));
            if (news != "") waiting.Enqueue(news);
```
NEW
```
            if (!hasMoved) open = Mathf.Max(open, Moved);
```

OLD
```
        if (Now.Room == room) return;
        if (Now.Room == Ring.Hall && (visited & 1 << Ring.Hall) == 0 && !CastleRules.IsServed(Now)) waiting.Enqueue(GuideRules.EnteredHall);
        (room, visited) = (Now.Room, Now.Visited);
    }


    // By itself once, when the eyes are open; after that only on the key.
    void ShowPaper()
    {
        bool wasOpen = IsOpen;
        open -= Time.deltaTime;
        if (untilPaper > 0f && (untilPaper -= Time.deltaTime) <= 0f) open = FirstRead;
```
NEW
```
```

OLD
```
        if (IsOpen && !wasOpen) Mixer.Here.Play("Rug lifted", eye.position - eye.forward * 0.4f, 0.45f).pitch = 1.9f;
        paper.Show(Now, IsOpen, Time.deltaTime);
```
NEW
```
        if (open > 0f && !wasOpen) Mixer.Here.Play("Rug lifted", eye.position - eye.forward * 0.4f, 0.45f).pitch = 1.9f;
        paper.Show(Now, open > 0f, Time.deltaTime);
```

OLD
```
    void ShowCorner()
```
NEW
```
    // As long as the two are on different sides of the door that is open, every other one waits.
    void HoldBack()
```

OLD
```
        corner.anchoredPosition = new Vector2(-HudRules.Margin, HudRules.Lift(Screen.width / (float)Screen.height, Settings.SubtitleFont));
        dinner.text = $"dinner at 12\n{Keys.Cap(Do.Note)}  plan";
        dinner.color = Now.Hour >= Ring.Midnight - 1 ? Paper.Red : Paper.Ink;

    }

    // One after the other, and never over the paper.
    void ShowNews()
    {
        if (!IsOpen) newsLeft -= Time.deltaTime;
        if (!IsOpen && newsLeft <= 0f && waiting.Count > 0)
```
NEW
```
        bool areApart = AreApart();
        foreach (Moving.RoomDoor door in castle.Doors)
```

OLD
```
            Write(news, newsWords, waiting.Dequeue());
            newsLeft = NewsLasts;
```
NEW
```
            bool isOpenOne = door.Room == Now.Room && door.Port == Now.Port || door.Room == Now.Behind && door.Port == Now.BehindPort;
            door.Door.Waits = areApart && !isOpenOne ? "Not without the other one" : "";
```

OLD
```
        news.gameObject.SetActive(!IsOpen && newsLeft > 0f);
```
NEW
```
```

OLD
```
    string SignOfDoor()
    {
        Transform eye = stage.Me.Eye;
        if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return "";
        var door = hit.collider.GetComponentInParent<Door>();
        int which = door == null ? -1 : Array.FindIndex(castle.Doors, d => d.Door == door);
        return which < 0 ? "" : GuideRules.SignOf(Now, castle.Doors[which].Room, castle.Doors[which].Port, AreApart());
    }

    // On different sides of the door that is open.
```
NEW
```
```

OLD
```
    }

}
```
NEW
```
    }
}
```

## Assets/Scripts/GuideInk.cs

OLD
```
            Mark(ink, PlaceOf(room, state.Hour), GuideRules.LookOf(state, room));
```
NEW
```
            Mark(ink, PlaceOf(room, state.Hour), GuideRules.LookOf(state, room), room);
```

OLD
```
    static void Mark(Ink ink, Vector2 at, RoomLook look)
```
NEW
```
    static void Mark(Ink ink, Vector2 at, RoomLook look, int room)
```

OLD
```

            case RoomLook.Unseen:
                ink.Curve(Pale, new[] { at + V(-5f, 5f), at + V(0f, 10f), at + V(5f, 5f), at + V(0f, -1f), at + V(0f, -4f) }, Line, 0.3f);
                Path(ink, Pale, 3f, at + V(-1f, -9f), at + V(1f, -9f));
```
NEW
```
            case RoomLook.Seen:
                Picture(ink, at, room);
```

OLD
```
    }
}
```
NEW
```
    }

    // What somebody remembers of a room, instead of its name.
    static void Picture(Ink ink, Vector2 at, int room)
    {
        void Draw(params Vector2[] points) => Path(ink, Dark, Line, Array.ConvertAll(points, p => at + p));
        switch (room)
        {
            // A bed.
            case 1: Draw(V(-10f, 8f), V(-10f, -7f)); Draw(V(-10f, -3f), V(10f, -3f), V(10f, -7f)); Draw(V(-10f, 2f), V(-3f, 2f), V(-3f, -3f)); break;
            // An arch.
            case 2: Draw(V(-8f, -9f), V(-8f, 2f), V(0f, 10f), V(8f, 2f), V(8f, -9f)); Draw(V(-3f, -9f), V(-3f, 0f), V(0f, 3f), V(3f, 0f), V(3f, -9f)); break;
            // An open book.
            case 3: Draw(V(0f, 5f), V(0f, -7f), V(-11f, -4f), V(-11f, 8f), V(0f, 5f), V(11f, 8f), V(11f, -4f), V(0f, -7f)); break;
            // One in the other, always smaller.
            case 4: Draw(V(-10f, -9f), V(-10f, 9f), V(10f, 9f), V(10f, -9f), V(-10f, -9f)); Draw(V(-4f, -9f), V(-4f, 0f), V(4f, 0f), V(4f, -9f)); break;
            // A bath.
            case 5: Draw(V(-12f, 2f), V(12f, 2f)); Draw(V(-10f, 2f), V(-7f, -7f), V(7f, -7f), V(10f, 2f)); Draw(V(-8f, 2f), V(-8f, 9f), V(-3f, 9f), V(-3f, 6f)); break;
            // A pendulum.
            case 8: Draw(V(-6f, 10f), V(6f, 10f)); Draw(V(0f, 10f), V(5f, -4f)); Round(ink, Dark, Line, at + V(6f, -7f), 3.5f); break;
            // A face in a frame.
            case 9: Draw(V(-8f, -10f), V(-8f, 10f), V(8f, 10f), V(8f, -10f), V(-8f, -10f)); Round(ink, Dark, Line, at + V(0f, 2f), 3.5f); Draw(V(-5f, -6f), V(0f, -3f), V(5f, -6f)); break;
            // Coats on a rail.
            case 11: Draw(V(-11f, 8f), V(11f, 8f)); Draw(V(-5f, 8f), V(-9f, -7f), V(-1f, -7f), V(-5f, 8f)); Draw(V(6f, 8f), V(2f, -7f), V(10f, -7f), V(6f, 8f)); break;
            default: throw new ArgumentOutOfRangeException(nameof(room));
        }
    }
}
```

## Assets/Scripts/GuidePaper.cs

OLD
```
// The paper of the host: what he expects, and a plan that moves along with the castle.
```
NEW
```
// The paper of the host: a plan that moves along with the castle, and two lines. Small, in the corner at the top, beside whatever happens.
```

OLD
```
    const float Wide = 860f, High = 500f, Up = 52f, Below = 720f, Near = 1.22f, Appears = 0.35f, FootAt = -211f;
    static readonly Vector2 PlanAt = new Vector2(212f, -22f);
```
NEW
```
    const float Beyond = 40f, Appears = 0.35f;
```

OLD
```
    readonly RectTransform sheet, card;
    readonly Text letter, foot;
```
NEW
```
    readonly RectTransform card;
    readonly Text words;
    readonly KeyLine key;
```

OLD
```
        Paper.Block("Dark", canvas.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color(0.02f, 0.01f, 0.02f, 0.6f));
        sheet = new GameObject("Sheet").AddComponent<RectTransform>();
        sheet.SetParent(canvas.transform, false);
        sheet.localScale = Vector3.one * Near;
        card = Paper.Card(sheet, new Vector2(Wide, High), "DINNER IS AT TWELVE");
        letter = Paper.Write(card, "", 20, new Vector2(-208f, -22f), new Vector2(370f, 330f), TextAnchor.UpperLeft, Paper.Ink);
        (letter.resizeTextForBestFit, letter.resizeTextMinSize, letter.resizeTextMaxSize) = (true, 14, 20);
        foot = Paper.Write(card, "", 17, new Vector2(-208f, FootAt), new Vector2(370f, 24f), TextAnchor.MiddleLeft, Paper.Red);
        Paper.Write(card, "?: not seen     red ring: you", 14, new Vector2(PlanAt.x, FootAt), new Vector2(420f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
```
NEW
```
        card = Paper.Block("Card", canvas.transform, Vector2.zero, GuideRules.Card, Paper.Edge).rectTransform;
        card.anchorMin = card.anchorMax = card.pivot = Vector2.one;
        Paper.Block("Inside", card, Vector2.zero, GuideRules.Card - Vector2.one * 4f, Paper.Sheet);
        words = Paper.Write(card, "", GuideRules.Letters, new Vector2(0f, GuideRules.WordsAt), new Vector2(GuideRules.Card.x - 16f, 44f), TextAnchor.MiddleCenter, Paper.Ink);
        key = new KeyLine("Key", card, GuideRules.KeyAt, 13);
```

OLD
```
        sheet.anchoredPosition = new Vector2(0f, Up - (1f - Mathf.SmoothStep(0f, 1f, shownFor)) * Below);
        page.alpha = Mathf.Clamp01(shownFor * 4f);
        letter.text = GuideRules.Letter;
        foot.text = $"{Keys.Cap(Do.Note)}  put away";
```
NEW
```
        card.anchoredPosition = new Vector2((1f - Mathf.SmoothStep(0f, 1f, shownFor)) * (GuideRules.Card.x + Beyond) - HudRules.Margin, -HudRules.Margin);
        words.text = Reading.May(Claim.Plan) ? CastleRules.IsServed(state) ? GuideRules.Served : GuideRules.Letter : "";
        key.Show(Prompts.Key(Do.Note));
```

OLD
```
        Draw(state);
```
NEW
```
        if (plan != null) UnityEngine.Object.Destroy(plan.gameObject);
        plan = new GameObject("Plan").AddComponent<RectTransform>();
        plan.SetParent(card, false);
        (plan.anchoredPosition, plan.localScale) = (GuideRules.PlanAt, Vector3.one * GuideRules.PlanSize);
        Sketch.Add(plan, Vector2.zero, GuideInk.Plan(state));
```

OLD
```

    void Draw(CastleState state)
    {
        if (plan != null) UnityEngine.Object.Destroy(plan.gameObject);
        plan = new GameObject("Plan").AddComponent<RectTransform>();
        plan.SetParent(card, false);
        plan.anchoredPosition = PlanAt;
        Sketch.Add(plan, Vector2.zero, GuideInk.Plan(state));
        foreach (int room in GuideInk.Rooms)
        {
            RoomLook look = GuideRules.LookOf(state, room);
            Vector2 at = GuideInk.PlaceOf(room, state.Hour);
            // On the outside, where no way runs.
            at += (at.y > 20f ? Vector2.up : Vector2.down) * (GuideInk.Spot + 13f);
            // Beside the first room of the ring.
            if (look == RoomLook.Dining) at.x -= 10f;
            Paper.Write(plan, GuideRules.OnPlan(room, look), 13, at, new Vector2(90f, 18f), TextAnchor.MiddleCenter, look == RoomLook.Dining ? Paper.Red : Paper.Ink);
        }
    }
```
NEW
```
```

## Assets/Scripts/GuideRules.cs

OLD
```

// How a room of the castle looks to the two on the plan of the host.
```
NEW
```
using UnityEngine;

// How a room of the castle looks to the two on the plan of the host.
```

OLD
```
// What the castle tells about itself: what is behind a door, why it stays shut, what just changed. No scene, so it can be tried without Unity.
```
NEW
```
// What is on the plan of the host, and where. No scene, so it can be tried without Unity.
```

OLD
```
    static readonly string[] Names =
    {
        "The great hall", "Your bedroom", "The arched corridor", "The library", "The shrinking corridor", "The bath house", "", "",
        "The clock room", "The portrait gallery", "Your friends", "The entrance corridor", "The dining hall",
    };
    static readonly string[] Shorts = { "Great hall", "Bedroom", "Arches", "Library", "Shrinking", "Bath house", "", "", "Clocks", "Portraits", "Friends", "Entrance", "Dining hall" };
```
NEW
```
    public static readonly Vector2 Card = new Vector2(252f, 302f), PlanAt = new Vector2(0f, 24f), KeyAt = new Vector2(102f, 129f);
    public const float PlanSize = 0.8f, WordsAt = -124f;
    public const int Letters = 17;
```

OLD
```
    // On the plan. Nobody writes a name on a room that nobody has seen.
    public static string OnPlan(int room, RoomLook look) => look == RoomLook.Unseen ? "" : Shorts[room];
```
NEW
```
    public const string Letter = "Dinner at twelve. The black doors.\nYou are the red ring. For now.", Served = "Twelve. Follow the candles.";
```

OLD
```

    // What is known about a door somebody looks at. Apart: the two stand on different sides of the door that is open.
    public static string SignOf(CastleState state, int room, int port, bool areApart)
    {
        // Another door only waits for a friend who is still behind the open one.
        if (areApart) return "It waits until you are both on the same side.";
        if (state.Port >= 0 && (room == state.Room && port == state.Port || room == state.Behind && port == state.BehindPort)) return "";
        int behind = CastleRules.Behind(room, port, state.Hour, out _);
        // The first one is a surprise.
        if (behind == Ring.Stone) return state.NooksMet == 0 || room == Ring.Dining ? "" : "The great hall, at another hour. Now it is a wall.";
        if (behind == Ring.Hall) return "The great hall. The big red doors are there.";
        switch (LookOf(state, behind))
        {
            case RoomLook.Friends: return "Your friends are in there. The host has the key.";
            case RoomLook.Dining: return CastleRules.IsServed(state) ? "The dining hall. Dinner is served." : "The dining hall. It opens at twelve.";
            case RoomLook.Unseen: return "You have not been in here yet.";
            default: return $"{Names[behind]}.";
        }
    }

    // Not every hour has news: "".
    public static string Struck(int hour, bool isFirst, string planKey) =>
        hour >= Ring.Midnight ? "Midnight. Dinner is served. Take the doors with the candles above them."
        : hour == Ring.Midnight - 1 ? "Eleven. One hour until dinner."
        : isFirst ? $"The clock struck and the rooms have moved. So has the plan: {planKey}."
        : "";

    public const string EnteredHall = "The great hall. Dinner is behind the big red doors. The other ways change every hour.";

    // The paper that is there when the evening begins.
    public const string Letter =
        "Dear guests,\n\n"
        + "Dinner is at twelve, behind the big red doors on the right of the great hall.\n\n"
        + "Until then, do look around. There is nothing you have to do.\n\n"
        + "When the clock strikes, the rooms move. It is nothing personal. The plan moves along.\n\n"
        + "At twelve candles burn above the doors to the table. Follow them.\n\n"
        + "Come together. I have seen to that.\n\n"
        + "Your host";
```
NEW
```
```

## Assets/Scripts/Hud.cs

OLD
```
// Bottom right: the three slots and what is in them, the suitcase of whoever has it, and the watch. At the top: what the two have to know
// about sitting on each other. Below the dot: what can be done there. Above the slots: what the hands can do now.
// In every scene where somebody walks; the slots only where there are things to carry.
```
NEW
```
// Bottom right: what is in the slots and in the suitcase, and only then; above it, now and then, a key that is new. Below the dot: what can
// be done there. In every scene where somebody walks. Whoever has words asks Reading first.
```

OLD
```
    const float TogetherAt = 270f, Raised = 5f, PromptGlides = 14f, LessonLasts = 7f, LessonRest = 25f;
```
NEW
```
    const float Raised = 5f, PromptGlides = 14f, LessonLasts = 6f, LessonRest = 30f;
```

OLD
```
        readonly Image rim, sheet;
```
NEW
```
        readonly Image rim;
```

OLD
```
            sheet = Paper.Block("Inside", Place, Vector2.zero, Vector2.one * (HudRules.Slot - 4f), Paper.Sheet);
```
NEW
```
            Paper.Block("Inside", Place, Vector2.zero, Vector2.one * (HudRules.Slot - 4f), Paper.Sheet);
```

OLD
```
        // Faint: nothing in it.
        public void Show(string what, System.Func<Ink[]> draw, bool isChosen, bool isFaint)
```
NEW
```
        public void Show(string what, System.Func<Ink[]> draw, bool isChosen)
```

OLD
```
            float strong = isFaint ? 0.55f : 0.95f;
            Color edge = isChosen ? Paper.Red : Paper.Edge;
            (rim.color, sheet.color) = (new Color(edge.r, edge.g, edge.b, isChosen ? 1f : strong), new Color(Paper.Sheet.r, Paper.Sheet.g, Paper.Sheet.b, strong));
```
NEW
```
            Place.gameObject.SetActive(what != "");
            rim.color = isChosen ? Paper.Red : Paper.Edge;
```

OLD
```
    Frame inCase, watch;
    Text time;
    KeyLine together, prompt;
    readonly KeyLine[] rows = new KeyLine[5];
```
NEW
```
    Frame inCase;
    KeyLine prompt;
    readonly KeyLine[] rows = new KeyLine[3];
```

OLD
```
    float high, untilLesson = 12f;
```
NEW
```
    float high, untilLesson = 0.5f;
```

OLD
```
    bool isTight;
    (Do what, string words)? lesson;
```
NEW
```
    Lesson lesson;
    Lesson[] lessons;
```

OLD
```
    Moving castle;
```
NEW
```
```

OLD
```
    // What nothing on the screen points at. Each is told a few times, when it is of use, and then never again.
    static readonly (Do what, string words)[] Lessons =
```
NEW
```
    // What nothing on the screen points at. Each is told twice, when it is of use, and then never again.
    class Lesson
```

OLD
```
        (Do.Focus, " hold: See what you can use"), (Do.Body, " Be the other one"), (Do.Talk, " hold: Talk to your friend"), (Do.Tug, " Tug the chain"),
        (Do.Note, " Read your note"), (Do.Book, " Look at the map in the guest book"), (Do.Point, " Point at something"),
```
NEW
```
        public string Words;
        public System.Func<string> Keys;
        public System.Func<bool> IsUseful;
    }

    static Lesson To(string words, Do what, System.Func<bool> isUseful) => new Lesson { Words = words, Keys = () => Prompts.Key(what), IsUseful = isUseful };

    // The most useful first.
    Lesson[] Lessons() => new[]
    {
        new Lesson { Words = "Walk", Keys = () => Prompts.Key(Do.Forward) + Prompts.Key(Do.Left) + Prompts.Key(Do.Back) + Prompts.Key(Do.Right), IsUseful = () => true },
        To("Run", Do.Run, () => stage.Me.Speed.magnitude > 1f),
        new Lesson { Words = "Down, please", Keys = () => carrying.WayDown, IsUseful = () => carrying != null && carrying.WayDown != "" },
        To("Lay it down", Do.Put, () => IsHolding),
        To("hold: Throw it", Do.Put, () => IsHolding),
        new Lesson { Words = "Take it in your hand", Keys = () => Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot1 + Filled), IsUseful = () => carrying != null && !IsHolding && Filled >= 0 },
        To("Into the suitcase", Do.Case, () => IsHolding && carrying.HasCase),
        To("Out of the suitcase", Do.Case, () => carrying != null && !IsHolding && carrying.HasCase && carrying.NameInCase != ""),
        To("Read the guest book", Do.Book, () => HasBook && !book.State.IsOpen),
        new Lesson { Words = "Turn the page", Keys = () => Keys.IsPad ? Prompts.Key(Do.NextPage) : Prompts.Wheel, IsUseful = () => HasBook && book.State.IsOpen },
        To("Shut it", Do.Book, () => HasBook && book.State.IsOpen),
        To("hold: Let your friend read", Do.Book, () => HasBook && book.IsFriendNear),
        To("Read your note", Do.Note, () => notes != null && notes.HasNote),
        To("Tug the chain", Do.Tug, () => stage.Me.Chain != null),
        To("hold: Talk to your friend", Do.Talk, () => Talk.Now != null && Talk.Now.IsListening && Talk.Chosen == Talk.How.Push),
        To("hold: See what you can touch", Do.Focus, () => stage.Me.Told != ""),
        To("Point at it", Do.Point, () => !stage.Partner.enabled),
        To("Be the other one", Do.Body, () => stage.Partner.enabled),
```

OLD
```

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
```
NEW
```

    bool IsHolding => carrying != null && carrying.NameIn(carrying.InHand) != "";
    bool HasBook => book != null && book.IsMine;
    // The first slot with something in it, or -1.
    int Filled => System.Array.FindIndex(slots, s => s.Place.gameObject.activeSelf);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
```

OLD
```
        watch = new Frame(corner, At(2, 1), "");
        Image paper = Paper.Block("Time", corner, At(1, 1) + new Vector2(2f, 0f), new Vector2(HudRules.Slot, 26f), Paper.Sheet);
        time = Paper.Write(paper.transform, "", 18, Vector2.zero, new Vector2(HudRules.Slot, 26f), TextAnchor.MiddleCenter, Paper.Ink);
```
NEW
```
```

OLD
```
        together = new KeyLine("Together", page.transform, new Vector2(0f, TogetherAt), 19);
```
NEW
```
```

OLD
```
        for (int i = 0; i < rows.Length; i++) rows[i] = new KeyLine("Hands", corner, Vector2.zero, 16, 1f);
```
NEW
```
        for (int i = 0; i < rows.Length; i++) rows[i] = new KeyLine("Hands", corner, Vector2.zero, 16, 1f);
        lessons = Lessons();
```

OLD
```
            (carrying, castle) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Moving>());
            (book, notes, escape) = (FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<SecretNotes>(), FindAnyObjectByType<EscapeGame>());
```
NEW
```
            (carrying, book, notes, escape) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<SecretNotes>(), FindAnyObjectByType<EscapeGame>());
```

OLD
```
        float hour = Hour();
        bool isShown = me.HasControl && (carrying != null || hour >= 0f);
        if (corner.gameObject.activeSelf != isShown) corner.gameObject.SetActive(isShown);
        together.Show(isShown && carrying != null ? carrying.Together : "");
        if (!isShown) return;
```
NEW
```
        if (corner.gameObject.activeSelf != me.HasControl) corner.gameObject.SetActive(me.HasControl);
        if (!me.HasControl) return;
```

OLD
```
        ShowTime(hour);
```
NEW
```
```

OLD
```
    // Near the thing itself. It glides along, so that it can be read while somebody moves.
```
NEW
```
    // Near the thing itself. It glides along, so that it can be read while somebody moves. While somebody speaks only the key is left of it.
```

OLD
```
        string line = me.Line != "" ? me.Line : me.Told;
        prompt.Show(line, me.About);
```
NEW
```
        string line = me.Line != "" ? me.Line : me.Told != "" || carrying == null ? me.Told : carrying.Together;
        bool isRead = line == "" || Reading.May(me.Line != "" ? Claim.Prompt : Claim.Hint);
        if (!isRead) line = Prompts.OnlyKeys(line);
        prompt.Show(line, isRead ? me.About : "");
```

OLD
```
        if (carrying != null) ShowCarried();
```
NEW
```
```

OLD
```
            Row(Do.Use, " Flash");
            Row(Keys.IsPad ? Do.NextPage : Do.Slot2, " Next photo");
        }
        if (book != null && book.IsMine)
        {
            if (book.State.IsOpen)
            {
                Row(Do.Book, " Shut the book");
                Line((Keys.IsPad ? Prompts.Key(Do.NextPage) : Prompts.Wheel) + " Turn the page", "page");
            }
            if (book.IsFriendNear) Row(Do.Book, " hold: Give the book");
```
NEW
```
            Row(Prompts.Key(Do.Use) + " Flash", "Flash");
            Row(Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot2) + " Next photo", "Next photo");
```

OLD
```
        if (Keys.Held(Do.Focus)) Row(Do.Point, " Point it out");
        // Not on and off at the edge.
        isTight = stage.Me.Chain != null && (stage.Me.transform.position - stage.Other.transform.position).magnitude > Chain.Length * (isTight ? 0.8f : 0.92f);
        if (isTight) Row(Do.Tug, " Tug the chain");
```
NEW
```
```

OLD
```
    void ShowCarried()
    {
        bool isHolding = carrying.NameIn(carrying.InHand) != "", isCaseFull = carrying.NameInCase != "";
        if (isHolding)
        {
            Row(Do.Put, " Lay down");
            Row(Do.Put, " hold: Throw");
        }
        else
            for (int i = 0; i < slots.Length; i++)
            {
                if (carrying.NameIn(i) == "") continue;
                Row(Keys.IsPad ? Do.NextPage : Do.Slot1 + i, " Take in the hand");
                break;
            }
        if (carrying.HasCase && (isHolding || isCaseFull)) Row(Do.Case, !isCaseFull ? " Into the suitcase" : isHolding ? " Swap with the suitcase" : " Out of the suitcase");
    }

    void Row(Do what, string words) => Line(Prompts.Key(what) + words, what + words);

    void Line(string line, string about)
```
NEW
```
    void Row(string line, string about)
```

OLD
```
        if (row == rows.Length) return;
```
NEW
```
```

OLD
```

    void Teach()
    {
```
NEW
```

    // One at a time. It waits for whatever else there is to read.
    void Teach()
    {
        if (lesson != null && !lesson.IsUseful()) (lesson, untilLesson) = (null, 1f);
        if (lesson != null && !Reading.May(Claim.Lesson))
        {
            // Still the same lesson, so that it does not count as read.
            Row("", lesson.Words);
            return;
        }
```

OLD
```
        if (lesson != null && (untilLesson <= 0f || !IsUseful(lesson.Value.what))) (lesson, untilLesson) = (null, LessonRest);
```
NEW
```
        if (lesson != null && untilLesson <= 0f) (lesson, untilLesson) = (null, lesson.Words == "Walk" ? 1f : LessonRest);
```

OLD
```
            untilLesson = 1f;
            foreach ((Do what, string words) next in Lessons)
            {
                if (!IsUseful(next.what) || !KeyLine.IsNew(next.what + next.words)) continue;
                (lesson, untilLesson) = (next, LessonLasts);
                break;
            }
```
NEW
```
            lesson = System.Array.Find(lessons, l => l.IsUseful() && KeyLine.IsNew(l.Words));
            untilLesson = lesson == null ? 1f : LessonLasts;
```

OLD
```
        if (lesson != null) Row(lesson.Value.what, lesson.Value.words);
    }

    bool IsUseful(Do what) => what switch
    {
        // Somebody needs a hint.
        Do.Focus => stage.Me.Told != "" && !Keys.Held(Do.Focus),
        Do.Body => stage.Partner.enabled,
        Do.Talk => Talk.Now != null && Talk.Now.IsListening && Talk.Chosen == Talk.How.Push,
        Do.Tug => stage.Me.Chain != null && !isTight,
        Do.Note => notes != null && notes.HasNote,
        Do.Book => book != null && book.IsMine && !book.State.IsOpen,
        Do.Point => !stage.Partner.enabled && !Keys.Held(Do.Focus),
        _ => throw new System.ArgumentOutOfRangeException(nameof(what)),
    };

    // Both computers know the step of the story and the clock of the castle, so both watches say the same.
    float Hour()
    {
        if (castle != null) return castle.State.Clock - 12f;
        if (stage.Story == null) return -1f;
        StoryState now = stage.Story.State;
        return HudRules.Hour(stage.gameObject.scene.name, stage.Story is Story ? (int)now.Chapter / (float)Chapter.End : now.Step);
    }

    void ShowTime(float hour)
    {
        bool isKnown = hour >= 0f;
        watch.Place.gameObject.SetActive(isKnown);
        time.transform.parent.gameObject.SetActive(isKnown);
        if (!isKnown) return;
        int minutes = HudRules.Minutes(hour);
        string words = HudRules.Words(minutes);
        watch.Show(words, () => HudThings.Watch(minutes), false, false);
        time.text = words;
```
NEW
```
        if (lesson != null) Row($"{lesson.Keys()} {lesson.Words}", lesson.Words);
```

OLD
```
            slots[i].Place.gameObject.SetActive(hasThings);
            if (!hasThings) continue;
```
NEW
```
            if (!hasThings)
            {
                slots[i].Show("", null, false);
                continue;
            }
```

OLD
```
            slots[i].Show(name, () => HudThings.Draw(name), isHeld, name == "");
```
NEW
```
            slots[i].Show(name, () => HudThings.Draw(name), isHeld);
```

OLD
```
        inCase.Place.gameObject.SetActive(hasCase);
        if (hasCase)
        {
            string name = carrying.NameInCase;
            inCase.Show(name == "" ? "suitcase" : name, () => name == "" ? HudThings.Suitcase() : HudThings.Draw(name), false, name == "");
        }
```
NEW
```
        string packed = hasCase ? carrying.NameInCase : "";
        inCase.Show(packed, () => HudThings.Draw(packed), false);
```

## Assets/Scripts/HudRules.cs

OLD
```
// Where everything in the corner of the screen goes, and what the watch says. No scene, so it can be tried without Unity. The screen is always 720 high.
```
NEW
```
// Where everything in the corner of the screen goes. No scene, so it can be tried without Unity. The screen is always 720 high.
```

OLD
```

    // The hour of the scene, from 0 at noon. The step of the story makes it later. Below 0 there is no watch.
    public static float Hour(string scene, float step) => scene switch
    {
        // Step is how far the chapters of the hall are, from 0 to 1. At six the evening in the castle begins.
        "Hall" => 5.25f + 0.7f * step,
        "Dinner" => 12f + step / 12f,
        "Cellar" => 14.5f + step / 12f,
        "Below" => 15.5f + step / 12f,
        "Escape" => 17f + step / 12f,
        _ => -1f,
    };

    // In whole steps of five minutes, as somebody reads a watch.
    public static int Minutes(float hour) => (int)Math.Floor(hour * 12f + 0.001f) * 5;

    public static string Words(int minutes)
    {
        int hour = minutes / 60 % 12;
        return $"{(hour == 0 ? 12 : hour)}:{minutes % 60:00}";
    }
```
NEW
```
```

## Assets/Scripts/HudThings.cs

OLD
```
    public static Ink[] Suitcase() => Make(Case);

    public static Ink[] Watch(int minutes) => Make(ink => Watch(ink, minutes));

```
NEW
```
```

OLD
```

    static void Case(Ink ink)
    {
        Path(ink, Pale, V(-17f, -14f), V(-17f, 9f), V(17f, 9f), V(17f, -14f), V(-17f, -14f));
        Round(ink, Pale, V(0f, 9f), 7f, 6f, 0f, 180f);
        foreach (float strap in new[] { -10f, 10f }) Path(ink, Pale, V(strap, -14f), V(strap, 9f));
    }

    static void Watch(Ink ink, int minutes)
    {
        const float Size = 17f;
        Vector2 middle = V(0f, -3f);
        Round(ink, Dark, middle, Size, Size);
        Round(ink, Dark, V(0f, 17f), 3f, 3f);
        for (int i = 0; i < 12; i += 3) Path(ink, Dark, middle + Way(i / 12f) * (Size - 4.5f), middle + Way(i / 12f) * (Size - 2f));
        Path(ink, Dark, middle, middle + Way(minutes / 720f) * 7f);
        Path(ink, Red, middle, middle + Way(minutes / 60f) * 11f);
    }

    // Round the clock, from 0 to 1.
    static Vector2 Way(float gone) => V(Mathf.Sin(gone * 2f * Mathf.PI), Mathf.Cos(gone * 2f * Mathf.PI));
```
NEW
```
```

## Assets/Scripts/KeyLine.cs

OLD
```
    const int Lessons = 3;
```
NEW
```
    const int Lessons = 2;
```

## Assets/Scripts/Keys.cs

OLD
```
        return button.displayName;
```
NEW
```
        // A letter is where the keyboard of the player has it. Everything longer would come in the language of Windows.
        return button.device is Keyboard && button.displayName.Length != 1 ? KeyNames.Of(button.name) : button.displayName;
```

## Assets/Scripts/Moving.cs

OLD
```
            (doors[State.Room][State.Port].Widest, doors[State.Room][State.Port].Chained) = (isPeep ? Crack : WideOpen, isPeep ? ". It is on a chain, you can only look" : "");
```
NEW
```
            (doors[State.Room][State.Port].Widest, doors[State.Room][State.Port].Chained) = (isPeep ? Crack : WideOpen, isPeep ? ". This is as far as it goes" : "");
```

OLD
```
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == Ring.Friends ? "Locked. The room of your friends." : "Locked.";
```
NEW
```
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == Ring.Friends ? "Locked. From the outside." : "Locked.";
```

OLD
```
        doors[Ring.Hall][(int)Ring.HallDoor.Right].Answer = $"Dinner is at midnight. It is only {State.Struck - 12}.";
```
NEW
```
        doors[Ring.Hall][(int)Ring.HallDoor.Right].Answer = $"Only {State.Struck - 12}. Dinner is not ready to see you.";
```

## Assets/Scripts/Net/NetNotice.cs

OLD
```
    {
        left -= Time.unscaledDeltaTime;
```
NEW
```
    {
        bool isRead = Reading.May(Claim.News);
        page.gameObject.GetComponent<Canvas>().enabled = isRead;
        if (!isRead) return;
        left -= Time.unscaledDeltaTime;
```

## Assets/Scripts/Net/Session.cs

OLD
```
        else if (Manager.IsServer && NetStage.Now != null) NetNotice.Show("Your friend is here.");
```
NEW
```
        else if (Manager.IsServer && NetStage.Now != null) NetNotice.Show("You have company.");
```

OLD
```
        if (NetStage.Now != null) NetNotice.Show($"Your friend is gone. The computer helps you until they knock again at {Invitation}");
```
NEW
```
        if (NetStage.Now != null) NetNotice.Show($"Your friend has left. They can knock again: {Invitation}");
```

## Assets/Scripts/Prompts.cs

OLD
```

    public static bool IsKey(char sign) => sign == WheelSign || sign >= FirstKey && sign < FirstKey + Keys.Count;
```
NEW
```

    // While there is something more important to read. A line without a key is nothing then.
    public static string OnlyKeys(string line)
    {
        string keys = "";
        foreach (char sign in line) if (IsKey(sign)) keys += sign;
        return keys;
    }

    public static bool IsKey(char sign) => sign == WheelSign || sign >= FirstKey && sign < FirstKey + Keys.Count;
```

## Assets/Scripts/Stage.cs

OLD
```
        if (!isShown) return;
```
NEW
```
        if (!isShown) return;
        Reading.May(Claim.Speech);
```

## Assets/Scripts/Story.cs

OLD
```
    const float FreeTime = 18f, Soonest = 6f, Upstairs = 1.5f;
```
NEW
```
    const float FreeTime = 18f, Soonest = 6f, Upstairs = 1.5f, Echo = 4f;
```

OLD
```
    {
        foreach (Chapter chapter in Enum.GetValues(typeof(Chapter))) Tune.Button($"Time/Chapters/{chapter}", () => Jump(chapter), this);
```
NEW
```
    {
        Forget();
        foreach (Chapter chapter in Enum.GetValues(typeof(Chapter))) Tune.Button($"Time/Chapters/{chapter}", () => Jump(chapter), this);
```

OLD
```
        Say("hall", 0.8f);
```
NEW
```
        // The echo of the doors first.
        yield return new WaitForSeconds(Echo);
        Say("hall", 0f);
```

OLD
```
        Say("lift", 0.7f);
        yield return Quiet();
```
NEW
```
```

OLD
```
        Send(AtCases, NpcAct.Photo, NpcAct.Hips, 3f);
        Say("cases", 0.6f);
        yield return Until(AtCases);
        Say("bell", 0.7f);
        yield return Quiet();
        yield return new WaitForSeconds(0.5f);
```
NEW
```
```

OLD
```
        Say("squats", 0.9f);

```
NEW
```
```

## Assets/Scripts/Talk.cs

OLD
```
            Fail("There is no microphone. The others cannot hear you.");
```
NEW
```
            Fail("No microphone. Nobody hears you.");
```

OLD
```
            Fail("The microphone does not open. Does another program use it?");
```
NEW
```
            Fail("Another program has your microphone.");
```

OLD
```
        if (silent > SilentFor) Problem = "The microphone gives no sound. Muted, or blocked by Windows?";
```
NEW
```
        if (silent > SilentFor) Problem = "Your microphone is silent. Muted, or blocked by Windows?";
```

OLD
```
        string now = isTold ? Problem : "talking";
```
NEW
```
        // The dot says enough.
        string now = isTold && Reading.May(Claim.News) ? Problem : "";
```

## Assets/Scripts/Teller.cs

OLD
```
                if (before <= Warned && waited > Warned && IsQuiet) Say("waiting", 0f);
```
NEW
```
                if (before <= Warned && waited > Warned && IsQuiet) Quip("waiting", 0f);
```

OLD
```
                Say("waiting", 0f);
```
NEW
```
                Quip("waiting", 0f);
```

OLD
```
        if (!MayBeHeard(entry.Who)) return;
```
NEW
```
        if (!MayBeHeard(entry.Who))
        {
            // Nobody answers what nobody heard.
            if (next.Count > 0 && Lines.All[next.Peek().Line] is Lines.Entry answer && answer.Group == entry.Group && answer.Who != entry.Who) next.Dequeue();
            return;
        }
```

OLD
```

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => used.Clear();
```
NEW
```

    // A remark that nobody needs: every way of saying it once in an evening, and then never again.
    void Quip(string group, float gap)
    {
        if (Lines.ByGroup(group).TrueForAll(line => used.Count(u => u.line == line) < Lines.All[line].Ways)) Say(group, gap);
    }

    // At the start of an evening.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    protected static void Forget() => used.Clear();
```

OLD
```
        Say("tugged", 0f);
```
NEW
```
        Quip("tugged", 0f);
```

OLD
```
        Say("heard", 0.8f);
```
NEW
```
        Quip("heard", 0.8f);
```

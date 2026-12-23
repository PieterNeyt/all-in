export function words(after, edit) {
    const castle = (id, group, ...lines) => after('castle', id, group, 'castle', ...lines);
    castle('hour20.1', 'hour20', 'Bro|Nobody told me there was an oven.');
    castle('hour21.1', 'hour21', 'Tourist|That is a compliment! Say thank you!');
    const wall = (group, ...lines) => castle('vent5.2', group, ...lines);
    wall('room0', 'Tourist|Is that the big hall? It sounds so empty!', 'Host|It is not.');
    wall('room2', 'Tourist|Squish, squish! Somebody washed the carpet!', 'Bro|At night? Who washes a carpet at night?', 'Tourist|Somebody with something to wash!');
    wall('room3', 'Bro|Is that a library? Do they have my biography?', 'Tourist|Yes! It is very thin.', 'Bro|Lean, Pip. It is called lean.', 'Host|It has one chapter left.');
    wall('room4', 'Bro|Is it getting smaller in there, or am I growing?', 'Tourist|You are in here with me. You are the same size.', 'Bro|Look again. I did push-ups.');
    wall('room5', 'Tourist|I smell thyme! And bay leaves! What a fancy bath!', 'Bro|Pip. That is not a bath. That is a recipe.', 'Tourist|Then I hope there are potatoes!');
    wall('room6', 'Tourist|So many chairs! I heard them all turn around!', 'Bro|Obviously. I have that effect on furniture.', 'Tourist|But you are in here.', 'Bro|It is a strong effect.');
    wall('room8', 'Tourist|What is that enormous ticking?', 'Bro|My heart. It is huge. Doctors were jealous.', 'Tourist|It sounds late.');
    wall('room9', 'Bro|Is that the gallery? Which wall am I on?', 'Host|None yet. I am still measuring.', 'Bro|Wide, sir. Measure wide.');
    wall('room11', 'Bro|Do you smell that? That is protein.', 'Tourist|I smell candles. And a little bit of shoe.', 'Bro|Shoe is also protein.');
    wall('solved1', 'Tourist|A bell! Did you two win something?', 'Bro|In my gym the bell means you lifted enough.', 'Tourist|When did you hear it?', 'Bro|Any day now.');
    wall('solved2', 'Host|Another candle. You are such bright guests.', 'Bro|I am also bright, sir. In the right light.', 'Host|We will find you one.');
    wall('solved3', 'Bro|That was the last candle! Now you come and get us!', 'Host|First, dinner.', 'Bro|...Pip. He is in our wall.', 'Tourist|I know! I said good night to him.');
    wall('failed1', 'Bro|I heard that. What broke?', 'Tourist|Nothing broke! It only sounded very wrong!', 'Bro|I also sound like that when I do it right.');
    wall('failed2', 'Host|Do try again. Better guests have failed at that.', 'Tourist|And did they learn it in the end?', 'Host|They stopped asking.');
    wall('slow1', 'Tourist|They have been in there so long!', 'Bro|They are resting between sets. Respect it.', 'Tourist|How long do you rest?', 'Bro|Since March.');
    wall('slow2', 'Host|No hurry. The sauce needs another hour.', 'Bro|Sir, what is in the sauce?', 'Host|Nobody you know.');
    wall('loud', 'Bro|Who screamed? That was really high.', 'Tourist|I thought it was you!', 'Bro|Mine are higher.');
    wall('slam', 'Bro|Easy on the doors! Some of us are hiding!', 'Tourist|From what?', 'Bro|From the doors, Pip.');
    wall('carried', 'Tourist|What did you carry just now? It was giggling!', 'Bro|Never carry a thing that giggles. I have a nephew.');

    const table = (id, group, ...lines) => after('dinner', id, group, 'dining', ...lines);
    table('entrance.1', 'entrance', 'Tourist|You came in lying down! So relaxed!', 'Host|Guests who are on time may walk.');
    table('entrance.1', 'sit', 'Tourist|Come and sit! There is nobody on those two plates!', 'Host|Not yet.');
    table('untie.2', 'untie', 'Tourist|My chair has a name on it! It is not mine.', 'Host|It is a second-hand chair.');
    table('saving.1', 'armour', 'Bro|Do not look now. The third saucepan is staring at me.', 'Tourist|That one has no head.', 'Bro|I know what I felt.');
    table('noteating.1', 'noteating', 'Bro|I am not eating either. I am chewing near it.');
    table('eatenall.1', 'eatenall', 'Tourist|Even the bit that waved!');
    table('anychair.1', 'anychair', 'Bro|Not this one. I got it warm. It took all evening.');
    table('toast.1', 'toast', 'Tourist|To us! Wait. Are we the guests or the dinner?', 'Host|Cheers.');
    table('rooms.2', 'rooms', 'Tourist|You got locked in a shower once.', 'Bro|From the inside. Nobody trains for that.');
    table('seat.1', 'seat', 'Tourist|What if somebody sits in the wrong place?', 'Host|Then we try again. I have plenty of chairs.');
    table('seat.1', 'tipped', 'Host|Do put that chair back. Somebody is using it.', 'Tourist|There is nobody on it!', 'Host|Do not say that so loudly.');
    table('seat.1', 'wiped', 'Host|Shoes on the table. We are getting there.', 'Bro|Getting where? Pip. Getting where?');
    table('seat.1', 'tworight', 'Tourist|Two already! You are so good at this!', 'Bro|I loosened them up with my eyes.');
    table('notthatone.1', 'notthatone', 'Tourist|It snores just like you!', 'Bro|I do not snore. I lift in my sleep.');
    table('wrong4.1', 'closer1', 'Bro|He was over there. Pip. He was over there.', 'Tourist|He must really like you!');
    table('wrong4.1', 'closer2', 'Tourist|Now I can see every single tooth!', 'Bro|How many is every?');
    table('permanent.1', 'laid', 'Host|Everybody in their place. I could cry.', 'Bro|Why did my chair just click?');
    table('idle.1', 'idle', 'Host|That is the gravy.');
    table('pee.1', 'pee', 'Host|Do stay. The corridor is longer at night.');
    table('fifth.3', 'pushed', 'Bro|Push from the legs! That is all I know about life.', 'Tourist|It is on your business card.');
    // Shorter: whoever pulls has little more than a second to let go.
    edit('Resources/Parts/rooms2.json', '"text":"There is something behind me. I am going to look.","variants":["Let go for a second. I heard feet."]', '"text":"Behind me! Let go!","variants":["Feet! Let go!","Let go. It is here."]');
}

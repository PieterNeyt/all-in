# All In: het volledige script

Van het menu tot de ontsnapping. Uitleg in het Nederlands, alles wat gezegd wordt in het Engels.

**Zo lees je dit**

- 📌 = letterlijk uit jouw plan of opdracht. 💡 = mijn voorstel voor het verhaal, nog te beslissen. De andere zinnen heb ik nieuw geschreven.
- `welcome.4` = het nummer van een zin. Alles tot en met het vastbinden staat onder datzelfde nummer in `Drafts/Play/lines.json`.
- *of:* = een variant. Het spel kiest er toevallig één.

---

## Het geheim van de host 💡

**De host is zelf een gast.** Ooit boekte hij met zijn beste vriend Gerald één nacht in dit kasteel, ontbijt inbegrepen. Maar het kasteel is een klok die na middernacht terugdraait, dus het wordt er nooit ochtend. Gerald vond de weg naar buiten. De host wilde niet mee, want weggaan voor het ontbijt is onbeleefd. Gerald kwam terug om hem te halen, en is nooit meer vertrokken. Sindsdien speelt de host gastheer om de tijd te doden. Hij gelooft dat het pas ochtend wordt als er één nacht lang op alle negentien stoelen iemand zit. Hij heeft er vijftien. Vanavond komen er vier.

Hij liegt nooit. Elke rare zin van hem is gewoon waar. Bij de eerste ontmoeting zegt hij het al, en iedereen lacht: "Oh, I am only here for one night."

| Waar | Hint |
|---|---|
| Menu | "19, one night." Er staat geen euroteken bij |
| Hal | Hij telt de gasten: "Fifteen, and four." |
| Overal | Bij het woord ontbijt valt zijn glimlach even weg |
| Slaapkamer | In de kast waardoor hij vertrekt: een koffertje met het label "1 night" |
| Rondlopen | Om zeven uur: "That is the wrong seven." |
| Galerij | Een oude vakantiefoto in een lijst: "Gerald and friend. One night." |
| Eetzaal | Hij eet niet: "I am saving myself for breakfast." |
| Onder tafel | Zijn schoenen wijzen naar de voordeur |
| Kelder | Het gastenboek: zeventien namen en twee lege lijnen |

## Gerald en zijn waarschuwing 💡

"So fun! I never left!" betekent drie dingen, en ze kloppen alle drie:

1. **Wat iedereen denkt:** hij vond het zo leuk dat hij bleef.  
2. **De waarschuwing:** neem in de gangen onder het kasteel nooit de linkerkant. *Never left.* De host leest alle reviews, dus Gerald moest het verstoppen.  
3. **Wat de gym bro in de film als grap zegt:** "That is loyalty." Het is waar. Gerald ging terug voor zijn vriend.

De oplossing van de laatste puzzel zit dus al in de eerste halve minuut van het spel.

## De grappen die terugkomen

| Grap | Begin | Einde |
|---|---|---|
| Negentien euro | De nerd, in de film | "It never said euros." Het is het aantal gasten |
| "I never left" | De review | De weg naar buiten, en trouw |
| Het ontbijt | "From seven. Everybody says so." | De allerlaatste scène |
| De koffer | "Contingencies." | Vier boterhammen met vier namen |
| De weddenschappen van de bro | Hij verliest en telt vals: "Six. Seven. Ten." | Honderd streepjes, geen enkel overgeslagen |
| "Get behind me" | Hij zegt het en staat zelf achteraan | Eén keer staat hij echt vooraan |
| De deur op slot | "Bro. It is locked. Bro?" | "Bro. It is open. Bro?" |
| Vierhonderd foto's | De toerist staat er zelf nooit op | Nu wel |
| Barnaby | Alleen de host kent zijn echte naam | De nerd wist het al die tijd |
| Het rukje aan de ketting (toets R) | Pesten | Iemand trekt, en het is niet je vriend |
| "Are we there yet?" | De eerste zin van het spel | De laatste zin van het spel |

## De stemmen

- **The host:** kort en beleefd, nooit een uitroepteken. Hij dreigt nooit. Hij geeft gewoon antwoord, en dat is het probleem. Hij praat over gasten alsof het eten is.
- **The gym bro (Barnaby 💡):** flirt met alles wat niet kan weglopen, en verliest altijd. Hoort in alles iets dubbels. Hoe banger, hoe luider. Hij flirt nooit met zijn vrienden en nooit met het portret van het kind. De grap gaat altijd over hem.
- **The tiny tourist (Pip 💡):** meent alles. Hoe erger het is, hoe mooier de foto.
- **The IT nerd (Desmond 💡):** droog, één feit per zin. Heeft altijd gelijk.
- **The big one (Otto 💡):** traag en rustig. Denkt aan eten, en zegt zo per ongeluk de waarheid.
- Alle vier zijn ze volwassen, rond de dertig.

**Grappig én eng**  
1. Vlak voor iets engs stopt de grap. Twee tot vier seconden niets, enkel de klok.  
2. Niemand legt een grap uit en niemand lacht erom.  
3. Tot het diner komt er elke halve minuut iets grappigs. Daarna steeds minder. Na de kelder komen er geen nieuwe grappen meer, enkel oude die terugkeren.

**De twee spelers praten zelf.** De nerd en de big one krijgen dus weinig zinnen, gemerkt met 🎧. Zo'n zin komt pas als beide spelers drie seconden zwijgen, en vervalt als dat niet snel genoeg lukt. Het verhaal klopt ook zonder. De NPC's beginnen geen los praatje terwijl een speler praat.

---

# DEEL 1: van het menu tot het vastbinden

*Dit wordt nu gebouwd en is het meest uitgewerkt.* De zinnen van één groep komen na elkaar, in deze volgorde.

## 0. Het menu

**Waar:** het bord met planken aan het hek van het kasteel. Een kraai zit bij wat je kiest. 💡 Onder de planken hangt de advertentie, half losgewaaid:

> **COZY CASTLE** ★★★★★ (1 review)  
> *"So fun! I never left!"* Gerald  
> 19, one night. Breakfast included.

💡 Achter één verlicht raam hoor je heel zacht de host. Elke zin komt één keer per bezoek, zodat het nooit in de weg zit.

**Je opent zelf een spel voor twee (je bent dus "host"):**

- **HOST:** "That position is taken." `menu.host.1`

**Je gaat naar het spel van een vriend:**

- **HOST:** "Your friend is expecting you. So am I." `menu.join.1`

**De tweede speler komt erbij, of valt weg:**

- **HOST:** "Two of you. A proper portion." `menu.joined.1`
- **HOST:** "One of you left. We do not say that word here." `menu.dropped.1`

**Je speelt alleen, met de computer als tweede:**

- **HOST:** "Alone? No, no. I will find you somebody." `menu.alone.1`

**Je zet het beeld helderder, of het geluid stiller:**

- **HOST:** "Brighter will not help." `menu.bright.1`
- **HOST:** "Quieter. Then you will not hear me knock." `menu.quiet.1`

**Je doet een minuut niets, en daarna nog een minuut:**

- **HOST:** "Take your time. I took mine." `menu.idle.1`
- **HOST:** "You are still here. That is how it starts." `menu.idlelong.1`

**Je wilt stoppen.** Dat werkt altijd meteen, de zin klinkt terwijl het beeld zwart wordt.

- **HOST:** "Leaving? But breakfast is included." `menu.quit.1`
  - *of:* "Check-out is at eleven. It is never eleven."

**Je komt na een spel terug in het menu:**

- **HOST:** "You came back. Gerald never had to." `menu.back.1`

**Laadscherm: "House rules"** (één regel per keer, enkel tekst)

- *Rooms may move. Guests may not.*
- *Please do not feed Gerald.*
- *Breakfast is from seven. Please do not ask which.*
- *Lost? Ask Gerald. He knew the way.*

Dan speelt de film, zoals hij nu is.

---

## 1. De grote hal

**Waar:** de inkomhal. De deur is net achter jullie dichtgevallen. Eerst donker, dan komen de kaarsen op.  
**Wat de spelers doen:** rondkijken en leren lopen.  
**Wat ze zien:** een hal die groter is dan het kasteel. De bro test de deur, de toerist fotografeert.  
**Als je niets doet:** het gesprek loopt vanzelf door.

### De vrienden onder elkaar
*De echo van de deur duurt te lang.*

- **BRO:** "Okay. Cosy." `hall.1`
- **TOURIST:** "It has its own weather!" *(stof dwarrelt neer)* `hall.2`
- **BRO:** "Way bigger than it looked. I get that a lot." `hall.3`
- **TOURIST:** "From who?" `hall.4`
- **BRO:** "...Around." `hall.5`
- **BRO:** "Ten squats says that door still opens." *(gerammel, niets)* `hall.6`
- **BRO:** "...Ten squats." `hall.7`
- **BRO:** "Six. Seven. Ten." *(hij zakt drie keer door zijn knieën)* `hall.8`
- **TOURIST:** "You skipped two." `hall.9`
- **BRO:** "That is called muscle confusion." `hall.10`
- **BRO:** "Twenty squats says we are alone in here." *(met zijn rug naar de trap)* `hall.11`

### De host is er al
*Drie seconden niets. Alle kaarsen buigen één kant op. Wie zich omdraait, ziet hem onderaan de trap staan, handen gevouwen. Niemand zag hem komen.*

- **HOST:** "That will be twenty." `welcome.1`
- **BRO:** "AAAAH!" *(heel hoog)* `welcome.2`
- **BRO:** "That was the door." `welcome.3`
- **TOURIST:** "The door is over there." `welcome.4`
- **HOST:** "Desmond. Otto. Pip." *(een knikje naar elk, telkens juist)* `welcome.5`
- **HOST:** "And Barnaby." `welcome.6`
- **TOURIST:** "Who is Barnaby?" `welcome.7`
- **BRO:** "No idea. Strong name, though." `welcome.8`
- **HOST:** "Fifteen, and four. How lovely." *(zijn vinger gaat langs de vrienden)* `welcome.9`
- **TOURIST:** "Have you worked here long?" `welcome.10`
- **HOST:** "Oh, I am only here for one night." `welcome.11`
- **TOURIST:** "Us too!" `welcome.12`
- **HOST:** "Two rooms, in pairs. You portion so nicely." `welcome.13`
- **HOST:** "This way. Please touch nothing that is breathing." `welcome.14`

**Een extra zin voor de nerd**, na het gesprek:

- **NERD:** "I only gave you one name." 🎧 `extra.names.1`
- **HOST:** "Yes. The others took a little digging." `extra.names.2`

---

## 2. De trap op

**Waar:** de grote trap, langs de portretten en de grote klok.  
**Wat je doet:** achter de host aan lopen. Hij gaat altijd even snel, zonder te beginnen of te stoppen, en draait zich om zoals een poppetje op een muziekdoos. Blijf je achter, dan wacht hij.

*Bij de oudtante. Haar ogen draaien langzaam van de bro weg.*

- **HOST:** "The great-aunt. Nine times a widow." `stairs.1`
- **BRO:** "So you are saying there is an opening." `stairs.2`
- **TOURIST:** "She looked away!" `stairs.3`
- **BRO:** "Playing hard to get." `stairs.4`
- **HOST:** "No." `stairs.5`

*Bij de man zonder mond.*

- **HOST:** "This gentleman wanted to leave before breakfast." `stairs.6`
- **TOURIST:** "And did he?" `stairs.7`
- **HOST:** "He has never complained." `stairs.8`

*Bij een lege lijst 💡. Pip staat ervoor en past er precies in.*

- **TOURIST:** "This one is empty! Who is it for?" `stairs.9`
- **HOST:** "Whoever holds still." `stairs.10`

*Bij de grote klok. Even enkel getik. De grote wijzer gaat één tik terug.*

- **BRO:** "Bro. That is a massive clock." `stairs.11`
- **TOURIST:** "Careful how you say that." `stairs.12`
- **TOURIST:** "It is going backwards!" `stairs.13`
- **HOST:** "Only when it has to." `stairs.14`

---

## 3. De eetzaal en de gang

### De dichte deur
*De host wijst zonder te kijken. Pip hangt met één oog voor het sleutelgat.*

- **HOST:** "Dinner, later." 📌 `dining.1`
- **TOURIST:** "I can see nineteen chairs!" `dining.2`
- **HOST:** "You count beautifully." `dining.3`

**Een extra zin voor de big one:**

- **BIG ONE:** "What are we having?" 🎧 `extra.menu.1`
- **HOST:** "You will be the first to know." `extra.menu.2`

### De gang
*Diepe krassen in de vloer. Het behang sluit niet aan. De host steekt een hand uit naar de koffer. De nerd trekt hem vanzelf tegen zich aan.*

- **HOST:** "May I take your case, Desmond?" `corridor.1`
- **HOST:** "No. You will want it later." `corridor.2`
- **BRO:** "What is even in there?" `corridor.3`
- **NERD:** "Contingencies." `corridor.4`
- **BRO:** "Kinky." `corridor.5`
- **TOURIST:** "What made all these scratches?" `corridor.6`
- **HOST:** "Housekeeping." `corridor.7`

*Ver weg schuift steen over steen. De lampen trillen.*

- **BRO:** "Did that wall just move?" `corridor.8`
- **HOST:** "Walls do not move, Barnaby. Rooms do." `corridor.9`

**De bro flirt met de host. Eén keer in het hele spel.** Hij leunt met een hand tegen de muur.

- **BRO:** "So. Do you come with the room?" `corridor.10`

*De host draait alleen zijn hoofd. Vier seconden.*

- **HOST:** "I come with every room." `corridor.11`
- **BRO:** "...Cool." `corridor.12`
- **HOST:** "Nobody ever asks. I shall seat you beside me." `corridor.13`

*Vanaf nu loopt de bro zo dat er altijd iemand tussen hem en de host zit.*

**Een extra zin voor de nerd:**

- **NERD:** "Where are the fire exits?" 🎧 `extra.exits.1`
- **HOST:** "If you find one, do tell me." `extra.exits.2`

---

## 4. De kamer van de vrienden

**Waar:** een nette kamer, twee bedden, een hoge spiegel. De spelers blijven aan de drempel.

- **HOST:** "Barnaby. Pip. This one has been waiting for you." `friends.1`
- **TOURIST:** "Ooh! A mint on my pillow!" *(kraak, Pip kauwt al)* `friends.2`
- **HOST:** "That is not a mint." `friends.3`
- **TOURIST:** "It is a bit chalky." `friends.4`
- **HOST:** "He will want that back." `friends.5`
- **TOURIST:** "And is breakfast really included?" `friends.6`

*Zijn glimlach valt weg. Vier seconden niets. De klok slaat een tik over.*

- **HOST:** "Breakfast." `friends.7`
- **HOST:** "From seven. Everybody says so." *(de glimlach is terug)* `friends.8`

*De bro komt naar de drempel, ernstig.*

- **BRO:** "If anything happens, you get behind me." `friends.9`

*Er kraakt iets. Hij staat meteen achter Pip.*

- **TOURIST:** "You are behind me." `friends.10`
- **BRO:** "I am guarding the back." `friends.11`

*De deur valt vanzelf dicht. Eén slot. Nog een. Nog vijf. Stilte. De klink gaat op en neer.*

- **BRO:** "Bro. It is locked. Bro?" 📌 `banging.1`
- **HOST:** "Old doors." `banging.2`
- **BRO:** "Ten squats says somebody opens this!" *(gedempt)* `banging.3`
- **BRO:** "...One. Two. Ten." *(gedempt)* `banging.4`
- **HOST:** "Exercise. It keeps them firm." `banging.5`

**Als je twaalf seconden aan de deur blijft staan** 💡, hoor je hen fluisteren:

- **BRO:** "Are they still there?" *(gedempt)* `extra.listen.1`
- **TOURIST:** "Yes. I can hear breathing at the door." *(gedempt)* `extra.listen.2`
- **BRO:** "That is you, Pip." *(gedempt)* `extra.listen.3`
- **TOURIST:** "I am over here." *(gedempt)* `extra.listen.4`

*Daarna zeggen ze een hele tijd niets meer.*

**Als je klopt of aan de klink trekt:**

- **BRO:** "Say something only a bro would know!" *(gedempt)* `extra.knock.1`
  - *of:* "Is that you, bro? Or is that... him?"
  - *of:* "We are totally fine! Please hurry!"
- **TOURIST:** "Do not worry! There is a second mint!" *(gedempt)* `extra.knockagain.1`

---

## 5. De slaapkamer

**Waar:** een veel te hoge kamer met één enorm hemelbed, een kast en een klein toilet.  
**Wat je voelt:** er is niemand meer die de stilte vult. Eerst tien seconden enkel voetstappen.

- **HOST:** "Your room. One bed." `bed.1`
- **HOST:** "The pillow is still warm." `bed.2`
- **HOST:** "One of you takes the left side. Gerald never did." `bed.3`
- **HOST:** "You must be tender after such a long drive." 📌 `bed.4`

**Een extra zin voor de nerd, bij het bed:**

- **NERD:** "We booked two beds." 🎧 `extra.bed.1`
- **HOST:** "You will not need the second one." `extra.bed.2`

**Als je iets aanraakt** 💡 (naast de vaste zinnen in hoofdstuk 6):

- **HOST:** "Please do not bounce. You will bruise." `extra.jumpbed.1`
- **HOST:** "The view is painted. The man in it is not." `extra.window.1`
- **HOST:** "Please do not unblock it. He is finally resting." `extra.toilet.1`
- **HOST:** "That one is my way out." *(gaat pas open als hij weg is)* `extra.wardrobe.1`

### Alleen rondlopen is gevaarlijk
*De host staat ineens tussen jullie in. Het licht zakt. Vanaf hier niets grappigs, behalve wat hij zelf meent.*

- **HOST:** "It is very dangerous to wander alone." 📌 `alone.1`
- **HOST:** "So nobody does." `alone.2`

### De ketting
*Van achter zijn rug komt een ketting. Ze is al warm. Jullie kunnen niet bewegen. Klik. Klik. Hij glimlacht en kijkt niet naar zijn handen.*

- **HOST:** "Wrists, please." `tie.1`
  - *of:* "Hold still. Lovely."

*Hij trekt één keer, te hard. Jullie beelden schokken naar elkaar toe.*

- **HOST:** "There. Now you can only get lost together." `tight.1`
  - *of:* "Too tight? Good. You will settle into it."

### Het afscheid

- **HOST:** "Dinner is at midnight. Please be on time." 📌 `dinner.1`
- **HOST:** "Nobody is late. Some are fetched." `dinner.2`
- **HOST:** "I will see myself out." `dinner.3`

*Hij blijft staan. Zolang iemand kijkt, beweegt hij niet. Kijk je weg, dan is hij er niet meer. De deur van de kast wiegt nog even na 💡.*

**Als je de kast opendoet:** er hangen elf dezelfde uniformen. Onderaan staat een oud koffertje met een label: *1 night.* Er tikt een wekker in.

- **BIG ONE:** "He packed light." 🎧 `extra.packed.1`

### Het rukje (toets R)
Vanaf nu kun je elkaar een klein rukje geven aan de ketting. Handig om iets aan te wijzen, maar vooral om te pesten. De computerspeler kijkt naar je om en trekt na drie rukjes terug.

*Is de host in de buurt, of achter een rooster in de muur, dan zegt hij er af en toe iets van:*

- **HOST:** "Please do not play with the other guest." `tugged.1`
  - *of:* "Gently. That one is attached."
  - *of:* "If it comes off, you carry it."
  - *of:* "Yes, yes. He is still there. For now."
  - *of:* "You pull, he looks. Every night the same."
  - *of:* "Do not worry. It holds. It has held better."

*De vrienden zien jullie ketting pas aan de deur van de eetzaal:*

- **BRO:** "A chain? On the first night? Respect." `npc.bro.tug.1`
- **BRO:** "I leave you alone for one evening." `npc.bro.tug.2`
- **BRO:** "Do not stop on my account. I am taking notes." `npc.bro.tug.3`
- **TOURIST:** "Oh, you are attached now! Congratulations!" `npc.tourist.tug.1`
- **TOURIST:** "Do it again! I missed it! One, two..." `npc.tourist.tug.2`
- **TOURIST:** "We only got mints." `npc.tourist.tug.3`

*De klok slaat zes. Ver weg schuift steen. De deur gaat open op een gang die daarnet anders was.* **Einde van deel 1.**

---

## 6. Wat de host zegt als jij iets raars doet

Elke zin hoogstens één keer, en pas als hij klaar is met zijn vorige.

**Je blijft achter:**

- **HOST:** "Do keep up. The corridor will not wait." `waiting.1`
  - *of:* "One of you is missing. That is early."
  - *of:* "No hurry. You are not going anywhere."

**Jullie staan te ver uit elkaar om vast te binden:**

- **HOST:** "Closer together, please. Like spoons." `together.1`
  - *of:* "A little closer. I only brought the one."

**Je blijft hem aankijken:**

- **HOST:** "You may blink. I will do the watching." `stare.1`
  - *of:* "There is nothing behind me. Please do not check."
  - *of:* "You have kind eyes. Both of them."

**Je luidt de bel:**

- **HOST:** "You rang. I was already standing here." `rangbell.1`
  - *of:* "You rang the bell. Now it knows you."

**Je probeert de voordeur:**

- **HOST:** "You tried the door. It is only for coming in." `trieddoor.1`
  - *of:* "You tried the door. Gerald was fond of it too."

**Je bukt:**

- **HOST:** "Crouching already? That is for later." `crouched.1`
  - *of:* "You made yourself smaller. You will be done sooner."

**Je kijkt onder het bed:**

- **HOST:** "You looked under the bed. Good. Very thorough." 📌 `lookedunderbed.1`
  - *of:* "You looked under the bed. He moved out yesterday."

---

## 7. Losse praatjes van de bro en de toerist

Voor als ze vrij rondlopen, in de hal en later in het spel. Elke zin komt hoogstens één keer per spel. Een regel met → is het antwoord van de ander op precies die zin.

**Een portret**

- **BRO:** "I like older women. This one is four hundred." `npc.bro.look.portrait.1`
- **BRO:** "She follows me with her eyes. They all do." `npc.bro.look.portrait.2`
  - → **TOURIST:** "She is watching the door, I think." `npc.tourist.answer.1`
- **TOURIST:** "Smile! Oh. You already were." `npc.tourist.look.portrait.1`
- **TOURIST:** "He painted himself. While screaming. So talented!" `npc.tourist.look.portrait.2`
- **BRO:** "She blinked. I panicked. Classic first date." `npc.bro.scared.portrait.1`
- **BRO:** "Okay, she has a husband. He is behind her." `npc.bro.scared.portrait.2`
- **BRO:** "I was not running. I gave her space." `npc.bro.scared.portrait.3`

**Een harnas**

- **BRO:** "Nice helmet. You guard here often?" `npc.bro.look.armour.1`
- **BRO:** "Strong, silent, never leaves the house. Marry me." `npc.bro.look.armour.2`
- **TOURIST:** "There is somebody in it! Such commitment!" `npc.tourist.look.armour.1`
- **TOURIST:** "He is holding his sword for me. So polite!" `npc.tourist.look.armour.2`
  - → **BRO:** "He is holding it at you, Pip." `npc.bro.answer.1`
- **BRO:** "Dumped by a saucepan." `npc.bro.scared.armour.1`
- **BRO:** "It said no. It has no mouth, and it said no." `npc.bro.scared.armour.2`
- **BRO:** "He flexed back. I am not ready for that." `npc.bro.scared.armour.3`

**De spiegel**

- **BRO:** "Look at this guy. Every single time." `npc.bro.look.mirror.1`
- **BRO:** "Finally. Somebody on my level." `npc.bro.look.mirror.2`
- **TOURIST:** "I never show up in mirrors here. Bad lighting!" `npc.tourist.look.mirror.1`
- **TOURIST:** "Your reflection is waving! Wave back!" `npc.tourist.look.mirror.2`
  - → **BRO:** "I am not waving, Pip." `npc.bro.answer.2`
- **BRO:** "He held it longer than me." `npc.bro.scared.mirror.1`
- **BRO:** "He winked first. I never let them wink first." `npc.bro.scared.mirror.2`
- **BRO:** "Even I am out of my league." `npc.bro.scared.mirror.3`

**Het standbeeld**

- **BRO:** "Ice cold. I can work with that." `npc.bro.look.statue.1`
  - → **TOURIST:** "I think that is a duke." `npc.tourist.answer.2`
  - → **BRO:** "I can work with that." `npc.bro.answer.3`
- **BRO:** "It turned its back on me. Message received." `npc.bro.look.statue.2`
- **BRO:** "It moved. Fine. We both moved." `npc.bro.scared.statue.1`
- **BRO:** "Cold hands. Do not ask how I know." `npc.bro.scared.statue.2`
- **BRO:** "I got ghosted by a rock." `npc.bro.scared.statue.3`
- **TOURIST:** "Look, it has fingernails! Real ones!" `npc.tourist.look.statue.1`
- **TOURIST:** "It moved for the photo. Now it is blurry." `npc.tourist.look.statue.2`

**Een klok**

- **BRO:** "Does not stop, makes noise all night. Relatable." `npc.bro.look.clock.1`
  - → **TOURIST:** "You told me you snore." `npc.tourist.answer.3`
- **BRO:** "Bro, it ticks when I breathe. Stop it." `npc.bro.look.clock.2`
- **TOURIST:** "It has eyelashes! What a detail!" `npc.tourist.look.clock.1`
- **TOURIST:** "It says yesterday. How charming!" `npc.tourist.look.clock.2`

**Een stoel**

- **BRO:** "That chair is staring at me. Get in line, chair." `npc.bro.look.chair.1`
- **BRO:** "I like my chairs like me. Well built and empty." `npc.bro.look.chair.2`
- **TOURIST:** "Still warm! Somebody just loved this chair." `npc.tourist.look.chair.1`
- **TOURIST:** "This chair has a name on it. It is mine!" `npc.tourist.look.chair.2`
  - → **BRO:** "Do not sit down. Pip. Do not sit." `npc.bro.answer.4`

**Een boek**

- **TOURIST:** "The guest book! "Never left. Never left. NEVER LEFT."" `npc.tourist.look.book.1`
  - → **BRO:** "Loyal king." `npc.bro.answer.5`
- **TOURIST:** "Everybody checked in. Nobody checked out. Great reviews!" `npc.tourist.look.book.2`
- **BRO:** "Is this the kind with pictures?" `npc.bro.look.book.1`
- **BRO:** "It has my name in it. My real one." `npc.bro.look.book.2`

**Eten**

- **BRO:** "How many grams of protein is a candle?" `npc.bro.look.food.1`
- **BRO:** "I do not eat after eight. Or after screaming." `npc.bro.look.food.2`
- **TOURIST:** "This bread is older than me. I had two." `npc.tourist.look.food.1`
- **TOURIST:** "The soup looked up! So fresh!" `npc.tourist.look.food.2`

**Een bed**

- **BRO:** "A bed like that, and I share it with Pip's luggage." `npc.bro.look.bed.1`
- **BRO:** "Twenty squats says there is nobody under it." `npc.bro.look.bed.2`
  - → **TOURIST:** "He says hello." `npc.tourist.answer.4`
- **TOURIST:** "The blanket is breathing. That is quality wool." `npc.tourist.look.bed.1`
- **TOURIST:** "They already made my shape in the mattress!" `npc.tourist.look.bed.2`

**Een bad**

- **BRO:** "Big enough for two. Story of my empty bath." `npc.bro.look.bath.1`
- **BRO:** "I would get in, but something is already in." `npc.bro.look.bath.2`
- **TOURIST:** "Bay leaves in the bath! So luxurious!" `npc.tourist.look.bath.1`
- **TOURIST:** "It is filling up by itself. What a service!" `npc.tourist.look.bath.2`

**Een raam**

- **BRO:** "There is a handsome guy out there. Wait. No." `npc.bro.look.window.1`
- **BRO:** "This window is painted shut. And painted open." `npc.bro.look.window.2`
- **TOURIST:** "Our van is waving. No. Somebody in our van." `npc.tourist.look.window.1`
- **TOURIST:** "The moon is on a string! Handmade!" `npc.tourist.look.window.2`

**Een deur**

- **BRO:** "Ten squats says it is a pull." `npc.bro.look.door.1`
  - → **TOURIST:** "It is a wall." `npc.tourist.answer.5`
- **BRO:** "I knock. Something knocks back. I respect that." `npc.bro.look.door.2`
- **TOURIST:** "Somebody scratched a lovely pattern on this side." `npc.tourist.look.door.1`
- **TOURIST:** "A door with seven locks! They must feel so safe." `npc.tourist.look.door.2`

**Een tapijt**

- **BRO:** "Nobody lift that. I have seen movies." `npc.bro.look.carpet.1`
- **BRO:** "Soft, red, walked all over. I feel you, carpet." `npc.bro.look.carpet.2`
- **TOURIST:** "The stain is part of the pattern. I hope." `npc.tourist.look.carpet.1`
- **TOURIST:** "Something ran under it. A cat! A flat cat!" `npc.tourist.look.carpet.2`

**Iets zwaars**

- **BRO:** "Hello, gorgeous. What do you weigh?" `npc.bro.look.heavy.1`
- **BRO:** "I lift this on Tuesdays. Today is not Tuesday." `npc.bro.look.heavy.2`
- **TOURIST:** "There is a tiny knock coming from inside. Cute!" `npc.tourist.look.heavy.1`
- **TOURIST:** "I sat on it. It said "occupied"." `npc.tourist.look.heavy.2`
- **BRO:** "It is not heavy. It is stubborn." `npc.bro.play.lift.1`
- **BRO:** "I felt it move. That was my back." `npc.bro.play.lift.2`
- **BRO:** "I loosened it for the next guy." `npc.bro.play.lift.3`

**Een kaars**

- **BRO:** "That candle winked at me. I still got it." `npc.bro.look.candle.1`
- **BRO:** "Candlelight. Do not get ideas, castle." `npc.bro.look.candle.2`
- **TOURIST:** "It leans to whoever is next. How sweet!" `npc.tourist.look.candle.1`
  - → **BRO:** "Next for what? Pip. Next for what?" `npc.bro.answer.6`
- **TOURIST:** "There are fingerprints in the wax. Six on one hand!" `npc.tourist.look.candle.2`

**Uit verveling**

- **BRO:** "Eight. Nine. A hundred." `npc.bro.play.squats.1`
- **BRO:** "The floor went down with me. Good partner." `npc.bro.play.squats.2`
- **BRO:** "Something in the wall was counting along." `npc.bro.play.squats.3`
- **TOURIST:** "The waiter is in every picture. So attentive!" `npc.tourist.play.pictures.1`
- **TOURIST:** "In this one we are five. Lovely group!" `npc.tourist.play.pictures.2`
- **TOURIST:** "I am never in the picture. Somebody has to take it." `npc.tourist.play.pictures.3`
- **BRO:** "I yelled "bro". The echo said "please"." `npc.bro.idle.1`
- **BRO:** "I am not scared. This is my resting heart rate." `npc.bro.idle.2`
- **BRO:** "Why does he smile like that?" `npc.bro.idle.3`
  - → **TOURIST:** "Good dental plan." `npc.tourist.answer.6`
  - → **BRO:** "For how many people?" `npc.bro.answer.7`
- **TOURIST:** "Everything is so dead here. I love it." `npc.tourist.idle.1`
- **TOURIST:** "Cobwebs! And all of them handmade!" `npc.tourist.idle.2`
- **TOURIST:** "Four hundred and six. That one is mostly teeth." `npc.tourist.idle.3`

**Kort antwoord op wat dan ook**

- **BRO:** "Pip. No." `npc.bro.reply.1`
- **BRO:** "That is not better." `npc.bro.reply.2`
- **BRO:** "I hate that." `npc.bro.reply.3`
- **BRO:** "Bro." `npc.bro.reply.4`
- **BRO:** "Say that again, slower." `npc.bro.reply.5`
- **TOURIST:** "Isn't it wonderful?" `npc.tourist.reply.1`
- **TOURIST:** "I got that on camera!" `npc.tourist.reply.2`
- **TOURIST:** "Five stars!" `npc.tourist.reply.3`
- **TOURIST:** "You sound pale." `npc.tourist.reply.4`
- **TOURIST:** "So authentic!" `npc.tourist.reply.5`

**Een nieuwe plek**

- **BRO:** "I will go first. After you." `npc.bro.room.enter.1`
- **TOURIST:** "Another one! It was not here before!" `npc.tourist.room.enter.1`
- **BRO:** "Long, dark, going nowhere. Like my dating life." `npc.bro.corridor.enter.1`
- **BRO:** "I walk in the middle. Purely tactical." `npc.bro.corridor.enter.2`
- **TOURIST:** "The wallpaper is damp. And warm! Heated wallpaper!" `npc.tourist.corridor.enter.1`
- **TOURIST:** "This corridor is shorter than on the way in!" `npc.tourist.corridor.enter.2`

**Een geluid**

- **BRO:** "That was my knee. Please let it be my knee." `npc.bro.sound.knock.1`
- **BRO:** "If that is room service, I am not decent." `npc.bro.sound.knock.2`
- **TOURIST:** "Come in! Oh. It is already in." `npc.tourist.sound.knock.1`
- **TOURIST:** "It knocks in the rhythm of my name!" `npc.tourist.sound.knock.2`
- **BRO:** "I did not jump. That was cardio." `npc.bro.sound.bang.1`
- **BRO:** "Nobody saw that. Nobody heard that. Good." `npc.bro.sound.bang.2`
- **TOURIST:** "The house says hello!" `npc.tourist.sound.bang.1`
- **TOURIST:** "Another door that stays shut. So private!" `npc.tourist.sound.bang.2`
- **BRO:** "That was not me. That was deeper than me." `npc.bro.sound.scream.1`
- **TOURIST:** "Live music!" `npc.tourist.sound.scream.1`
- **BRO:** "Every time it strikes, I remember an ex." `npc.bro.sound.clock.1`
- **BRO:** "Is it that late? It was that late before." `npc.bro.sound.clock.2`
- **TOURIST:** "I counted one too many. A bonus hour!" `npc.tourist.sound.clock.1`
- **TOURIST:** "It is getting earlier! More holiday!" `npc.tourist.sound.clock.2`
- **BRO:** "I always said I make the earth move. I lied." `npc.bro.sound.stone.1`
- **BRO:** "Bro. That room was over there. That room was over there." `npc.bro.sound.stone.2`
- **TOURIST:** "The house is stretching! It is waking up!" `npc.tourist.sound.stone.1`
- **TOURIST:** "Free ride!" `npc.tourist.sound.stone.2`

**De host**

- **BRO:** "Personal space, sir. I know what I said." `npc.bro.host.near.1`
- **BRO:** "He smells like Sunday lunch." `npc.bro.host.near.2`
- **TOURIST:** "You have such cold breath! Refreshing!" `npc.tourist.host.near.1`
- **TOURIST:** "One more photo? You are in it anyway." `npc.tourist.host.near.2`
- **BRO:** "He was right there. Why is that worse?" `npc.bro.host.gone.1`
- **TOURIST:** "He leaves like a magician!" `npc.tourist.host.gone.1`

**De speler**

- **BRO:** "Careful. This is all load-bearing." `npc.bro.player.bump.1`
- **BRO:** "Warn a guy. I nearly hit you. With a scream." `npc.bro.player.bump.2`
- **TOURIST:** "Oh! You are warm. Nothing else here is." `npc.tourist.player.bump.1`
- **TOURIST:** "No pushing! There is castle enough for everybody!" `npc.tourist.player.bump.2`
- **BRO:** "What? Do I have fear on my face?" `npc.bro.player.stare.1`
- **BRO:** "If I go missing, delete my search history." `npc.bro.player.stare.2`
- **TOURIST:** "Hold that face! Perfect. You look terrified." `npc.tourist.player.stare.1`
- **TOURIST:** "Why are you looking behind me?" `npc.tourist.player.stare.2`

**Kwijt en terug**

- **BRO:** "Never leave me alone. With Pip. Never leave me." `npc.bro.follow.lost.1`
- **BRO:** "I was not lost. I was scouting. Loudly." `npc.bro.follow.lost.2`
- **TOURIST:** "I talked to you the whole time. Who was that?" `npc.tourist.follow.lost.1`
- **TOURIST:** "Wait for me! No, not you." `npc.tourist.follow.lost.2`
- **BRO:** "Wrong way. There was a wall. It was new." `npc.bro.mistake.back.1`
- **BRO:** "I meant to do that. I was checking the dark." `npc.bro.mistake.back.2`
- **TOURIST:** "There is another you down there. Very quiet!" `npc.tourist.mistake.back.1`
- **TOURIST:** "That way was lovely, but it stopped." `npc.tourist.mistake.back.2`
- **BRO:** "Rest day. Rest night. Rest in... no." `npc.bro.sit.down.1`
- **TOURIST:** "Ooh. It sat down too." `npc.tourist.sit.down.1`

**Heel zeldzaam en eng: ze zeggen het voor het gebeurt, vlak en zonder grap**

- **BRO:** "She was crying when we came back." `npc.bro.ahead.portrait.1`
- **TOURIST:** "You did not like that one." `npc.tourist.ahead.portrait.1`
- **BRO:** "It was empty. We looked." `npc.bro.ahead.armour.1`
- **TOURIST:** "It let you go. That was nice." `npc.tourist.ahead.armour.1`
- **BRO:** "You waited too long there." `npc.bro.ahead.mirror.1`
- **TOURIST:** "There was nobody in it but me." `npc.tourist.ahead.mirror.1`
- **BRO:** "It stopped when you touched it." `npc.bro.ahead.clock.1`
- **TOURIST:** "You asked what time it was. Twice." `npc.tourist.ahead.clock.1`
- **BRO:** "You should not have sat down." `npc.bro.ahead.chair.1`
- **TOURIST:** "It fitted you." `npc.tourist.ahead.chair.1`
- **BRO:** "You read that page already." `npc.bro.ahead.book.1`
- **TOURIST:** "Your handwriting was so neat." `npc.tourist.ahead.book.1`
- **BRO:** "You said it tasted fine." `npc.bro.ahead.food.1`
- **TOURIST:** "You finished your plate." `npc.tourist.ahead.food.1`
- **BRO:** "You slept through it." `npc.bro.ahead.bed.1`
- **TOURIST:** "You looked so peaceful." `npc.tourist.ahead.bed.1`
- **BRO:** "The water was still warm." `npc.bro.ahead.bath.1`
- **TOURIST:** "You held your breath so long." `npc.tourist.ahead.bath.1`
- **BRO:** "Nobody saw us wave." `npc.bro.ahead.window.1`
- **TOURIST:** "It was still dark." `npc.tourist.ahead.window.1`
- **BRO:** "It was locked." `npc.bro.ahead.door.1`
- **TOURIST:** "You knocked for hours." `npc.tourist.ahead.door.1`
- **BRO:** "We put it back. After." `npc.bro.ahead.carpet.1`
- **TOURIST:** "You asked what was under it." `npc.tourist.ahead.carpet.1`
- **BRO:** "It took all four of us." `npc.bro.ahead.heavy.1`
- **TOURIST:** "It was quiet by then." `npc.tourist.ahead.heavy.1`
- **BRO:** "That was the last one." `npc.bro.ahead.candle.1`
- **TOURIST:** "You blew it out." `npc.tourist.ahead.candle.1`
- **BRO:** "He used to face the other way." `npc.bro.ahead.statue.1`
- **TOURIST:** "You said it looked like me." `npc.tourist.ahead.statue.1`

**Heel zeldzaam: na drie seconden naar een muur staren**

- **BRO:** "Anyway. Leg day." `npc.bro.wall.after.1`
- **BRO:** "So, did we decide on dinner?" `npc.bro.wall.after.2`
- **TOURIST:** "Oh, hello! Did you sleep well?" `npc.tourist.wall.after.1`
- **TOURIST:** "Where were we? Pictures!" `npc.tourist.wall.after.2`

---

## 8. Zinnen voor de computerspeler 💡

Enkel als er maar één mens speelt. Hoogstens één zin per halve minuut.

- **NERD:** "I would not touch that." `extra.ainerd.1`
  - *of:* "That is a trap. So is that."
  - *of:* "I have a bad feeling, and I have data."
  - *of:* "You first. I will take notes."
  - *of:* "I am holding the case. That is my contribution."
- **BIG ONE:** "Something smells good. I do not like that." `extra.aibig.1`
  - *of:* "I am right behind you. The chain says so."
  - *of:* "I could eat."
  - *of:* "A quiet house is a full house, holding its breath."
  - *of:* "We should have stopped for fries."


---

# DEEL 2: vrij rondlopen, van zes uur tot middernacht

**Waar:** het hele kasteel. Vijf minuten echte tijd, één uur duurt 50 seconden. Jullie zitten aan elkaar vast.  
**Wat je doet:** de eetzaal terugvinden terwijl alles schuift. De volgorde van de kamers verandert nooit, enkel welke deur van de hal waar uitkomt. Wie de ring volgt, komt er dus altijd.  
**Als je niets doet:** de klok loopt door, en om middernacht komt de host je halen.

💡 **De stemmen in de muur.** De bro en Pip zitten opgesloten, maar overal hangen ronde roosters. Daardoor hoor je hen, waar je ook bent. Zo blijven ze grappig zonder erbij te zijn. De host gebruikt dezelfde roosters.

## 9. Elk uur één zin van de host

De klok slaat, steen schuift, en dan zijn stem uit het dichtste rooster.

- **Zeven uur**
- **HOST:** "Seven o'clock."
- **HOST:** "That is the wrong seven." *(teleurgesteld)*
- **Acht uur**
- **HOST:** "Eight. The oven is awake. So am I."
- **Negen uur**
- **HOST:** "Nine. All that walking. It makes such a difference."
- **Tien uur**
- **HOST:** "Ten. If your room has moved, please move with it."
- **Elf uur**
- **HOST:** "Eleven. Check-out is at eleven."
- **HOST:** "Not this one."

## 10. De bro en Pip, door de roosters

Eén gesprek per kamer waar jullie binnenkomen, in deze volgorde. Ze worden stiller naarmate het later wordt.

**Eerste rooster**

- **BRO:** "Bro! We can hear you! The wall is talking!"
- **TOURIST:** "The wall was talking before. It is very friendly."

**Tweede rooster**

- **BRO:** "Our window is painted on."
- **TOURIST:** "It is a lovely painting. There is a man in it."
- **BRO:** "There was no man, Pip."

**Derde rooster**

- **BRO:** "Twenty squats says there is nobody under my bed."

*Stilte. Je hoort hem beginnen.*

- **BRO:** "One. Two."
- **HOST:** "Three." *(heel zacht)*
- **BRO:** "...Pip, that was you, right?"

**Vierde rooster**

- **TOURIST:** "I looked at all my pictures. The waiter is in every one."
- **BRO:** "Even the ones from the van?"
- **TOURIST:** "Those too. He is waving."

**Vijfde rooster.** Voor het eerst zonder grap.

- **BRO:** "Hey. You are coming back for us, right?"
- **BRO:** "I am asking for Pip."

### Het zesde rooster: het is de bro niet
Na tien uur, in een stille gang. Een deur die er daarnet niet was. De stem van de bro, maar te netjes.

- **BRO:** "Good evening, bro. Please come in, bro."
- **BRO:** "I am having a pleasant time, bro."

**Doe je de deur open:** een kale muur, met een rooster erin. Twee seconden later, uit een ander rooster, ver weg, de echte:

- **BRO:** "Bro? Who are you talking to?"

*Geen antwoord. Alle roosters zwijgen een halve minuut.*

## 11. De kamers

Per kamer: één blikvanger, twee of drie dingen om te doen, één ding dat niet klopt. De host geeft hoogstens één keer per kamer commentaar.

### De bibliotheek
**Wat je ziet:** acht wanden boeken. Op een lessenaar ligt één boek open. De tekst verschijnt terwijl je leest:

> *Two guests come in. One of them reads this.*  
> *The other one touches something.*  
> *They look up.*  
> *Not that far up.*

**Kijk je omhoog:** niets. Enkel een ladder die nog rolt.  
**De laatste bladzijde** is een menukaart: *Dinner: four. Breakfast:* en dan niets. De inkt is honderden keren uitgegumd.  
**Op de muur:** een plattegrond van de gangen onder het kasteel. Elke gang aan de linkerkant is doorgestreept. Eronder: *Never. G.*

- **BRO:** "Is that a library? Do they have the adult section?" *(door het rooster)*
- **TOURIST:** "Yes! It is all about taxes!"
- **NERD:** "It spelled my name right." 🎧 *(aan het boek)*

### Het badhuis
**Wat je ziet:** groene tegels, stoom, een diep bad. Het water stijgt als je wegkijkt. Aan een haak hangen tijm en laurier.  
**Wat je doet:** aan de stop trekken. Het water zakt, en op de bodem staat een stoel. Op de leuning: *Pip*.

- **BIG ONE:** "That is not bath salt. That is just salt." 🎧 *(aan het rek)*
- **HOST:** "You will be rinsed later. Please do not trouble yourselves."

**Blijf je te lang wegkijken:** het water staat tot je enkels en iets tikt beleefd tegen je schoen.

### De stoelenkamer
**Wat je ziet:** honderden stoelen. Ze kijken allemaal naar jullie deur.  
**Als je gaat zitten:** de stoel zucht. Sta je op, dan schuift de hele rij één plaats door.

- **HOST:** "Those are for people who said "just five minutes"."
- **NERD:** "Do not sit down." 🎧 *(als de ander naar een stoel kijkt)*

### De klokkenkamer
**Wat je ziet:** een slinger zo groot als een boot. Alles stopt als de host inademt, ook de stoom, ook het stof.  
*Hij ademt in. Alles staat stil. Vijf seconden.*

- **HOST:** "Thank you. Holding my breath helps with the waiting."

**Als je vraagt of zoekt waarop hij wacht:** op de wijzerplaat is het cijfer zeven helemaal blinkend gepoetst. Alle andere zijn dof.

- **HOST:** "It has never once struck breakfast."

### De portrettengalerij
**Wat je ziet:** lijsten tot aan het plafond. Eén lijst is leeg en precies zo groot als de speler die ervoor staat. Bordje: *Reserved*.  
**Als je erin gaat staan:** je kunt één seconde niet bewegen.

- **HOST:** "Everybody looks better framed."

**De hint:** laag, achter een gordijn, hangt een bleke vakantiefoto. Een man met een strohoed. Naast hem een man met gewone tanden, die knippert. Bordje: *Gerald and friend. One night.*

- **BIG ONE:** "The yellow one used to blink." 🎧

### De gang met de bogen
**Wat niet klopt:** de rode loper is nat aan het eind.

- **HOST:** "It has just been cleaned. Quickly."

### De krimpgang
**Wat je ziet:** de gang wordt altijd maar lager. Aan het smalle eind staan schoenen, netjes per paar. De laatste twee plaatsen zijn leeg, met jullie maat in krijt erbij.  
**Wat je doet:** de nerd kan er zijwaarts door, de big one moet eerst een kist wegduwen.

- **BIG ONE:** "Tell me there is food at the end." 🎧
- **NERD:** "There are shoes." 🎧

### De knikgang
**Wat je hoort:** voetstappen die net na die van jou stoppen. Je stopt nog eens. Zij ook.

- **HOST:** "Do not stop on my account." *(van om de hoek. Er staat niemand)*

💡 **Het rukje dat niet van je vriend is.** Hier, na elf uur, en maar één keer. Jullie staan stil naast elkaar. De ketting ligt los op de grond tussen jullie in. Dan voelen jullie allebei een rukje, zoals toets R. Kijk je naar je vriend: die staat gewoon naast jou en keek naar jou, om dezelfde reden. Niemand zegt iets, ook de host niet. **Trek je zelf nog eens:** er komt één rukje terug, van om de hoek. Dit werkt omdat jullie elkaar al de hele tijd liepen te pesten. Het vervolg komt aan de deur van de eetzaal.

## 12. Deuren op een kier

De deurketting blijft erop. Je kunt enkel gluren.

- **De gedekte tafel.** Een stoel schuift net achteruit.
- **HOST:** "Occupied." *(fluisterend)*
- **Iemand in pyjama** met het gezicht naar de muur. Je hoort een schorre, vriendelijke stem. Ondertitel zonder naam: *"Is it seven yet?"* 💡
- **De host schudt kussens op.** Hij stopt. Hij draait zich niet om.
- **HOST:** "One moment. I am not here yet."
- **Niets.** Dan komt er van de andere kant ook een oog kijken. Geen zin, geen muziek.

## 13. Tapijten optillen

- **De eerste vlek**
- **NERD:** "That is not wine. I want it to be wine." 🎧 📌
- **De tweede vlek**
- **BIG ONE:** "Smells like gravy. Why does it smell like gravy?" 🎧 📌
- **Krassen in de steen:** *NEVER LEFT*, met een pijl erbij. De pijl is doorgekrast.
- **Een luikje** dat van onderen wordt dichtgetrokken. Uit het gat, beleefd:
- **HOST:** "Occupied. Again."

## 14. Wat als je iets raars doet

- **Je belt aan of klopt op een lege kamer.**
- **HOST:** "Come in. Not you."
- **Jullie willen allebei een andere kant op, tot de ketting strak staat.**
- **HOST:** "Discuss it. I have all night. So does the night."
- **Jullie blijven een uur lang staan.** Een lamp gaat uit. Dan de volgende, dichterbij.
- **HOST:** "You are cooling down. Do keep moving."
- **Jullie gaan terug naar de kamer van de vrienden.** De deur is er. Je hoort de bro slapen, en Pip zacht praten met iemand die niet antwoordt.

---

# DEEL 3: het diner

## 15. Middernacht

De klok slaat. Tussen slag elf en slag twaalf zit een te lange stilte.

**Allebei op tijd in de eetzaal**

- **HOST:** "Exactly on time. You always are."

Hij neemt de ketting vast en telt met zijn vinger de polsen.

- **HOST:** "One, two, three."

*Hij kijkt nog eens.*

- **HOST:** "Ah. No. Two. The third one let go." 💡 *(het vervolg op het rukje. Kwam dat er niet, dan enkel "One, two.")*

**Te laat, of maar één van de twee is binnen.** De lampen gaan uit. Stappen. De ketting wordt strak getrokken, naar achteren.

- **HOST:** "There you are. I was worried about the sauce."

*Zijn gezicht, heel dichtbij. Zwart. Jullie worden aan de ketting door de gangen gesleept, op jullie rug. Het plafond glijdt voorbij.*

- **HOST:** "No, no. Do not get up."

*De eetzaal. De vrienden zitten al.*

- **BRO:** "Now that is an entrance."

## 16. Aan tafel

**Waar:** de vikingzaal. Een tafel met een rood kleed voor negentien, kaarsen, harnassen langs de muur. De bro zit naast de host, op een stoel met zijn naam erop. Hij zit heel recht.  
**Wat je doet:** gaan zitten, rondkijken, eten of niet eten. De nerd en de big one hebben geen haast.

De host maakt de ketting los.

- **HOST:** "Dinner is eaten with both hands."
- **BRO:** "He kept me a seat. He dusted it. By hand."
- **HOST:** "I said I would, Barnaby."

*De stolpen gaan omhoog. Grijs vlees, veel jus.*

- **HOST:** "Please, do start. It is at its calmest now."
- **TOURIST:** "Mine is looking at me! So fresh!"
- **BRO:** "How much protein is in this?"
- **HOST:** "He trained very hard."
- **BRO:** "...Respect."

*De bro schuift zijn bord van zich af en stopt alles in zijn servet.* 💡 *Daardoor is hij straks als enige wakker.*

- **BRO:** "I am cutting."
- **TOURIST:** "It tastes like a cupboard. In a good way."
- **BIG ONE:** "It needs salt." 🎧
- **TOURIST:** "My tongue is asleep. Is that a spice?"
- **HOST:** "It is mostly spice."
- **TOURIST:** "And you are not eating?"

*De glimlach valt weg. Het bestek van iedereen ligt stil.*

- **HOST:** "I am saving myself for breakfast."

*De glimlach is terug.*

**De bro en het harnas** (tussendoor, als het stilvalt)

- **BRO:** "Do not look now. The third saucepan is staring at me."
- **TOURIST:** "That one has no head."
- **BRO:** "I know what I felt."

**Als een speler niet eet:**

- **HOST:** "Not hungry? It does not mind waiting. It has stopped minding."

**Als een speler alles opeet:**

- **HOST:** "All of it. He would be so proud."

**Als een speler rondloopt:** elke stoel die je voorbijgaat, schuift een centimeter achteruit voor jou.

- **HOST:** "Take any chair. They are all somebody's."

### De toost

- **HOST:** "To the guests. There is no dinner without them."

### Jullie willen naar buiten
De nerd staat op, of een van de spelers loopt naar de deur.

- **NERD:** "Thank you. We are going outside now." 🎧
- **HOST:** "Outside. What a charming idea."

*Hij stapelt de borden. Bij elk bord valt er een deur in het slot. Vier borden, vier deuren.*

- **HOST:** "I do love organising escape rooms." 📌
- **BRO:** "Finally! Something I am good at!"
- **TOURIST:** "You got locked in a shower once."
- **BRO:** "From the inside. Nobody trains for that."

*De bro lacht. De host lacht mee, een tel te laat, en stopt niet op hetzelfde moment.*

---

## 17. "Set the table"

**Wat je doet:** vier naamkaartjes bij de juiste stoelen leggen. De host zit aan het hoofd en kijkt. De vrienden blijven zitten en zagen.

- **HOST:** "Four guests tonight. Seat them nicely." 📌

**De vier kaartjes:** *The one who counts. The one who looks. The one who eats. The one who runs back.* 💡 De laatste is de bro. Niemand gelooft dat, hij het minst.

- **BRO:** "Runs back? I only run forward. And away."

### Stap 1: kijken onder de stolpen

- **TOURIST:** "Under the lids! Maybe there is dessert!" *(na 15 seconden)*
- **BRO:** "Lift something. Lifting solves everything." *(na 40 seconden)*

**De stolp die ademt.** Hou je je oor ertegen, dan hoor je gesnurk.

- **HOST:** "Not that one. It has had a long day."

### Stap 2: laag, onder de tafel
De big one ziet een teken onder elke stoel, en de schoenen van de host. Ze staan verkeerd om, met de neus naar de voordeur.

- **BIG ONE:** "His shoes are pointing at the door." 🎧
- **HOST:** "One of us should." *(van boven de tafel)*
- **TOURIST:** "I dropped my lens cap under the table!" *(na 15 seconden)*
- **TOURIST:** "Thank you! Somebody handed it back!"
- **BRO:** "Is somebody touching my foot? Somebody better be touching my foot." *(na 40 seconden)*

### Stap 3: hoog, op de kroonluchter
De nerd ziet welke gast bij welk teken hoort.

- **TOURIST:** "There are little drawings on the chandelier! So high up!" *(hint)*
- **BRO:** "Somebody tall should look. I am emotionally tall." *(na 40 seconden)*

### Stap 4: de kaartjes leggen
**Fout:** een kaars gaat uit. De host zit een stoel dichterbij. Niemand zag hem opstaan.

- **HOST:** "Not quite." *(eerste fout)*
- **HOST:** "Closer." *(tweede fout)*
- **HOST:** "Closer still." *(derde fout. Hij bedoelt misschien zichzelf)*
- **HOST:** "Now we are all very close." *(vierde fout. Hij zit naast je. Alle kaarsen gaan weer aan en je begint opnieuw)*

**Eén kaartje juist:**

- **HOST:** "There. Doesn't that feel permanent."

**Als jullie een minuut niets doen:**

- **BRO:** "I would help, but I am very comfortable. And very scared."
- **TOURIST:** "I have to pee, but I do not want to miss anything!"

**Als jullie een kaartje bij de host leggen:**

- **HOST:** "For me? No. I never count myself."

### Stap 5: de vijfde plaats
De stoelen draaien. Een vijfde bord schuift uit de tafel. Er ligt een oud, vergeeld kaartje bij: *One night.*

- **TOURIST:** "Who is the fifth one for?"
- **HOST:** "Oh, that is mine. I am only a guest here."
- **TOURIST:** "Aww. He is so humble."

De big one duwt het dressoir weg, de nerd trekt aan het belkoord erachter. **Trekken ze niet samen:** het koord trekt terug.

- **BRO:** "On three. One. Two. Ten!"

### De beloning
De stolp op het vijfde bord gaat open. Een sleutel, op een foto van jullie twee, slapend in het hemelbed.

- **TOURIST:** "Nice picture! That is my camera!"
- **TOURIST:** "But I did not take that one."

*Pip draait de foto om en leest de datum.*

- **TOURIST:** "It says tomorrow."

*Niemand zegt iets. De ademende stolp is gestopt met ademen.*

- **HOST:** "Very well done. Now go back to your room." 📌

---

# DEEL 4: de nacht

Vanaf hier minder grappen. Laat stiltes staan.

## 18. De weg terug

**Waar:** dezelfde gang, maar net anders. De oudtante kijkt nu recht vooruit, met rode wangen. De lege lijst is afgestoft.

- **BRO:** "She smiled at me. Just now."
- **BRO:** "I did not like it." *(de eerste keer dat hij gelijk krijgt, en hij wil het niet)*
- **TOURIST:** "I am so sleepy. What a full day."

Aan de kamer van de vrienden. Pip gaat al naar binnen. De bro blijft staan. Deze keer leunt hij nergens tegen.

- **BRO:** "Hey. No joke."
- **BRO:** "A hundred squats says I get us all home."
- **BIG ONE:** "A hundred?" 🎧
- **BRO:** "No skipping."

*De deur gaat dicht. Geen slot. Dat is erger. Ze blijft op een kier staan.*

**Als je de kier opentrekt:** Pip slaapt al, met de schoenen aan. De bro zit op een stoel tegen de deur.

- **BRO:** "I am guarding the back."

**In jullie kamer.** Ga zitten om te slapen. Blijf je rondlopen, dan worden je benen zwaar en het beeld traag. De nerd zet de koffer tegen zijn borst.

- **NERD:** "I am not even tired." 🎧 *(hij valt om op de linkerkant van het bed)*
- **HOST:** "Sleep well. It helps." *(uit de kast)*

## 19. Gedrogeerd

**Wat je ziet:** alles wazig, het beeld valt telkens dicht. Je kunt enkel een beetje rondkijken. Je kunt niets tegenhouden.

*Zwart. Iemand schudt je. Het gezicht van de bro, heel dichtbij. Hij fluistert, en hij trilt.*

- **BRO:** "Bro. Wake up. Bro. Please."

*Zwart. De kast gaat open. De bro staat op, met zijn rug naar jullie, zijn armen wijd. Hij staat vooraan.*

- **BRO:** "Get behind me."

*Zwart. Gele handen op zijn schouders, heel vriendelijk.*

- **HOST:** "You came back for them. How rare."

*Zwart. Geneurie. Een trap die naar beneden gaat. Jullie voeten schuiven achter jullie aan.*

- **HOST:** "Mind the steps. I will mind your heads."

*Zwart. Een flits van een camera. Iemand telt.*

- **HOST:** "Sixteen. Seventeen."

*Heel lang niets.*

---

# DEEL 5: de kelder

## 20. Loskomen

**Waar:** lage gewelven, vaten, tralies. De muren gaan heel traag in en uit. Jullie zitten weer aan elkaar. De vrienden zijn er niet. De koffer staat netjes naast de nerd: die liet zelfs slapend niet los.

**Een minuut lang zegt niemand iets.** Geen bro, geen Pip, geen host. Dat gemis moet je horen. De losse praatjes van de computerspeler staan hier uit.

**Wat je doet:** de big one schuift een kist, de nerd pakt de grote tang die hoog hangt, samen knijpen jullie de ketting door.  
**Als het lang duurt:** een druppel valt telkens op de kist. De tang wiegt aan haar haak.

- **HOST:** "Good morning." *(door een rooster, vol hoop)*

*Stilte. Hij kijkt blijkbaar op een klok.*

- **HOST:** "No. Not yet."

**De ketting breekt:**

- **HOST:** "Oh. You have come apart."

**Trekt een speler nu nog op R:** er is niets meer om aan te trekken. De hand maakt het gebaar in het lege.

**De koffer 💡.** In de tang zat ook het slot. Wie wil, doet hem open. Vier boterhammen in vetvrij papier, met een naam op elk: *Otto (double). Pip (no crusts). Desmond. Barnaby (extra egg).*

- **BIG ONE:** "You knew his name." 🎧
- **NERD:** "He asked me not to tell." 🎧

## 21. Het gastenboek

**Waar:** een nis achter tralies waar enkel de nerd door past. Op een lessenaar: het echte gastenboek, en de advertentie van het kasteel.

> *COZY CASTLE. Nineteen, for one night.*

Zeventien namen. De inkt van de laatste twee is nog nat: *Pip. Barnaby.* Daaronder twee lege lijnen. En bovenaan, bijna weg: *Gerald, and a friend. One night. Breakfast included.*

- **NERD:** "It never said euros." 🎧

**Leg je het boek dicht:** het gaat weer open op dezelfde bladzijde. **Schrijf je een andere naam:** morgen staat de juiste er.

## 22. De gangen waar je niet naar links mag

**Waar:** het donker onder het kasteel. Drie splitsingen, telkens links en rechts. Jullie zijn los en kunnen elk een kant op. Je hoort elkaar nog, zachter en zachter.

**Links:** een lange gang met warm licht, en aan het eind een gedekt tafeltje voor twee. Jullie kaartjes staan er al. Draai je je om, dan sta je weer bij dezelfde splitsing. Het licht is warmer.

- **HOST:** "You are early. Do sit." *(eerste keer)*
- **HOST:** "I can warm it up again." *(tweede keer)*
- **HOST:** "Gerald did try to tell you." *(derde keer. Dit is de hint)*

**Rechts:** kouder, donkerder, en juist.

### Gerald
Boven jullie klapt iets, als een strandparasol in de wind. Dan een vrolijke, kapotte stem. Spreker in de ondertitel: GERALD.  
> *"So fun! Never left! Never left!"*

Iedereen vlucht eerst. Pas later zie je wat hij doet: hij landt, met zijn strohoed en zijn vleugels van parasols, en steekt zijn selfiestick dwars voor de linkergang. Als een slagboom.  
**Ga je toch naar links:** hij zucht en doet het nog eens.  
*Bij de laatste splitsing roept de host hem, ver weg, zoals je een vriend roept.*

- **HOST:** "Gerald. It is nearly morning."

*Gerald kijkt naar de gang met de frisse lucht. Dan naar jullie. Dan vliegt hij terug.*  
> *"Never left,"* zegt hij. Heel zacht.

💡 **Het rukje, een laatste keer:** in het donkerste stuk voelt één speler een rukje aan de pols. Er is geen ketting meer.

---

# DEEL 6: ontsnappen

Geen nieuwe grappen meer. Wat grappig was, komt terug.

## 23. Pip

**Waar:** een smalle zaal vol lijsten. De camera ligt op de grond en flitst nog om de tien seconden. Dat is het enige licht.

In de grote lijst, die leeg was, zit nu een schilderij. Pip, juist op maat, heel stil, met een brede lach. Bordje: *Pip. Held very still.*  
*Eindelijk zelf op de foto.*

**Wat je doet:** de camera oprapen. Teller: 419. Je bladert terug: het busje, de hal, de trap. Op elke foto staat de host, telkens een beetje dichter. De voorlaatste: jullie twee, slapend. De laatste is een selfie: Pip half in slaap, met een gele arm eromheen.

- **BIG ONE:** "Somebody finally took one." 🎧

**Neem de camera mee:** de flits is jullie licht, en op foto 412 staat het rad van het hek. Zo weet je welke kant je het draait.  
**Zet je de camera op het schilderij gericht en druk je af:** op het schermpje zijn de ogen dicht.

## 24. De bro

**Waar:** de laatste gang. Aan het eind een zware deur, zo een die vanzelf dichtvalt en zeven sloten heeft. Ze staat open. Er komt koude lucht doorheen.

Er zit iemand op een stoel, precies in de deuropening, met de rug naar jullie. Zijn schouder houdt de deur tegen. Voor hem een klein gedekt tafeltje, het bord onaangeroerd. Servet om. Hij is helemaal stijf en koud.  
*Hij was al buiten geraakt. Hij is teruggekomen en heeft de deur opengehouden.*

**Wat de speler zegt**, als allebei zwijgen:

- **NERD:** "Bro. It is open." 🎧
- **NERD:** "Bro?" 🎧

Naast hem, op de muur, in krijt: streepjes, per vijf. **Wie telt, komt op honderd.** Geen enkel overgeslagen. Eronder: *Sorry, Pip.*

Hij heeft de weddenschap verloren, want hij kreeg niet iedereen thuis. Dus heeft hij betaald.

**Wat je kunt doen:** de boterham met zijn naam in zijn hand leggen. Er gebeurt niets. Je hoeft het niet te doen.  
**Hoe je erdoor raakt:** één voor één, langs hem heen. Je moet je even achter hem klein maken. Achter jullie blijft de deur open.  
**De host, van heel ver:**

- **HOST:** "He would not stay in his seat."
- **HOST:** "I liked him."

## 25. Het hek

**Waar:** de binnenplaats. Mist, het busje, het hek. Het wordt net niet licht. De ene draait aan het rad, de andere duwt het hek.

Bovenaan de trap staat de host. Hij houdt jullie niet tegen. Hij heeft een servet om.

- **HOST:** "You will miss breakfast."

*Niemand antwoordt.*

- **HOST:** "It is included." *(voor het eerst zonder glimlach)*

*Hij zwaait.*

**Zwaai je terug** (E): hij stopt met zwaaien. Hij kijkt naar zijn hand, en zwaait dan met de andere.  
**Ga je terug naar binnen 💡 (het tweede einde):** de deur gaat voor je open. Negentien stoelen, zeventien bezet: op die van Pip staat het portret, en de stoel uit de deuropening is terug. Gaan jullie allebei zitten, dan slaat de klok zeven. De zon komt op, door elk raam, voor het eerst in honderd jaar. Er is ontbijt. Het ziet er heerlijk uit.

- **HOST:** "Good morning."

*Zwart. In het menu staat een nieuwe review:* "So fun! We never left!"

## 26. De rit naar huis

**Waar:** in het busje, hetzelfde beeld als in het begin van de film. The big one rijdt, de nerd zit ernaast. De achterbank is leeg. Er liggen nog vetvrije papiertjes in de open koffer: de boterham van Pip.

In de achteruitkijkspiegel zwaait de host, boven aan de trap. Een bocht. Hij zwaait aan het hek. Een bocht. Hij staat aan de kant van de weg en zwaait. Een bocht. De spiegel is leeg.

Ze ademen uit. Lang niets. Bomen. Aan de horizon wordt het, heel traag, ochtend.

Dan geritsel. Vetvrij papier.

- **NERD:** "Are you eating?" 🎧
- **BIG ONE:** "No." 🎧

*Ze kijken allebei recht vooruit. Achter hen kauwt iemand, heel netjes, met de mond dicht.*

- **HOST:** "Are we there yet?"

*Zwart.*

### Na de aftiteling
Het menu. De kraai zit er nog, maar het verlichte raam is donker. Op de advertentie staan nu twee reviews:

> ★★★★★ *"So fun! I never left!"* Gerald  
> ★★★★★ *"Lovely breakfast. No crusts."* A guest

En wie nu zelf een spel opent, hoort geen stem meer. Op de plank staat gewoon: *Host (position open).*

---

# Voor wie bouwt

**Nieuw nodig, enkel als je de 💡 goedkeurt**

- De advertentie aan het bord van het menu.
- Een standbeeld in de hal, een lege lijst op de trap, een gastenboek op een tafeltje.
- De kast met elf uniformen en het koffertje.
- Ronde roosters met een stem erachter.
- De vakantiefoto van Gerald en de host, met gewone tanden.
- Vier boterhammen, en de honderd streepjes in krijt.

**Timing van de grappen**

- Een antwoord op een grap komt na een halve seconde. Een stilte van de host duurt drie à vier seconden. Met overal dezelfde pauze valt de helft plat.
- "...Around.", "...Ten squats." en "...Cool." mogen iets later komen dan prettig is.
- "Breakfast." krijgt de langste stilte van heel deel 1.

# Vragen voor jou

1. Mag de host zelf een gast zijn die op het ontbijt wacht? Bijna alles hangt daaraan vast. **Mijn advies: ja.**  
2. Zijn Desmond, Otto, Pip en Barnaby goed, of wil je de namen van jullie eigen vrienden? "Barnaby" werkt omdat hij er zich voor schaamt.  
3. Mag "I never left" ook de oplossing zijn van de gangen in de kelder?  
4. Je plan zet één vriend aan een gedekte tafel en één als portret. Mag de bro aan tafel zitten en Pip in de lijst hangen?  
5. Mogen de vrienden tijdens het rondlopen praten door de roosters? Anders hoor je hen vijf minuten niet.  
6. Is de bro zo fout genoeg, of mag hij nog een tikje erger? Nu flirt hij enkel met dingen, en één keer met de host.  
7. Wil je het tweede einde, waarbij je terug naar binnen gaat voor het ontbijt?

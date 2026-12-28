All In: plan Portaaldeuren (kamers)
Voor de AI: pas enkel dit aan. Dit plan vervangt de ringindeling van de kamers (Previous, Next, Hall) uit het masterplan en de takken uit het miniplan. Noteer het in CHANGES.md en Plan/BESLIST.md. Ontbreekt er iets of spreekt iets elkaar tegen, vraag het. [TEAM] = gevraagd door het team. [VOORSTEL] = ingevuld om het bouwbaar te maken.

1. Het idee [TEAM]
Alle kamers zijn met elkaar verbonden, niet in een cirkel maar volledig door elkaar. Je loopt vanuit de grote hal een kamer binnen, neemt de volgende deur en komt ergens helemaal anders uit. Het moet vreemd, eng en goed fucked up aanvoelen.

2. Portaaldeuren
Elke kamerdeur is gekoppeld aan een willekeurige andere deur.
Je teleporteert pas wanneer je door de deur loopt [TEAM]. Geen laadscherm, geen zwart beeld: het voelt als gewoon doorwandelen [VOORSTEL].
Een deur leidt nooit naar dezelfde kamer [VOORSTEL].
Terug door dezelfde deur brengt je terug waar je vandaan kwam [VOORSTEL].
De koppelingen blijven de hele nacht gelijk en veranderen elke nacht [VOORSTEL].
3. Elkaar zien [TEAM]
Gaat een deur open, dan zie je erdoor de kamer aan de andere kant, live, met de spelers die daar zijn.
Zij zien jou ook. Geluid en zaklampen gaan door de open deur [VOORSTEL].
Ook de demon kun je zo zien staan [VOORSTEL].
4. Grote hal
2 of 3 extra deuren [TEAM]. Voorstel: 3, als er genoeg muur is.
Vast en dus geen portaal [VOORSTEL]: de spelerskamer, de kelderdeur, de voordeur en de rode deuren naar de eetzaal.
5. Regels om het speelbaar te houden [VOORSTEL]
Elke open kamer is altijd bereikbaar.
Vanuit elke kamer ben je in hoogstens 2 deuren terug in de hal, anders is 01:00 niet te halen.
Een slot hoort bij de kamer: een deur naar een gesloten kamer gaat niet open.
Geen minimap.
De demon en de minion gebruiken de portaaldeuren ook. De demon komt nooit onaangekondigd: je hoort hem door de deur.
Spullen die je draagt gaan mee door de deur, ook grote stukken en poppen.
"Een eind weg" voor een ophangplek telt in aantal deuren, niet in meters.
6. Eerst een test [TEAM]
Bouw eerst enkel de grote hal, 2 kamers en de portaaldeuren, zonder demon, loot of sloten [VOORSTEL]. Stop dan en laat het team testen, met 1 en met 4 spelers. Pas na hun ja volgen de andere kamers.

7. Geen lag [TEAM]
Meet eerst het huidige spel (FPS en haperingen) en zet de cijfers in CHANGES.md, zodat je kunt vergelijken.

Render de kamer achter een deur alleen als de deur open is en in beeld [VOORSTEL].
Geen portaal in een portaal: 1 niveau diep. Hoogstens 2 live doorkijken tegelijk, de dichtstbijzijnde eerst.
Doorkijk op lagere resolutie als de deur ver weg is, zonder schaduwen van verre lampen.
Kamers vooraf laden en shaders opwarmen, zodat er niets hapert bij een eerste deur. Teken enkel de kamers die iemand kan zien.
8. Naadloos [TEAM]
Teleporteer op het moment dat de camera het deurvlak kruist. Snelheid en kijkrichting blijven behouden.
Geen flikkering of gat in beeld, ook niet als je in de deuropening blijft staan. Knip weg wat achter de uitgangsdeur staat.
In multiplayer: bij het teleporteren niet tussen de twee posities vloeien, anders zien anderen je door de map schuiven.
Licht en geluid mogen niet verspringen bij het doorlopen.
Klaar als
10 nachten geven telkens een andere indeling, zonder onbereikbare open kamer.
Twee spelers in verschillende kamers zien elkaar door een open deur.
Niemand geraakt vast in een deur, ook niet als twee spelers tegelijk van beide kanten komen.
Minstens 60 FPS op de zwakste pc van het team, met 4 spelers en 2 doorkijken open [VOORSTEL].
Niemand merkt wanneer hij teleporteert.

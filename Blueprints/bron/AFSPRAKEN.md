# Blauwdrukken van All In: afspraken
Doel: per kamer één PDF in `Blueprints/`, plus `00 Overzicht.pdf`, zodat de makers van het spel elke kamer kunnen nakijken: plattegrond, opbouw, logica, flow. Taal: Nederlands, kort en gewoon, genderneutraal, geen gedachtestreepjes. Namen van kamers en teksten uit het spel blijven Engels.
Bron is de code (Assets/Scripts, Assets/Editor), niet Plan/*.md. Wat niet in de code staat, wordt niet verzonnen. Alles alleen lezen; schrijven mag enkel in `Blueprints/bron/`. Unity, de grafische chip en Play Mode zijn bezet: niet gebruiken.
Reikwijdte: tot en met het einde van de eetzaal (daarna TO BE CONTINUED). Night, Cellar, Below, Escape en Home horen er niet bij.
## Kamers (bestandsnaam)
01 Hall, 02 Bedroom, 03 Entrance corridor, 04 Arched corridor, 05 Library, 06 Shrinking corridor, 07 Bath house, 08 Chair room, 09 Bent corridor, 10 Clock room, 11 Portrait gallery, 12 Dining hall
## Inhoud per kamer: `Blueprints/bron/<nn naam>.json`
{
 "nr": "05", "naam": "Library", "model": "bestandsnaam zonder .cs in Assets/Editor/Models", 
 "inHetKort": "2 of 3 zinnen: wat is deze kamer en wat doe je er",
 "opbouw": ["hoe de ruimte in elkaar zit en waarom: looplijn, zicht, hoogte, licht"],
 "waarom": ["ontwerpkeuzes: wat elk van de twee spelers doet, waarom samenwerken nodig is, waar het grappig of eng wordt"],
 "stappen": [{"titel": "", "wat": "wat de spelers doen", "reactie": "wat het spel doet"}],
 "regels": [{"regel": "", "waarde": "getal uit de code", "bron": "Bestand.cs:regel"}],
 "fout": ["wat er gebeurt bij een fout, bij te traag zijn, bij weglopen, als er maar één speler is"],
 "klaar": "wanneer de kamer opgelost is en wat dat oplevert",
 "oplossing": "de oplossing, komt apart op de laatste pagina onder SPOILER",
 "punten": [{"nr": 1, "x": 0, "z": 0, "titel": "", "uitleg": ""}],
 "looplijn": [[x, z]],
 "flow": {"knopen": [{"id": "a", "tekst": "max 6 woorden", "soort": "start|stap|keuze|fout|klaar"}], "pijlen": [{"van": "a", "naar": "b", "tekst": ""}]},
 "vragen": ["wat bij het nakijken opviel: tegenstrijdig, onduidelijk of mogelijk fout, met bestand en regel"]
}
x en z in meter in de kamer zelf (x naar rechts, z naar boven op het blad), hoogte apart in de uitleg. 4 tot 10 punten, 4 tot 10 stappen, 6 tot 14 knopen.

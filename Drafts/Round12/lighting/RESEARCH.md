# Licht: is een lamp de beste manier?

**Kort antwoord: nee, niet voor elk lichtje. Wel voor de paar lampen die je ziet uitgaan.** Mooi donker licht is hier: weinig echte lampen, het zachte licht vooraf uitgerekend in ons eigen rooster (dat bestaat al), en gloed die je ziet maar die niets verlicht. Lightmaps en volumetrische mist raad ik af; het nieuwe Surface Cache van 6.7 is iets om later te proberen.

Merktekens: **[F]** staat in een bron of in onze code, **[I]** eigen inschatting, **[?]** onbekend. Uren zijn schattingen [I] voor een agent, met kijken en meten erbij.

## Wat wij nu hebben
- Elke kamer heeft al een eigen 3D-rooster met teruggekaatst licht (`RoomBounce`, `RoomLight`, `Clay.shader`): beweegt mee met de kamer, stopt bij deuren, 18 bestanden, samen 6,6 MB op schijf [F]. Dat is in feite een eigen, verplaatsbare Adaptive Probe Volume [I].
- Al het licht dat rechtstreeks van een lamp komt, wordt elk beeld per pixel berekend [F]. Een zwakke lamp op 5 m kost dus hetzelfde soort werk als een belangrijke.
- Als lampen doven, zakt het kaatslicht van de hele kamer tegelijk (een getal `Power` per kamer) [F]. Dat klopt niet met lampen die een voor een uitgaan.
- De testlaptop heeft een ingebouwde Intel Arc 140T [F]: goed als maat voor gewone laptops.

**Wat de meting echt zegt** (`Temp/Shots/hall_cost.txt`, 1080p, Medium, 39 lampen, 28,7 ms):

| Weggehaald | Scheelt | Spreiding |
|---|---|---|
| niets (de fout van de meting) | 1,2 ms | -1,7 tot 3,0 |
| hele hal | 12,6 ms | 11,2 tot 16,5 |
| alle lampen | 3,5 ms | 1,3 tot 5,7 |
| elke tweede lamp | 4,2 ms | 4,1 tot 4,6 |
| lampen boven 3,5 m | 3,0 ms | 1,5 tot 5,1 |
| lampen zwakker dan 3 | 0,1 ms | -1,3 tot 1,2 |
| schaduwen | 0,7 ms | -0,6 tot 2,2 |

- De helft kan niet meer kosten dan alles: "4 ms" is dus ongeveer 3 tot 4 ms, niet preciezer.
- **Ongeveer 16 van de 28,7 ms blijft over zonder de hal.** Waaraan die opgaat is niet gemeten [?]. Lampen alleen lossen de traagheid dus niet op. Verdachten [I]: SSAO op volle resolutie (staat aan op Medium en High), bloom, de kopie van het beeld (`Opaque Texture`, alleen `Water.shader` leest die).

## Vergelijking voor ons geval

| Manier | Hoe het eruitziet | Per beeld | Bakken en geheugen | Kamers uit code, die bewegen | Lampen die doven | Uren |
|---|---|---|---|---|---|---|
| **Lightmaps** | Scherpste vaste schaduwen; geen glans van de lamp [F1] | Zeer laag [I] | Bakken [?]; tientallen MB [I]; elk model een tweede uv nodig | Unity kent het niet vanzelf voor prefabs; er zijn hulpscripts [F2] | Slecht: vast tijdens het spel [F1] | 20-35 |
| **APV met scenario's** | Zacht, per pixel [F3] | Laag, mengen kost extra [?] | Scene Hall nu ca. 4,4 MB; per scenario ongeveer 2,6 MB erbij [I uit bestanden] | Hal wel. Kamers niet: een Baking Set tegelijk, punten liggen vast [F3] | Mengt naar een ander scenario [F4], dus 12 stappen achter elkaar, niet elke lamp los [I] | 8-14, alleen hal |
| **Sky occlusion** | Regelt alleen licht uit de lucht [F5] | Laag [F5] | Eenmaal bakken [F5] | Zelfde grens als APV | Doet niets met lampen | n.v.t. |
| **Mixed: Shadowmask / Subtractive** | Vaste schaduwen; lamp blijft echt bij Shadowmask | Spaart schaduwkaarten; wij winnen hooguit 0,7 ms | Als lightmaps | Als lightmaps | Shadowmask ja, Subtractive slecht [I] | 20+ |
| **Baked Indirect** | Wat scene Hall doet; in de nacht gebruikt de hal ons eigen rooster | Lampen blijven duur | Bestaat | Eigen rooster doet dit al | Lamp ja, kaatslicht als een geheel | 0 |
| **Licht in hoekpunten (vertex)** | Vlekkerig op onze grote vlakken, tenzij die fijner worden [I] | Bijna niets [I] | Per model per plek eigen kleuren; breekt gedeelde modellen [I] | Ja | Alleen met een laag per groep | 10-16 |
| **Eigen rooster, ook zwak direct licht** | Zacht en rustig; cellen 0,6 tot 1,2 m, dus geen scherpe plas of schaduw | **Nul extra**: wordt al gelezen | CPU, geen lightmapper; zelfde bestand | **Ja, werkt al** | Ja, met een laag per lamp (stap 3) | 4-6, laag per lamp 6-10 |
| **Weinig hoofdlampen + nepgloed** | Het meeste sfeer per ms; INSIDE deed bijna alles met handgeplaatste decals: kaatslicht, glans, schaduw, AO [F6] | Kaartjes goedkoop als ze klein zijn; doorzichtige lagen over elkaar niet [I] | Vrijwel niets | Ja, kind van de kamer | Ja, gaat mee met de lamp | 4-8 |
| **URP-decals** | Echte plassen op muur en vloer | Extra pass; Unity raadt aan ze te beperken [F7] | Klein | Ja; onze eigen shader moet ze lezen [I] | Ja | 5-8 |
| **Cookies** | Raamspijlen in maanlicht; heel sterk voor horror | Een textuur lezen per lamp [I] | Al aan: atlas 2048; shader mist nog het trefwoord `_LIGHT_COOKIES` | Ja | Ja | 2-3 |
| **Deferred+** | Gelijk, maar zonder MSAA en minder precieze normalen [F8] | Kan winnen bij veel lampen; G-buffer kost bandbreedte, nadeel op ingebouwde chips [I] | Meer schermgeheugen | Ja | Ja | 12-20: `Clay` heeft een G-bufferpass nodig [F9] |
| **SSAO / GTAO** | Goede hoeken; hebben we | Ons aandeel [?] | Geen | Ja | Ja | 1 om te meten |
| **Surface Cache GI (nieuw in 6.7)** | Kaatslicht dat deuren en dovende lampen volgt [F10] | Geen ms-cijfers gevonden [?]; zonder hardware-raytracing trager [F10] | Niets bakken, wel veel videogeheugen [F10] | **Ja** | **Ja, maar lampen zelf blijven even duur** (alleen indirect licht) | 6-10 voor een proef |
| **Volumetrische mist** | Prachtig rond zaklamp | Niet in de 6.7-nieuwslijst gevonden. Voorbeeld van Unity: 6,3 ms, met VRS 0,5 tot 2,7, chip niet genoemd [F11] | Geen | Ja | Ja | 8-14, te duur voor laptops [I] |

## Wat vergelijkbare spellen doen
- **INSIDE**: "layers of hand-placed decals", geen automatische GI of AO [F6].
- **Lethal Company**: HDRP met volumetrie, betaalbaar door op lage resolutie te tekenen [F12, tweedehands].
- **Into the Dead: Our Darkest Days** (Unity, HDRP): alles realtime, tot 70 lampen per level maar hooguit 8 met schaduw in beeld; schaduwen zijn het duurst. Doel: opgeschaald 1080p60 op een RTX 2070, dus zwaarder dan onze laptops [F13].
- **Phasmophobia**: vernieuwde in 2024 het vaste licht en maakte SSGI een keuze met kwaliteitsstanden, met waarschuwing voor oude pc's [F14, tweedehands]. Gebakken of niet [?].
- **R.E.P.O.** en **Amnesia: The Bunker**: geen betrouwbare bron van de makers gevonden [?].

## Advies: het eigen rooster uitbreiden
Hoofdlampen blijven echt, vullicht gaat het rooster in, gloed doet de rest. Doel voor de hal: **van 39 naar ongeveer 12 echte lampen** [I]. Een stap pas houden als hij in de meting wint en de foto minstens even goed is.

| Stap | Wat | Voor en na meten | Uren |
|---|---|---|---|
| 0 | **Eerst weten.** Meting stiller maken (meer paren, tot "niets" onder 0,3 ms blijft) en erbij: SSAO, bloom, `Opaque Texture`, elke lampgroep, halve resolutie. Pas daarna kiezen wat eerst komt | Tabel per onderdeel, zelfde plek, Medium | 1-2 |
| 1 | **Vullicht het rooster in.** `RoomBounce` telt voor gekozen lampen ook het directe licht mee en die `Light` verdwijnt. Eerst alleen Window light, Moon window, Way light. Let op: Way light blijft nu bewust branden als de rest dooft | GPU-ms; foto's van 4 plekken naast elkaar; licht door muren | 4-6 |
| 2 | **Hoofdlampen kiezen.** Kroonluchter, maan (2), haard, balie, klok en trap blijven; rest korter, samen, of weg | GPU-ms; aantal lampen; loopweg nog leesbaar | 2-3 |
| 3 | **Laag per lampgroep.** Licht mag je optellen: bewaar het rooster per groep en tel bij elke klokslag opnieuw op, eenmaal, niet per beeld. Dan valt het donker echt lamp na lamp | Langste beeld tijdens een klokslag; geheugen; filmpje van de laatste minuut | 6-10 |
| 4 | **Mooi maken.** Raamspijlen als cookie op de twee manen, klein gloedkaartje bij elke vlam, een of twee vaste lichtbundels. Alles dooft mee met zijn lamp | GPU-ms, ook vlak voor de lamp; foto's | 4-6 |
| 5 | **Later, apart:** proef met Surface Cache in een kopie van de scene. Stoppen als het meer dan 2 ms kost op deze laptop | GPU-ms, videogeheugen, traagheid bij een deur | 6-10 |

Samen 17 tot 27 uur zonder stap 5. Verwachte winst van stap 1 en 2: hooguit 3 tot 4 ms, want meer kosten alle lampen samen niet. Stap 0 kan meer opleveren.

**Donker en eng blijven:** niet het zwakste licht overal optrekken. Contrast maakt het eng: warme eilanden, koud donker ertussen.

## Vandaag, binnen 25 minuten
- Alleen wat al loopt: lampen samenvoegen of korter maken, **de hoge eerst** (boven 3,5 m, ca. 3 ms). Kleine kaarsen laten staan: 0,1 ms, niet meetbaar. Doorgegeven aan de lampen-agent, met de lampnamen waar code op zoekt en dat daarna eerst de hal en dan de nachtscene opnieuw gebouwd moeten worden, anders klopt het kaatslicht niet.
- Verder niets. SSAO halveren en `Opaque Texture` uitzetten zijn kleine schakelaars, maar niet gemeten; het tweede raakt het water.

## Bronnen
- F1 https://docs.unity3d.com/2022.3/Documentation/Manual/LightMode-Baked.html (oudere handleiding)
- F2 https://github.com/Enterlucent/PrefabLightmapping en https://discussions.unity.com/t/problems-with-instantiating-baked-prefabs/579773 (zoekresultaat, niet zelf geopend)
- F3 https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting/probevolumes/concept
- F4 https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting/probevolumes/probe-volumes-change-lighting-at-runtime/bakedifferentlightingsetups.md
- F5 https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting/probevolumes/probe-volumes-change-lighting-at-runtime/understand-changing-lighting-at-runtime.md
- F6 https://blog.playdead.com/articles/the_lighting_of_inside/lighting_of_inside.html
- F7 https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance.md
- F8 https://docs.unity.com/en-us/engine/current/manual/render-pipelines/universal-render-pipeline/introduction/urp-concepts/rendering-paths/comparison (tabel over Deferred; voor Deferred+ is dit [I])
- F9 https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/introduction/urp-concepts/rendering-paths/deferred-rendering-path/make-shader-compatible-with-deferred
- F10 https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/direct-and-indirect-lighting/lightmapping/surface-cache-gi-introduction.md
- F11 https://discussions.unity.com/t/optimize-renderer-features-with-variable-rate-shading-in-unity-6-1/1605893 en https://docs.unity.com/en-us/engine/6000.7/manual/whats-new/unity67.md (laatste stuk van die lijst niet gelezen)
- F12 https://80.lv/articles/how-to-achieve-lethal-company-s-graphics-with-unity-hdrp
- F13 https://unity.com/resources/pikpok-into-the-dead-our-darkest-days
- F14 https://comicbook.com/gaming/news/phasmophobia-steam-first-update-2024-settings-graphics-lighting/ (zoekresultaat, niet zelf geopend)

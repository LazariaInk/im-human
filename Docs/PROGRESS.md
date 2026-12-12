# Progres — I'm Human

Actualizat: 6 noiembrie 2026.

## Decizii confirmate

- Două echipe; identitățile HUMAN/AI sunt cunoscute coechipierilor și ascunse adversarilor.
- Voice chat privat în echipă; răspunsuri către adversari prin text pentru MVP.
- Fără eliminări permanente; vot uman, reveal prin vizieră, blackout și reshuffle.
- Stil prietenos, cosmonauți simpatici. Modelul ARTHUR a fost încercat și respins pentru această prezentare.
- Cadru din interiorul navei și mișcare lentă a camerei, care poate fi oprită.

## Implementat

- Proiect Unity 6000.6.7f1 cu URP.
- MatchPhase/MatchFlow și fereastra I'm Human > Match Flow Preview.
- ShipPreview: masă și decor selectate din kitul SF local; șase cosmonauți Space Buddy. Primitivele vechi rămân doar ca fallback.
- Scaune simple salvate în scenă; scaunele vechi din kit sunt dezactivate.
- Panouri, plafon, iluminare decorativă, fereastră spre spațiu și ghidaje pe podea.
- Camere general/close-up, mișcare lentă ON/OFF și blackout vizual de prezentare.
- Demonstrație locală regizată: întrebare → loc selectat → răspuns → clasificare HUMAN/AI → reveal → rezultat fără scor.
- Două terminale CREW LINK, câte unul pe fiecare latură a mesei, pentru echipele A și B. Ambele permit scriere și citire cu scroll, direct în world-space. Camera urmează automat A întreabă → B răspunde → A votează → respondent B/reveal → B întreabă → A răspunde → B votează → respondent A/reveal. Nu există modală suprapusă sau răspunsuri generate de AI.
- Vizieră animată, cască cu interior gol și față simplă pentru demonstrația HUMAN.
- Echipaj complet Space Buddy: trei bleu prăfuit în echipa A și trei roșu/coral pastel în B. Postură cu IK pentru brațe și idle procedural independent per personaj.
- Animații de ascultare, gândire, răspuns cu gest discret, reveal stabil și reacții de bucurie/nedumerire. Viziera importată se deschide și se închide pe balama; HUMAN dezvăluie o față stilizată, AI un interior gol, cu mecanism sonor discret.
- Modelul derivat SpaceBuddyPrepared.glb separă viziera și căptușeala și elimină inserția facială originală care bloca reveal-ul. Sursa descărcată rămâne nemodificată. Capturile Unity confirmă cele șase modele, paletele și ambele variante de reveal.

## Limite reale

- Nu există încă multiplayer, server autoritativ, lobby funcțional, voice chat sau serviciu AI.
- Tura demo folosește exemple fictive locale, nu identități reale și nu protocolul viitorului joc.
- Nu există încă scor, durată de meci sau reshuffle. Alternarea echipelor este implementată în demonstrația locală.
- Blackout-ul actual este o tranziție vizuală, fără schimbare de locuri.
- Proporțiile, animațiile și materialele sunt de prototip.
- Verificare efectuată în Unity: capturi pentru cele șase modele și ambele variante de reveal; testul de integrare a trecut două ture alternate, inclusiv scroll și vizieră. Rapoarte: AssetReview/VintageCrew/validation.txt și playtest.txt. Testul invocă evenimente UI și nu verifică precizia click-ului fizic.
- Controlul automat al ferestrei Unity a avut timeout-uri. O copie de verificare a întâmpinat probleme de memorie; nu mai pornim instanțe suplimentare pentru verificări de rutină.
- Generatorul nu mai rulează automat la import/recompilare, după investigarea unui crash de AssetImportWorker.

## Cum verificăm acum

1. Oprește Play și redeschide ShipPreview; acceptă Reload dacă Unity detectează modificări externe.
2. Apasă Play și așteaptă aproximativ 1,4 secunde: camera se apropie automat de ecranul de scriere.
3. Scrie întrebarea pe A și trimite-o; camera trece pe partea B pentru răspuns. Scrie și trimite răspunsul. Camera revine la A pentru citire cu scroll și vot HUMAN/AI.
4. Camera merge la respondentul din B și viziera se deschide după încadrare. După pauza de reveal, casca se închide și tura următoare începe automat pe B.
5. Parcurge și B întreabă → A răspunde → B votează → respondent A/reveal. Verifică Console pentru erori. INAPOI în timpul scrierii/votului oprește demonstrația.
6. Prezentare echipaj oprește tura și apropie camera de un personaj. Urmatorul astronaut parcurge locurile; Viziera: HUMAN / Viziera: AI / Inchide viziera permit verificarea fără tastare.

## Următoarele etape

1. Verificare vizuală a decorului, scaunelor și reveal-ului; corecții după feedback.
2. Decizii de design necesare pentru prima tură reală: componența echipelor, alegerea întrebării, egalități/abțineri, scor și frecvența reshuffle-ului.
3. Alegerea soluției de networking și construirea fluxului autoritativ, cu date filtrate per client.
4. Lobby, text real, vot validat pe server, reveal sincronizat, blackout/reshuffle.
5. Serviciu AI separat și voice chat privat.

Regulile confirmate și deciziile TBD rămân în GAME_DESIGN.md. Detaliile de fișiere și integrare sunt în DEVELOPMENT.md.

## Increment: echipaj expresiv

- Culori de echipă mai saturate: albastru și roșu retro.
- Cinci reacții locale, probabile din Prezentare echipaj: nervos, inimioară,
  mâinile sus, pumn în masă și salut; insigne deasupra căștii.
- Priviri către celelalte personaje, mișcare discretă de trunchi și saluturi rare.
- Compilare verificată; verificarea vizuală a noilor gesturi în Play este încă necesară.

Corecție după feedback: inimioara și pumnul în masă retrase complet. Inserția
neagră originală din cap eliminată (988 triunghiuri); rămâne interiorul concav.
Model derivat regenerat cu verificarea sursei intacte; compilare fără erori.

## Audio ambiental

- Muzică sintetizată originală, ambient de ventilație și șase efecte electronice.
- Integrare runtime cu terminale, vot, reveal și Blackout demo; volum separat pe
  categorii și muzică redusă în reveal. Fără modificări de scenă.
- Audiția în Play și reglarea finală a mixajului rămân necesare.

## Reveal AI cu monitor

- Microfonul interior eliminat din GLB derivat (80 triunghiuri, sursă intactă).
- Monitor AI cu clipit, vesel la bluff reușit și nervos la identificare; ascuns
  înainte de reveal. Această decizie înlocuiește interiorul AI complet gol.
- Butoane de probă pentru ambele expresii în Prezentare echipaj.
- Compilare și verificări de model trecute; aspectul în Play rămâne de verificat.

Corecție vizuală monitor AI: formă sferică lucioasă în locul cubului, cu ochi/gură
urmărind curbura. Modificare în AiHelmetMonitor.cs; compilare trecută.

## ShipPreview online — 8 noiembrie 2026

Adăugate transportul WebSocket, sesiunea de dezvoltare și prezentarea de lobby,
ture și scor în ShipPreview. În Play se alege Online sau Demo offline. Pașii
de integrare și proba Unity + browser sunt în SHIP_PREVIEW_ONLINE.md.

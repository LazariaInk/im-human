# How to play — simulare pentru capturi web

## Pornire în Unity

1. Oprește Play Mode, dacă este pornit.
2. Deschide Assets/Scenes/WebHowToPlay.unity.
3. Apasă Play. Scena încarcă ShipPreview separat și pregătește simularea.
4. Selectează Game, preferabil la 1920x1080 / 16:9, și dă click în interior.
5. Folosește tastele 1–5. Așteaptă încadrarea camerei și animația, apoi F9.

Scena nu conectează backendul. Toate numele, textele și scorurile sunt exemple
locale. Folosește terminalul real CrewTerminalView, buletinul CrewBallotView,
reveal-ul CrewGroupReveal și tabela MatchHologram. Nu schimbă profilul salvat.
Nu este un tutorial interactiv de producție; este un studio pentru website.

## Cadre și texte pentru site

| Tastă | Cadru | Titlu sugerat | Descriere scurtă |
| --- | --- | --- | --- |
| 1 | Întrebarea în terminal | Pune întrebarea | Echipele întreabă pe rând. O singură întrebare ajunge la toți cei trei adversari. |
| 2 | Trei răspunsuri, alegeri libere | Om sau AI? | Citește fiecare răspuns. Discută cu echipa și alege OM sau AI pentru fiecare astronaut. Derulează pentru toate cele trei răspunsuri. |
| 3 | Buletin confirmat | Confirmă toate alegerile | Votul se trimite o singură dată, după ce ai ales identitatea tuturor celor trei respondenți. |
| 4 | Trei viziere deschise | Află cine te-a păcălit | Căștile se deschid împreună și dezvăluie oamenii și AI-urile. După blackout, identitățile publice și locurile sunt remapate. |
| 5 | Tabelă finală | Câștigați împreună | Fiecare identificare corectă aduce +1, fiecare greșeală −1. Echipa primește media punctelor votanților. Meciul durează trei runde complete. |

În cadrul 2 poți selecta opțiunile pe terminal și confirma un buletin real de
simulare. Cadrul 3 arată alegerile confirmate. Dacă îl deschizi direct, are un
buletin exemplu. Cadrul 4 afișează un HUMAN și doi AI, independenți de alegeri.
Scorul final din cadrul 5 este un exemplu separat pentru prezentarea tabelei,
nu rezultatul unui meci complet jucat în această scenă.

Pentru o pagină scurtă sunt suficiente cadrele 2, 4 și 5. Folosește capturi
reale de gameplay atunci când pagina descrie jocul; imaginile sunt exemple
simulate folosind interfața reală, nu dovada unui meci live.

## Unde se salvează

În editor, F9 exportă PNG la dublul rezoluției Game View în:
D:/Workspace/temp/I'm Human/Screenshots/HowToPlay

Folderul apare după primul export. Calea fișierului apare și în Console.
Textele sugerate de mai sus se pun în HTML lângă imagini, nu sunt arse în PNG.

## Fișiere și verificare

Noi: Presentation/HowToPlayStudio.cs, Scenes/WebHowToPlay.unity și metadatele.
Modificate: ShipPreviewController.cs (opțiune temporară CleanCapture),
CrewTerminalView.cs (afișarea unui draft exemplu fără tastare).
Scena originală ShipPreview, prefaburile, modelele, materialele, backendul și
Build Settings nu se modifică. Scena foto încarcă ShipPreview aditiv prin API-ul
editorului, deci nu cere adăugarea scenelor în Build Settings.

Compilarea cu referințele Unity 6000.6.7f1 a trecut. Încadrarea vizuală,
încărcarea modelelor în Play Mode și fișierele PNG rezultate rămân de probat.
Verifică pe rând 1–5: camera, lizibilitatea, derularea și confirmarea a trei
alegeri, cele trei viziere și numele corecte, apoi F9 și existența PNG-ului.
Ieși din Play Mode înainte să redeschizi ShipPreview pentru joc normal.

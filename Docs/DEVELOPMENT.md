# Primul pas — fazele meciului

## Echipaj complet Space Buddy, palete vintage și reveal — 6 noiembrie 2026

Această etapă înlocuiește limitarea anterioară la un singur loc. Toate cele șase
locuri folosesc modelul importat. A este bleu prăfuit, B roșu/coral pastel. Culorile
indică numai echipa; textura este păstrată, iar căptușeala interioară rămâne neutră.

`Tools/prepare-space-buddy.mjs` produce SpaceBuddyPrepared.glb din sursa originală:
separă cele 662 triunghiuri ale vizierei (1986 vertices), creează VisorHinge în
spațiul capului, elimină inserția facială originală de 108 triunghiuri și separă
căptușeala de 988 triunghiuri într-un material neutru. Verifică bufferele, numărul
de triunghiuri și integritatea originalului. Sursa nu este modificată.

SpaceBuddyHelmet.cs generează interiorul concav și fața activă numai la HUMAN,
animă deschiderea în 1,25 secunde și închiderea în 0,8 secunde și sintetizează un
sunet discret al mecanismului. FaceAnchor încadrează fața, nu osul de la baza căștii.
HelmetRevealView deleagă la modelul importat și păstrează fallback-ul primitivelor.
SpaceBuddySeatedIdle are stări Idle, Listening, Thinking, Speaking, Reveal,
Celebrate și Puzzled. Mâna face gesturi mici, iar IK-ul păstrează postura în timpul
respirației. Configurarea nu se serializează la recompilare live, prevenind
folosirea generatorului aleatoriu pierdut după domain reload.

LocalTurnDemo aplică stările pe echipe/respondent și poate selecta oricare dintre
cele șase modele. Viziera se închide animat înaintea turei următoare. Nu există
scor sau identități reale multiplayer; identitățile demo rămân fixtures locale.

### Fișiere, integrare și verificări

Modificate: SpaceBuddySeatPreview.cs, SpaceBuddySeatedIdle.cs, HelmetRevealView.cs,
ShipPreviewController.cs, LocalTurnDemo.cs și documentația. Adăugate: SpaceBuddyHelmet.cs,
SpaceBuddyPrepared.glb, Tools/prepare-space-buddy.mjs, VintageCrewReview.cs și
VintageCrewSmokeTest.cs. Nu sunt necesare modificări manuale de scenă sau ProjectSettings.

În afara Play Mode, I'm Human > Capture Vintage Crew verifică 3 modele bleu + 3
coral într-o scenă temporară și produce capturi general/closed/HUMAN/AI în
AssetReview/VintageCrew. Scena temporară se închide fără salvare și luminile sunt
restaurate. Raport: validation.txt. Capturile au identificat și permis corectarea
ocluziunii feței originale și a căptușelii prea colorate.

Play > I'm Human > Run Vintage Crew Smoke Test introduce mesaje locale de test
și invocă butoanele, fără transmitere externă. Verifică două ture, terminale
opuse, mesaje goale respinse, scroll pe răspuns lung, respondent advers, vizieră
deschisă și portret numai la HUMAN. Raport: playtest.txt; progres: playtest-progress.txt.
Testul invocă evenimentele UI și nu dovedește precizia click-ului fizic pe Canvas.

Pentru inspecție, Play > Prezentare echipaj, apoi Urmatorul astronaut și Viziera:
HUMAN/AI/Inchide viziera. Intrarea într-o tură închide toate vizierele. Copiile de
siguranță, capturile și rapoartele sunt în AssetReview/VintageCrew.

Rezultatul verificării acestui increment: PASS în validation.txt și playtest.txt.
Au fost parcurse două ture complete în Unity, cu mesaje Unicode de test, respingerea
mesajelor albe, scroll până jos, respondent advers și portret activ numai la HUMAN.
Captura in-ship.png arată echipajul în scena reală. Capturile blue/coral-human/empty
au fost inspectate și au permis corectarea ocluziei feței și a geometriei zâmbetului.
Nu mai sunt necesare animațiile de dans sau exportul prin Mixamo pentru acest prototip.

## Corecție brațe și idle Space Buddy — 6 noiembrie 2026

Importul Space Buddy a fost confirmat prin captura utilizatorului, care a arătat
o postură nefirească a mâinilor. În SpaceBuddySeatPreview.cs, orientarea simplă
a brațelor a fost înlocuită cu IK analitic cu două segmente. Țintele mâinilor
sunt lângă coapse, deasupra brațelor scaunului; hint-urile coatelor sunt în exterior.
Se păstrează rotația locală neutră a încheieturilor. Latura brațului este dedusă
din poziția lui după import, ca să nu presupunem handedness-ul glTF.

Fișier nou: `Assets/Scripts/Presentation/SpaceBuddySeatedIdle.cs`. Reține postura
de bază și aplică în LateUpdate o respirație de 4,8 secunde, oscilații ale toracelui
sub un grad și priviri aleatorii (yaw ±6°, pitch ±2,5°), alese la 3,5–7 secunde
și interpolate lent. IK-ul se reaplică după idle pentru a păstra poziția mâinilor.
Nu există root motion sau deplasarea picioarelor. Generatorul aleatoriu al idle-ului
este separat de UnityEngine.Random, ca să nu influențeze selecția respondentului.

Nu au fost descărcate animații externe și nu a fost încărcat modelul pe vreun
serviciu. Pentru clipuri Mixamo va trebui configurat un Avatar Humanoid și retargeting;
idle-ul de acum este procedural, nu un clip Mixamo. Sursa GLB, scenele, materialele
și ProjectSettings nu au fost modificate de această corecție.

Test: oprește/pornește Play > Vezi Space Buddy; verifică ambele mâini și coate din
față și lateral, apoi urmărește 15–30 secunde respirația și schimbarea privirii.
Mâinile nu trebuie să urce spre abdomen sau să tremure, iar corpul să alunece.
Compilarea C# a trecut; corecția posturii și animația rămân de confirmat vizual.

## Test Space Buddy pe un singur loc — 6 noiembrie 2026

Sursa originală: `outhere-space-buddy/source/Salsa Dancing.glb`, GLB 2.0 valid,
4034876 bytes, schelet cu 22 de oase, o animație și trei imagini JPEG încorporate.
Se copiază în `Assets/Resources/SpaceBuddy/SpaceBuddy.glb`. Originalul nu este modificat.
Dependența oficială `com.unity.cloud.gltfast` 6.19.0 (Unity minim 6000.0) a fost
adăugată în `Packages/manifest.json`; Unity trebuie să o rezolve și să importe GLB-ul.
Nu sunt necesare Draco/KTX pentru acest model. Lockfile-ul este administrat de Unity.

`SpaceBuddySeatPreview.cs` este adăugat la runtime pe primul loc de către
ShipPreviewController: încarcă modelul importat, dezactivează animațiile, reface
poziția neutră din bindposes și orientează membrele pentru șezut. Scalează uniform
modelul, păstrează scaunul și ascunde primitivele originale numai după succes.
Viziera de test este opacă și ochii sunt ascunși. Un import eșuat păstrează cosmonautul
original și raportează motivul în Console. Modelul nou este exclus temporar din
selecția pentru reveal a demo-ului deoarece casca lui nu are încă deschidere adaptată.

ShipPreviewController folosește capul modelului la apropiere și include butonul
Vezi Space Buddy, care oprește tura locală și încadrează locul de test.
`SpaceBuddyPreviewTools.cs` permite validare explicită prin executeMethod, cu
raport și capturi în AssetReview, fără salvarea modificărilor temporare de scenă.
Acest cod nu pornește la import și nu modifică automat scena în editor.

Validare: scripturile compilează cu referințele Unity instalate. Registry-ul oficial
confirmă versiunea/dependențele. Ambele încercări de pornire a editorului pentru
import/render au fost refuzate înainte de import: No valid Unity Editor license found,
coduri com.unity.editor.headless / com.unity.editor.ui. Nu există capturi sau
confirmare de import pentru acest increment. Loguri: AssetReview/SpaceBuddy-unity-validation.log
și SpaceBuddy-editor-validation.log. Nu a fost necesară modificarea scenei sau ProjectSettings.

Test manual: deschide proiectul prin Unity Hub în sesiunea ta obișnuită, așteaptă
instalarea glTFast și importarea GLB-ului, apoi Play > Vezi Space Buddy. Verifică
materialele, proporțiile, postura de șezut și celelalte cinci locuri. Verifică Console
pentru mesajul Space Buddy seated preview installed sau mesajul de fallback.
Dacă Unity Hub indică și el o problemă de licență, aceasta trebuie rezolvată în Hub
înainte de verificarea modelului. Pachetul nou și importul trebuie încă validate în Unity.

## Flux corectat pe echipe — 6 noiembrie 2026

Această secțiune înlocuiește împărțirea veche în monitor de scriere/citire.
CrewTerminalView este instanțiat de două ori: A la (0, 1.13, -0.88), orientat
spre Z negativ; B la (0, 1.13, +0.88), orientat spre Z pozitiv. Fiecare are propriul
InputField, viewport cu scroll, butoane și indicator de echipă. Nu sunt asseturi
sau dependențe noi; terminalele sunt construite la Play din geometria locală.

LocalTurnDemo gestionează A întreabă → B răspunde → A citește/votează → respondent
din B/reveal → închidere vizieră → B întreabă → A răspunde → B citește/votează →
respondent din A/reveal. Respondentul este ales numai dintre locurile echipei
care răspunde (A: Z negativ; B: Z pozitiv). Identitățile sunt în continuare
exemple fictive, fără server, scor sau generare AI.

Tastarea și votul sunt blocate pe terminalul inactiv și în timpul tranzițiilor.
Focusul pentru scriere este acordat numai după apropierea camerei. Camera
folosește un punct intermediar în culoarul lateral/deasupra mesei, ca să evite
traversarea monitoarelor. Reveal-ul începe după încadrarea respondentului.
După 3 secunde de reveal și revenirea scurtă la cadru general, rolurile se inversează.
Ieșirea prin INAPOI oprește secvența; CONTINUA DEMONSTRATIA o reia.

Fișiere modificate: CrewTerminalView.cs, LocalTurnDemo.cs, ShipPreviewController.cs
și documentația. Compilarea este verificată. Test obligatoriu în Unity: oprește/
pornește Play, parcurge două ture consecutive, verifică etichetele A/B, terminalele
pe laturi opuse, scroll pe ecranul echipei care votează, respondent din echipa opusă,
închiderea vizierei și faptul că nu poți trimite/vota în timpul mișcării camerei.
Încadrarea și interacțiunea finală trebuie confirmate în editor.

## Două monitoare și apropiere automată — 6 noiembrie 2026

CrewTerminalView construiește un monitor de scriere și unul separat de citire,
ambele pe masă, cu interfețe WorldSpace. Monitorul de citire are ScrollRect,
RectMask2D și scrollbar vertical; păstrează fontul lizibil în loc să micșoreze
mesajele lungi. Butoanele HUMAN/AI și rezultatul apar pe monitorul de citire.
Limita de răspuns în prototip este acum 2000 de caractere, nu o regulă finală.

LocalTurnDemo pornește automat după 1,4 secunde la intrarea în Play. După
trimiterea întrebării, trece la scrierea răspunsului după 0,65 secunde. După
trimiterea răspunsului, camera se apropie de AnswerScreen; după vot păstrează
tranziția la cosmonaut/reveal și apoi revine la monitorul de citire. Ieșirea din
demonstrație oprește corutinele și nu redeschide automat terminalul; butonul de
începere rămâne disponibil pentru rejucare.

Fișiere schimbate: CrewTerminalView.cs, LocalTurnDemo.cs și documentația. Nu sunt
necesare asseturi, pachete sau modificări de scenă noi. Testare: Play → așteaptă
apropierea → scrie/trimite întrebarea → așteaptă câmpul de răspuns → introdu un
răspuns lung → trimite → verifică scroll cu rotița deasupra textului și prin
tragerea barei → votează → verifică reveal, rezultat și revenirea la masă.
Compilarea C# este verificată; interacțiunea world-space și încadrarea ambelor
ecrane rămân de verificat în editor.

## Terminal fizic cu scriere pe ecran — 6 noiembrie 2026

Înlocuiește interfața extinsă descrisă în secțiunea istorică de mai jos.
CrewTerminalView construiește acum un Canvas WorldSpace pe sticla monitorului:
InputField multiline, texte și butoane uGUI. GraphicRaycaster și camera scenei
asigură click-ul direct; se creează un EventSystem cu InputSystemUIInputModule
numai dacă nu există deja unul. Folosește pachetele uGUI/Input System instalate.
Nu există launcher suprapus sau OnGUI pentru tură.

ShipPreviewController.FocusTerminal apropie camera de normala ecranului fără
mișcarea lentă de cadru general. LocalTurnDemo coordonează scrierea, votul pe
monitor, apropierea de cosmonaut, reveal-ul și revenirea la rezultat pe monitor.
Inputul primește focus după apropierea camerei. Materialele sunt create numai la
runtime; scena și ProjectSettings nu necesită modificări.

Fișiere schimbate: CrewTerminalView.cs, LocalTurnDemo.cs, ShipPreviewController.cs
și documentația. Test: oprește/pornește Play; click pe INCEPE CONVERSATIA de pe
monitor → apropiere → tastare întrebare → TRIMITE → SCRIE RASPUNSUL → tastare →
TRIMITE → HUMAN/AI → reveal → revenire la terminal → INAPOI LA MASA.
Verifică click-ul în perspectivă, diacriticele, mesajele goale, tastarea pe mai
multe rânduri și ieșirea/reintrarea. Compilarea C# cu referințele uGUI/InputSystem
este verificată. Randarea, orientarea ecranului și interacțiunea în Play Mode
rămân de confirmat în editor.

## Istoric: terminalul cu interfață extinsă (înlocuit)

`Assets/Scripts/Presentation/CrewTerminalView.cs` adaugă la Play un monitor mic pe
masă, cu carcasă, ecran, suport și indicator luminos. Monitorul se deschide prin
eticheta CREW LINK proiectată pe ecran sau prin butonul Deschide terminalul.
Interfața extinsă folosește aceleași culori navy/cyan, cu câmpuri multiline și
scroll pentru conținut lung. Este o interfață extinsă a monitorului, nu un input
field world-space; nu necesită EventSystem sau pachete UI noi.

`LocalTurnDemo.cs` acceptă întrebări și răspunsuri scrise de utilizator, păstrează
mesajele până la vot/reveal și respinge trimiterea mesajelor goale sau doar cu spații.
Limitele locale de câmp (240/400 caractere) sunt măsuri de prezentare, nu reguli
finale de gameplay. Nu există persistență, trimitere în rețea sau generare AI.
Identitatea de reveal rămâne un exemplu fictiv alternant, independent de text.

Testare: oprește și pornește Play; Deschide terminalul → scrie întrebarea →
Trimite intrebarea → Scrie raspunsul → introdu text → Trimite raspunsul → votează.
Verifică diacritice, Enter pentru rând nou, lipire de text, mesaj gol/doar spații,
scroll cu texte lungi și închiderea/reluarea terminalului. La reveal, panoul mare
se retrage ca să nu acopere casca. Monitorul este generat la runtime; nu trebuie
adăugat manual în scenă. Materialele temporare sunt eliberate la distrugere.
Compilarea este verificată; interacțiunea vizuală trebuie confirmată în Play Mode.

## Tura locală regizată — 6 noiembrie 2026

Rezumatul actual al proiectului este în `Docs/PROGRESS.md`.

Fișiere adăugate: `Assets/Scripts/Presentation/LocalTurnDemo.cs` (exemplu de tură
folosind MatchFlow) și `HelmetRevealView.cs` (cască goală, vizieră și față demo).
ShipPreviewController adaugă LocalTurnDemo numai la runtime, când începe Play,
expune FocusSeat/Overview și blochează comenzile manuale de cameră cât timp tura
regizată este activă. Nu există operații automate în Unity Editor sau în import workers.
Nu este necesară modificarea manuală a scenei pentru activare.

Test: Play → Porneste tura DEMO → trimite exemplul → arată răspunsul → mergi la
vot → HUMAN/AI → reveal → închide. Repetă: primul exemplu este HUMAN, al doilea AI.
Verifică viziera, fața/casca goală, închiderea și revenirea la masă. Opțiunea de
închidere este blocată în timpul animației; după animație trebuie să redevină activă.
Geometria și materialul feței sunt generate local și eliberate la distrugerea componentei.

Este exclusiv o demonstrație vizuală, fără identități reale, conexiune AI, voturi
multiplayer sau punctaj. Nu fixează regulile TBD și nu trebuie reutilizată ca
autoritate în viitorul client multiplayer. Compilarea C# este verificată; testarea
vizuală în Play Mode rămâne necesară.

## Decor și cameră lentă — 6 noiembrie 2026

Scena ShipPreview include panouri deschise și albastre, nervuri de structură,
lumini calde pe plafon, indicatoare pe pereți și ghidaje cyan pe podea.
Geometria și materialele sunt locale, fără pachete noi. Cele 82 de detalii sunt
descrise în `Assets/Art/ShipPreview/lounge-details.json`; ShipPreviewBuilder
folosește același layout la generarea unei scene noi. Materialele noi sunt
Lounge Porcelain și Lounge Blue în `Assets/Art/ShipPreview/Materials`.

ShipPreviewController mișcă discret camera numai în cadrul general: ciclu de
45 secunde, deplasare laterală de maximum 0.32 m, verticală de 0.06 m și înainte
de 0.20 m. Mișcarea se oprește în close-up și în timpul blackout-ului. Butonul
Camera lenta permite dezactivarea ei. Cosmonauții și scaunele simple sunt păstrate.

Fișiere modificate: scena, generatorul, controllerul camerei, layout-ul JSON,
cele două materiale noi și documentația. Compilarea și structura scenei sunt
verificate; randarea finală rămâne de confirmat în Unity.

Integrare/test: oprește Play; dacă Unity întreabă despre scena modificată extern,
alege Reload, fără să salvezi versiunea veche peste fișier. Deschide ShipPreview
din Project > Assets > Scenes și pornește Play. Urmărește cadrul general timp
de 15–45 secunde, testează Camera lenta ON/OFF, apoi apropierea și revenirea.
Backup decor anterior: `AssetReview/ShipPreview-before-lounge-polish.unity.backup`.

## Starea curentă a prezentării — 6 noiembrie 2026

La cererea utilizatorului, ARTHUR a fost scos din prezentare și au revenit cei șase
cosmonauți construiți din primitive. Scaunele vechi Chair_01 sunt dezactivate;
fiecare loc are acum un scaun din geometrie simplă, cu șezut capitonat, spătar,
două brațe și patru picioare. Scaunele sunt salvate direct în ShipPreview.unity.
Nu se mai încarcă personaje la Start, iar meniul Apply Imported Crew a fost eliminat.
Secțiunea istorică despre importul ARTHUR de mai jos nu mai descrie scena activă.

Fișiere schimbate: `Assets/Scenes/ShipPreview.unity`,
`Assets/Editor/ShipPreviewBuilder.cs`, `Assets/Scripts/Presentation/ShipPreviewController.cs`
și acest document. Au fost eliminate scripturile ImportedCrewPresentation și ImportedCrewMenu.
Materialele existente Hull, Seat Upholstery și Signal Cyan sunt reutilizate.
Asseturile importate ARTHUR sunt păstrate, dar nu mai sunt folosite în prezentare.

Verificare: oprește Play, redeschide ShipPreview din Project > Assets > Scenes,
acceptă Reload dacă apare și apasă Play. Verifică șase cosmonauți, șase scaune fără
geometria veche și camerele Cadru general/Urmatorul astronaut. Compilarea și
unicitatea identificatorilor din scenă sunt verificate; aspectul final trebuie
confirmat în editor. Backup: `AssetReview/ShipPreview-before-friendly-chairs.unity.backup`.

Acest increment adaugă doar ordinea fazelor și o fereastră de explorare în editor.
Nu reprezintă încă un meci jucabil și nu execută acțiunile descrise de numele fazelor.

## Fișiere

- `Assets/Scripts/Match/MatchPhase.cs`: vocabularul fazelor, fără identități sau voturi.
- `Assets/Scripts/Match/MatchFlow.cs`: tranziții permise; respinge salturile invalide.
- `Assets/Editor/MatchFlowPreviewWindow.cs`: instrument exclusiv pentru Unity Editor.

Nu sunt modificate scene, prefaburi, materiale, pachete sau ProjectSettings.

## Integrare și verificare în Unity

1. Deschide proiectul în Unity 6000.6.7f1 și așteaptă importarea scripturilor.
2. Verifică să nu existe erori de compilare în Console.
3. Deschide `I'm Human > Match Flow Preview`. Nu este necesar Play Mode.
4. Parcurge `Lobby → TeamSetup → Question → RespondentSelection → Answer → Voting → Reveal → Results`.
5. Verifică faptul că butoanele pentru salturi nepermise sunt dezactivate.
6. Din Results, testează separat Question, Blackout → Reshuffle → Question și Finished.
7. În Finished nu mai sunt permise tranziții; Reset walkthrough creează un flux nou în Lobby.

Ramurile din Results sunt controlate manual pentru explorare. Nu stabilesc frecvența
blackout-ului, punctajul, alternarea echipelor sau durata meciului. Aceste politici
vor fi implementate după confirmarea deciziilor de design.

## Limite și următorul increment

`MatchFlow` nu este un server și nu validează drepturi de acces. În multiplayer,
orchestratorul autoritativ va conduce tranzițiile după validarea acțiunilor;
clientul va primi numai starea permisă. Instrumentul de editor nu va fi inclus în build.

Următorul increment propus: o scenă graybox separată cu masă, locuri și cameră,
înainte de integrarea asseturilor finale și a networking-ului.

## Scena de prezentare — progres

- `Assets/Art/ShipKit/Models/`: cinci modele FBX selectate din kitul local (masă, scaun, podea, perete și coloană).
- `Assets/Art/ShipKit/Textures/`: texturi albedo din același kit; inventarul sursă este în `AssetReview/imported-assets.json`.
- `Assets/Art/ShipPreview/Materials/`: materiale URP create pentru prezentare.
- `Assets/Editor/ShipPreviewBuilder.cs`: generator de scenă separat, fără importarea scripturilor/shaderelor vechi din kit.
- `Assets/Scripts/Presentation/ShipPreviewController.cs`: cameră cu tranziții, butoane și blackout vizual demonstrativ.
- `Assets/Scenes/ShipPreview.unity`: scenă generată cu șase locuri și astronauți din primitive. Numărul locurilor nu stabilește componența finală a meciului.

### Deschidere și testare

1. În Unity, așteaptă importarea și compilarea scripturilor.
2. Deschide `I'm Human > Open Ship Preview`, sau dublu clic pe `Assets/Scenes/ShipPreview.unity`.
3. Apasă Play și verifică butoanele Cadru general, Urmatorul astronaut și Blackout demo.
4. Verifică Console pentru erori și materialele după terminarea compilării shaderelor.

Scripturile au trecut compilarea C# cu referințele Unity; scena a fost generată de editor.
Captura inițială `AssetReview/ShipPreview.png` este aproape complet galbenă: verificarea
randării/materialelor rămâne deschisă. Interacțiunile în Play Mode nu sunt încă verificate.
Verificarea într-o copie izolată a proiectului a întâmpinat probleme de memorie virtuală;
nu este necesar să deschizi `AssetReview/ValidationProject`.
`SampleScene`, pachetele și ProjectSettings nu au fost modificate.

### Corecție după crash-ul AssetImportWorkerHW0

Generatorul nu mai folosește InitializeOnLoad și nu execută operații automat la
import/recompilare. Crearea/deschiderea sunt manuale, din meniul I'm Human, și
sunt refuzate în procesele de import, în timpul compilării/importului sau în Play Mode.
Captura este o comandă separată, `I'm Human > Capture Ship Preview`, nu o parte
automată a generării scenei. Scena și materialele existente sunt păstrate.

Logul editorului confirmă încărcarea ShipPreview după crash-ul procesului auxiliar;
stack trace-ul nativ nu dovedește cauza exactă a crash-ului. Corecția elimină un risc
din instrumentul adăugat, dar stabilitatea trebuie confirmată după repornirea Unity.
Salvează lucrul, închide și redeschide editorul, așteaptă importul, apoi deschide
ShipPreview și verifică dacă apare un crash nou în Console.

### Cadru din interiorul navei

`ShipPreview.unity` și `ShipPreviewBuilder.cs` folosesc acum camera în interior,
la poziția (5.5, 2.75, -4.5), orientată spre masă, cu FOV perspectivă de 70°.
Au fost adăugate tavanul, pereții de închidere și două benzi luminoase folosind
geometria cube și materialele Hull/Signal Cyan deja existente. Nu există dependențe
noi. Copia scenei anterioare este `AssetReview/ShipPreview-before-interior.unity.backup`.

Pentru verificare, oprește Play fără a salva peste scena schimbată extern, apoi
redeschide `Assets/Scenes/ShipPreview.unity` și apasă Play. Verifică la un raport
16:9 cadrul general, butonul Urmatorul astronaut și revenirea prin Cadru general.
Revenirea după blackout trebuie să folosească același cadru interior.
Structura YAML și compilarea C# sunt verificate; randarea noului cadru rămâne
de verificat în editor.

### Personajele importate și scaunele

- `Assets/Resources/ShipCrew/Arthur.FBX`: modelul ARTHUR din pachetul local SCI FI CHARACTERS MEGA PACK.
- `Assets/Art/Characters/Arthur/Arthur.tga`: textura originală, cu import limitat la 1024 pentru prezentare.
- `Assets/Resources/ShipCrew/Arthur Suit.mat` și `Seat Upholstery.mat`: materiale URP pentru personaj și perne.
- `Assets/Scripts/Presentation/ImportedCrewPresentation.cs`: înlocuiește vizual primitivele la Play, ascunde arma, normalizează uniform personajul și orientează oasele pentru șezut.
- `Assets/Art/ShipKit/Models/Chair_01.FBX.meta`: mesh-ul devine readable pentru detectarea direcției spătarului.
- `Assets/Editor/ImportedCrewMenu.cs`: comandă manuală pentru aplicarea personajelor în scena editabilă.
- `Assets/Scenes/ShipPreview.unity`: componenta de prezentare este conectată la rădăcina comenzilor camerei.
- `Assets/Editor/ShipPreviewBuilder.cs`: include componenta și la generarea unei scene noi.
- `Assets/Scripts/Presentation/ShipPreviewController.cs`: eticheta demo indică modelul folosit.

Scaunul original este reorientat folosind geometria părții superioare, scalat uniform
după înălțime și completat cu pernă de șezut și spătar contrastante. Primitivele
personajului și vechiul scaun rămân disponibile, dar sunt ascunse după aplicarea
modelului nou. Toate cele șase locuri folosesc același model, fără informații HUMAN/AI.
Nu se importă scripturi, shader-e, ragdoll-uri sau animații legacy din pachet.

#### Integrare și verificare

1. Oprește Play și așteaptă importarea/compilarea.
2. Redeschide ShipPreview fără să suprascrii modificarea scenei de pe disc cu versiunea veche din editor.
3. Apasă Play: trebuie să apară șase modele ARTHUR, fără arme, în poziție de șezut, cu perne și spătare vizibile.
4. Verifică fiecare loc cu Urmatorul astronaut, apoi Cadru general și Blackout demo. Verifică Console pentru erori de schelet/resurse.
5. Opțional, în afara Play Mode folosește `I'm Human > Apply Imported Crew In Scene`, inspectează rezultatul și salvează scena cu Ctrl+S. Aplicarea repetată nu trebuie să dubleze personajele.

Validare efectuată: compilare C#; import model/materiale confirmat în logul Unity;
numele oaselor necesare verificate în FBX; referința componentei din scenă verificată.
Captura ferestrei Unity nu a răspuns, deci postura și orientarea finală trebuie
confirmate în Play Mode. Nu este o animație finală de șezut și modelul ARTHUR nu
are încă exteriorul de astronaut și mecanismul de vizieră prevăzute de GDD.
Backup: `AssetReview/ShipPreview-before-imported-crew.unity.backup`.

## Culori accentuate și emote-uri — 6 noiembrie 2026

Înlocuite pastelurile cu albastru (.16, .48, .90) și roșu (.90, .22, .20).
Materialele sunt copii runtime; modelul GLB, scena și materialele originale nu sunt modificate.
SpaceBuddySeatPreview configurează noul CrewEmoteView, separat de animație și de UI.
SpaceBuddySeatedIdle adaugă Angry, Heart, HandsUp, TableThump și Wave: gesturi cu
ambele brațe, anticipare/lovitură/revenire pentru pumn și revenire automată la
activitatea precedentă. Reveal-ul blochează emote-urile. IK limitează întinderea
brațelor la lungimea scheletului; gestul inimioară este stilizat, nu finger tracking.
CrewEmoteView generează o inimă sau o insignă cu expresie deasupra căștii și o
orientează către cameră. Nu folosește imagini externe sau fonturi emoji instalate.
Privirile idle urmăresc pozițiile celorlalți astronauți, cu rotație limitată și
interpolată; saluturile ambientale apar la intervale independente de 22–40 secunde.
Nicio reacție nu depinde de identitatea HUMAN/AI.

Fișiere modificate: SpaceBuddySeatPreview.cs, SpaceBuddySeatedIdle.cs,
ShipPreviewController.cs, GAME_DESIGN.md, PROGRESS.md și acest document.
Fișier adăugat: Assets/Scripts/Presentation/CrewEmoteView.cs.

Integrare: lasă Unity să recompileze; oprește și repornește Play în ShipPreview.
Apasă Prezentare echipaj, apoi Nervos / Inimioara / Mainile sus / Pumn in masa /
Salut. Schimbă astronautul și repetă pe ambele echipe. Verifică revenirea la idle,
urmărirea colegilor, brațele în raport cu scaunul/masa și simbolul orientat la cameră.
Începe o tură și verifică faptul că reveal-ul rămâne prioritar.
Validare în această etapă: compilare C# cu referințele Unity instalate, fără erori.
Capturile și testul de două ture din secțiunea anterioară preced aceste emote-uri;
nu constituie verificare vizuală pentru noile gesturi. Pumnul este animație
cosmetică, fără coliziune fizică a mesei.

## Corecție după verificarea utilizatorului

Eliminate complet emote-urile Heart și TableThump și butoanele aferente din
SpaceBuddySeatedIdle, CrewEmoteView și ShipPreviewController. Rămân Nervos,
Mainile sus și Salut. prepare-space-buddy.mjs elimină și inserția neagră originală
(988 triunghiuri), care părea un cap în casca AI, pe lângă inserția de 108 triunghiuri
eliminată anterior. SpaceBuddyPrepared.glb regenerat; sursa originală intactă,
verificată byte cu byte de script. Interiorul concav runtime este păstrat.
GAME_DESIGN actualizat. Compilare C# fără erori, verificări de geometrie trecute.
Integrare: așteaptă reimportul GLB, apoi repornește Play. Probează Viziera AI
(interior fără inserția neagră), Viziera HUMAN (față vizibilă) și cele trei reacții.
Această corecție nu are încă o captură nouă verificată în Play.

## Audio ambiental — 6 noiembrie 2026

Adăugate ShipAudioDirector.cs, Tools/generate-ship-audio.cjs și opt WAV-uri originale
în Assets/Resources/ShipAudio. Generatorul produce muzică sintetizată de 24 secunde,
ambient de 12 secunde și șase semnale scurte, stereo PCM 16-bit/22050 Hz, fără sample-uri
externe. Muzica are fade la capetele buclei; ambientul folosește frecvențe periodice.
Nu există fișiere audio preexistente în proiect. Resursele sunt încărcate numai de
ShipAudioDirector, instalat runtime de ShipPreviewController; scenele și ProjectSettings
nu sunt modificate. Fișiere modificate: ShipPreviewController.cs și LocalTurnDemo.cs,
plus GAME_DESIGN.md, PROGRESS.md și acest document.

LocalTurnDemo declanșează sunete numai după validarea mesajului/votului și la
activarea terminalelor. La reveal muzica scade la 25% din volumul ales, apoi revine
la tura nouă sau la oprirea demo-ului. PowerDown/PowerUp sunt legate de Blackout demo.
Semnalul de reveal este identic pentru HUMAN/AI. Nu s-a adăugat sunet pentru fiecare
caracter tastat. Viziera păstrează sunetul său mecanic existent.

Integrare: așteaptă importarea WAV-urilor și recompilarea, apoi repornește Play.
Butonul Audio / volum din dreapta sus reglează muzica, ambientul și noile efecte;
valorile sunt păstrate în PlayerPrefs. Valoarea 0 oprește categoria. Sunetul existent
al vizierei nu este încă inclus în acest mixer. Verifică AudioListener activ și
Mute Audio dezactivat în editor dacă nu se aude nimic.

Testare manuală: ascultă două bucle de muzică/ambient, verifică nivelul față de
conversație, probează fiecare slider și repornirea Play. Trimite întrebare/răspuns,
votează și urmărește estomparea muzicii la reveal și revenirea ei. Probează Blackout
demo din prezentare. Verifică mesaje goale fără sunet de trimitere. Audiția și mixajul
în Unity rămân de făcut; compilarea și verificările fișierelor sunt separate de audiție.
Regenerare reproductibilă: node Tools/generate-ship-audio.cjs.

## Monitor AI și eliminare microfon

prepare-space-buddy.mjs identifică separat componenta microfonului (80 triunghiuri,
y 34–38, z 3–8 în sursa originală) și verifică unicitatea înainte să o elimine.
Raportul model-preparation.json include microphoneTrianglesRemoved=80. GLB derivat
regenerat; sursa intactă. Modificarea se aplică tuturor modelelor identice, astfel
încât exteriorul nu indică identitatea. Inserția facială și padding-ul rămân eliminate.

Fișier nou: Assets/Scripts/Presentation/AiHelmetMonitor.cs. Monitor procedural
întunecat cu ochi cyan, clipit, zâmbet la bluff reușit și expresie portocalie nervoasă
la identificare. SpaceBuddyHelmet îl creează pe fiecare model și îl activează numai
pentru AI la deschiderea >65%; la închidere/HUMAN este ascuns. LocalTurnDemo trimite
rezultatul doar după reveal. ShipPreviewController adaugă două butoane de inspecție.
Modificate și Tools/prepare-space-buddy.mjs, SpaceBuddyPrepared.glb, GAME_DESIGN.md,
PROGRESS.md și acest document. Nu sunt necesare modificări de scenă/prefab.

Integrare și test: așteaptă reimportul GLB și repornește Play. Prezentare echipaj →
Viziera AI → AI: i-a pacalit / AI: a fost prins. Verifică ambele expresii și clipitul;
închide viziera (ecran ascuns), apoi HUMAN (numai portretul uman). În tura AI,
votează HUMAN pentru vesel sau AI pentru nervos. Verifică și lipsa microfonului.
Compilare C# și verificări de geometrie trecute. Aspectul monitorului și integrarea
în Play nu au încă o captură nouă verificată. Vechile capturi AI gol preced această
schimbare de design și nu reprezintă aspectul actual.

## Reparare import după eliminarea microfonului

Cauză: eliminarea componentelor lăsa primitive cu index accessor count=0 în GLB;
glTFast refuza modelul, iar SpaceBuddySeatPreview afișa primitivele de rezervă.
Tools/prepare-space-buddy.mjs elimină acum primitivele goale înainte de a crea
accessor/bufferView și refuză explicit orice count/byteLength zero. Model regenerat.
Assets/Editor/SpaceBuddyImportRepair.cs verifică importul nativ și oferă meniul
I'm Human > Restore Space Buddy models, cu reaplicare pe locuri dacă rulează Play.
Raport: AssetReview/VintageCrew/import-repair.txt. Importul Unity a trecut efectiv.
Integrare: reimport automat; în Play verifică șase loguri crew member ready și
modelele Space Buddy. Sursa descărcată rămâne intactă.

## Ecran AI sferic

AiHelmetMonitor.cs: cubul plat a fost înlocuit cu o sferă netedă, ușor adaptată
proporțiilor deschiderii căștii, cu material Lit închis, reflexii discrete și
suprafață lucioasă. Ochii și gura sunt proiectate matematic pe suprafața sferei,
cu distanță mică deasupra ei pentru evitarea suprapunerii. Expresiile și clipitul
rămân active; nicio modificare a GLB/scenei/prefaburilor. Compilare fără erori.
Integrare/test: repornește Play, Prezentare echipaj → Viziera AI, apoi ambele
expresii. Verifică forma rotundă și ochii din față/lateral, apoi închiderea vizierei.
Aspectul necesită încă verificare vizuală în Play.

### Portretul original Space Buddy

Reveal-ul HUMAN folosește fața texturată, ochii și căptușeala din GLB-ul
descărcat. prepare-space-buddy.mjs le separă în modelul derivat
SpaceBuddyPrepared.glb. SpaceBuddyHelmet le grupează și le afișează doar
când se deschide viziera pentru HUMAN. SpaceBuddySeatPreview păstrează
materialul original al portretului separat de culoarea costumului.
Microfonul rămâne exclus, iar AI afișează sfera digitală.

Unity a importat modelul derivat și a randat capturile HUMAN și AI.
Integrare: lasă Unity să reimporte GLB-ul, apoi repornește Play. În
Demo offline → Prezentare echipaj, probează Viziera HUMAN, Viziera AI și
închiderea. Capturile sunt în AssetReview/VintageCrew.

### Meniul principal cu dans

ShipMenuDance folosește clipul Salsa din GLB-ul Space Buddy original,
redat în buclă pe masa navei. Camera ține personajul în dreapta panoului
de meniu, cu lumină caldă locală. ShipOnlineController pornește prezentarea
la intrarea în meniu și o oprește la Play sau Demo offline. Scaunele sunt
reactivate înainte să înceapă jocul. ShipPreviewController încadrează scena
de meniu, iar ShipFrontMenu păstrează fundalul vizibil în acest cadru.

Integrare și probă: repornește Play. Verifică dansul în meniul principal și
în Settings. Apasă Play, verifică dispariția dansatorului și apariția
echipajului așezat, apoi Înapoi pentru revenirea la meniu. Resursele și
scena existente sunt folosite fără reimport manual.

### Scena de avarie din meniu

ShipEmergencyStage creează o scenă Unity separată la runtime, cu pereți
metalici, tavan, platformă și lampă. Space Buddy dansează sub reflectorul
roșu. Lumina crește după o pauză de aproximativ 0,65 s, apoi pulsează lent.
ShipMenuDance încadrează decorul și oprește prezentarea la ieșirea din meniu.
ShipPreviewController mută imediat camera între decor și navă.

Integrare: deschide ShipPreview și pornește Play. Verifică trecerea de la
siluetă la lumină roșie, apoi apasă Play în meniu. Camera trebuie să arate
nava. Înapoi pornește din nou secvența de lumină. Demo offline folosește
aceeași ieșire din decor spre navă.

Verificat în Unity Play: reflectorul se intensifică după întârziere, iar
camera revine direct la navă când decorul se închide. Captura
menu-emergency-stage.png și raportul emergency-stage-probe.txt sunt în
AssetReview/VintageCrew.

### Reglaj de lumină și cadru pentru decorul de avarie

ShipEmergencyStage reduce ambianța și reflexiile din meniu și le restaurează
la întoarcerea în navă. Spotul și reflexul roșu se aprind împreună, cu pauză
și pulsație lentă. Platforma este mai ridicată. ShipMenuDance ține talpa
cea mai joasă pe platformă pe parcursul animației, iar ShipPreviewController
ascunde titlul duplicat în decorul de meniu.

Repornește Play pentru a verifica întâi silueta, apoi lumina roșie. Urmărește
bocancii în timpul dansului și apasă Play în meniu pentru a verifica
restaurarea luminii normale din navă.

### Imagine de supraveghere în meniu

ShipSecurityFeed randează decorul într-o textură lată de 512 px, cu
raportul de aspect al ferestrei. SecurityFeed.shader adaugă tonuri de gri,
granulație, linii fine, vignetă și mici întreruperi pe linii. Marcajul
CAM 03 / REC și panoul de meniu sunt desenate la rezoluția ferestrei.
ShipMenuDance atașează textura doar în meniu și restaurează camera la Play.
ShipEmergencyStage folosește lumină neutră în locul reflectorului roșu.

Integrare: deschide ShipPreview, pornește Play și verifică imaginea gri cu
marcajele CAM și REC. Redimensionează Game View, deschide Settings și
verifică lizibilitatea butoanelor. Apasă Play în meniu pentru a verifica
revenirea la imaginea normală a navei. Nicio setare de randare a proiectului
nu necesită modificare manuală.

### Panoul Setări și tipografia meniului

ShipFrontMenu și ShipOnlineController împart opțiunile în Audio, Joc și
Conexiune. Audio are slidere cu procente și feedback imediat. Joc are
nickname și dropdown pentru limba mesajelor. Conexiune are adresa WebSocket
și regiunea Auto. Persistența existentă este folosită la salvare.

Rajdhani Bold este folosit pentru titluri și acțiunile principale, iar
fontul standard rămâne pentru dialog, câmpuri și texte cu chirilice.
Fișierul TTF și licența SIL OFL se află în Assets/Resources/Fonts.
Sursa este depozitul oficial Google Fonts, directorul ofl/rajdhani.

Integrare: lasă Unity să importe TTF-ul, apoi repornește Play și deschide
Settings. Verifică cele trei file, glisarea volumelor, dropdown-ul și
păstrarea setărilor după repornire. Compilarea C# a trecut. Aspectul și
interacțiunea în Game View rămân de verificat.

### Ghidul de bord și Party

ShipFrontMenu adaugă în dreapta ghidul de bord cu patru indicii și butoane
de navigare. Party are filele Echipă și Chat. Lista arată liderul, locurile
libere, invitațiile în așteptare și membrii acceptați în simulare. Numărul
din meniul principal include liderul și invitații acceptați. Chatul de
party păstrează local mesajele și notificările de intrare și ieșire.
ShipOnlineController indică explicit că panoul este o simulare.

Integrare: repornește Play. Schimbă indiciile din dreapta. În Party adaugă
un nickname, verifică starea în așteptare, acceptă de probă, apoi trimite
un mesaj în fila Chat și scoate membrul. Numărul din meniu și notificările
de chat trebuie să se actualizeze. Compilarea C# a trecut. Aspectul în Play
rămâne de verificat.

### Party în meniul principal

ShipFrontMenu afișează echipa în stânga, cu un card pentru lider și câte
un loc pentru cei doi invitați. Formularul de invitație se deschide în
panou. Chatul rămâne vizibil sub carduri. ShipOnlineController elimină
fereastra separată Party și folosește panoul din meniul principal.
Invitațiile și chatul sunt simulate local.

Repornește Play în ShipPreview. Apasă Invită un prieten, scrie un nickname
și folosește Invită de probă. Verifică trecerea de la invitație în așteptare
la membru după Acceptă de probă și notificarea din chat. Trimite un mesaj
și verifică zona de scroll la o fereastră mai mică. Compilarea C# a trecut.

### Probă de cap Sunbox în cască

AvatarHelmetPreview.cs adaugă două comenzi de probă în meniul Unity
I'm Human → Avatar preview. În ShipPreview, pornește Play, alege Demo
offline și apoi Show masculine head sau Show feminine head. Comanda
extrage partea de sus din modelul Sunbox, adaugă o freză, convertește
materialele la URP și încadrează primul Space Buddy cu viziera deschisă.
Geometria și materialele probei sunt temporare. Oprirea Play restaurează
aspectul din scenă. Acesta este un prototip vizual în editor, înaintea
creatorului de personaje. C# a compilat cu referințele Unity. Potrivirea
capului și a frezei trebuie verificată în Game View.

Proba din 12 noiembrie a corectat decuparea capului Sunbox folosind
dimensiunile geometriei, apoi a potrivit freza după limitele capului.
Am rulat ambele variante în Unity Play. Capturile sunbox-feminine.png
și sunbox-masculine.png arată rezultatul. Dimensiunea și poziția finală
a capului în cască rămân de calibrat pentru creatorul de personaje.

### Testarea ecranului Personaj

Deschide ShipPreview și pornește Play. Din meniul principal intră în
Personaj, schimbă capul, freza și trăsăturile, apoi apasă Salvează.
Redeschide ecranul pentru a verifica profilul. Verifică și Înapoi după
o schimbare, pentru a confirma că profilul salvat se păstrează.
În Demo offline, verifică reveal-ul HUMAN și reveal-ul AI separat.

AvatarPortraitCatalogBuilder generează catalogul Resources din FBX-urile
Sunbox la import și verifică referințele la build. Dacă pachetul a fost
reimportat, folosește I'm Human → Avatar preview → Refresh character
catalog în afara Play Mode.

Extensia propusă pentru server este o comandă autentificată de salvare a
aspectului și câmpul opțional match.result.appearance, publicat la REVEAL
și FINISHED, inclusiv prin SYNC și RESUME. Câmpurile profilului Unity sunt
head, skin, hair, eyes, eyeSize, nose și mouth. Lista de participanți
continuă să folosească aliasurile anonime.

### Testarea vestiarului

În ShipPreview, pornește Play și alege Personaj din meniul principal.
Editează Nume în meci și derulează până la Accesorii. După salvare, verifică numele și în lobby la următoarea conectare. Apropie fața și rotește astronautul
pentru a verifica ochelarii și părul din profil. Confirmă revenirea în
meniul principal prin Înapoi și Salvează, apoi redeschide Personaj și
verifică opțiunile salvate. În Demo offline, verifică și un reveal HUMAN.

ShipWardrobeStage creează o scenă Unity aditivă la intrare și o
descarcă la ieșire. Folosește camera din ShipPreview și o copie a
modelului Space Buddy pe un suport separat. Opțiunile miniGlasses, miniHat, miniMask și
miniHairColor se salvează local alături de restul profilului Cute Mini.

Resursele Cute Mini folosite de vestiar sunt în Assets/Resources/CuteMini.
Au fost importate modelele și materialele necesare din pachetul Unity 6.

Frezele, ochelarii, pălăriile și masca Cute Mini sunt decupați la generarea
portretului după un volum derivat din viziera închisă. Rotirea din
vestiar permite inspecția din profil. În Demo offline, verifică și
aceleași accesorii cu viziera ridicată la reveal.

### Profilul în meci online

În Personaj, salvează numele public și aspectul Cute Mini. Dacă serverul
folosește dev,playtest, introdu credențiala Nickname:cod în Setări →
Conexiune → Acces playtest. Credențiala rămâne în memorie cât timp rulează
clientul. În dev simplu, câmpul poate rămâne gol.

Unity trimite SET_PROFILE după AUTH_DEV și așteaptă ACK înainte de
căutare și JOIN_ROOM. După RESUME păstrează profilul confirmat. Dacă
sesiunea expiră și se autentifică din nou, trimite profilul din nou.
Serverul fixează profilul la startul meciului. La REVEAL și FINISHED,
Unity folosește match.result.appearance pentru respondentul HUMAN
identificat de match.respondentId, cu un portret Cute Mini implicit în
absența unui profil. Reveal-ul AI folosește monitorul din cască.

Probă pe două PC-uri cu backendul actualizat. Salvează un nume, o freză
și ochelari pe primul PC, apoi intră cu credențiale separate. Când
primul jucător e respondent, verifică numele și modelul de pe al doilea
PC la reveal. Reia conexiunea la final și verifică același rezultat.

### Fața monitorului AI

Materialul AiHelmetDisplay desenează ochii și gura în pixeli direct pe
suprafața curbată a monitorului. Pentru probă, intră în ShipPreview →
Play → Demo offline și parcurge o rundă cu respondent AI. Verifică
expresia de la reveal din unghiul camerei și clipitul în repaus.

### Comunicare în lobby și în meci

Folosește un backend cu SEND_CHAT și SET_VOICE. Pornește trei clienți și
intră în aceeași cameră. În Comunicare · Lobby trimite un mesaj și ține F
ca să vorbești. Ambii destinatari trebuie să primească textul și vocea,
iar expeditorul trebuie să vadă mesajul propriu o singură dată.

După start, panoul trece la Echipa ta și lista de mesaje se golește.
Trimite din echipa cu doi oameni. Coechipierul trebuie să primească chat
și voce, iar adversarul să nu primească niciuna. Verifică indicatorul
de vorbire lângă alias, Mute pe un singur client și oprirea capturii
la eliberarea tastei sau la pierderea focalizării. Tastează F în chat
și la terminal pentru a confirma că microfonul rămâne oprit.

Vocea folosește WebSocket-ul jocului și PCM cu 16 kHz, mono, în cadre
de 20 ms. Pentru proba pe același calculator folosește căști sau mute
ca să eviți feedback-ul dintre microfon și difuzoare.

### Coloana sonoră

În meniul principal, 02_Event_Horizon rulează în buclă. În meciul
online și în Demo offline, celelalte nouă piese din Scifi Loops Pack 1
rulează în ordine și lista reîncepe după ultima piesă. Volumul folosește
sliderul Muzică, iar reducerea volumului în timpul reveal-ului se păstrează.

### Holograme în meci

Într-un meci online, verifică instrucțiunea din stânga și eticheta de
deasupra astronautului în Întrebare, Răspuns și Vot. Observatorii văd
scurt cine răspunde. Jucătorul care scrie intră direct la terminal.
La intrarea în Vot, verifică semnalul sonor și textul cu numele
respondentului. La reveal, +1 se afișează când serverul trimite teamPointAwarded. La FINISHED, tabela folosește scorul echipelor și totalurile personale din scoreboard.players.

## THREE_RESPONDENTS — 21 noiembrie 2026

Această secțiune înlocuiește instrucțiunile anterioare pentru un respondent,
verdict agregat, teamPointAwarded și pragul de cinci puncte. Contractele citite:
D:/Workspace/im-human-server/Docs/PROTOCOL.md și UNITY_INTEGRATION.md.

### Fișiere și integrare

- Online/ShipProtocol.cs: DTO-uri THREE_RESPONDENTS, ownAnswerSubmitted,
  ownVotes, rezultate multiple, scoruri cu semn și contoare de runde/jumătăți.
- Online/ShipWireJson.cs: decodarea cheilor dinamice answer.<respondentId>,
  inclusiv texte cu caractere escapate; restul structurii folosește JsonUtility.
- Online/ShipSession.cs: CAST_VOTE cu votes[3], validare locală a buletinului
  complet și unic; păstrează handshake, profilul, SET_VOICE și RESUME/SYNC.
- Online/ShipOnlineController.cs: editor propriu pentru fiecare om respondent,
  blocare după ownAnswerSubmitted, trei fișe asociate locurilor prin ID,
  restaurarea propriului buletin, reset și remapare sub blackout la turnId nou.
- Presentation/CrewTerminalView.cs + CrewBallotView.cs: trei răspunsuri cu
  derulare, câte OM/AI per fișă și un singur buton de confirmare, activ doar
  după toate alegerile. O actualizare de traducere păstrează alegerile locale.
- Presentation/CrewGroupReveal.cs: deschiderea celor trei viziere simultan,
  aplicarea profilurilor HUMAN, fețe și plăcuțe persistente, vocile succesive.
  Rezultatul nu publică corectitudinea per respondent; reacția cosmetică folosește
  semnul punctelor echipei și nu reconstruiește voturile altor oameni.
- Presentation/ShipPreviewController.cs + CrewBlackoutOverlay.cs: încadrarea
  întregului rând și blackout care acoperă și interfața. Se păstrează convenția
  locurilor existente: BLUE la Z negativ, RED la Z pozitiv; participant order
  din noul snapshot se mapează pe locurile echipei ordonate după X.
- Online/ShipCommunication.cs: golește chatul, vocile și mute-urile vechi la
  schimbarea turei; respinge vocea și mesajele TEAM cu ID-uri expirate.
  Chatul ALL existent rămâne disponibil conform serverului.
- Online/MatchHologram.cs: medii și totaluri negative, round/half, clasament
  personal cu puncte/corecte/greșite, DRAW albastru, YOU WIN verde, YOU LOSE
  roșu, abandon și revanșă. Online/ShipFrontMenu.cs actualizează explicațiile.
- Presentation/LocalTurnDemo.cs: șase jumătăți, trei răspunsuri, buletin complet,
  reveal simultan, blackout, scor negativ, egalitate și revanșă. Datele offline
  sunt fixture-uri locale; numai serverul calculează scorul în online.
- Online/Development/ThreeRespondentsVerification.cs: probă explicită de
  acceptare, exclusă din buildul player prin UNITY_EDITOR.
- Docs/GAME_DESIGN.md: reguli actualizate, cu diferențele față de versiunea veche.

Nu s-au modificat scene, prefaburi, materiale, modele sau ProjectSettings.
Noile componente sunt construite la runtime de controller-ele existente și
folosesc cele șase locuri, terminalele și HelmetRevealView existente.
Deschide scena Assets/Scenes/ShipPreview.unity, așteaptă compilarea și apasă
Play. Pentru demonstrație, alege Demo offline. Nu trebuie adăugate componente
manual și nu trebuie reimportate modelele Cute Mini.

### Verificare automată

Compilare C# cu referințele reale Unity 6000.6.7f1 și assembly-urile proiectului:
fără erori. Avertismentele DTO-urilor neatribuite direct sunt așteptate,
fiind populate prin deserializare.

Unity în batchmode s-a oprit înainte de teste din cauza licenței
(com.unity.editor.headless, exit 198). Ca alternativă s-au rulat exact
ShipSession, ShipSocket, ShipProtocol, ShipWireJson și VoiceWire din proiect,
cu testul de acceptare de mai sus, într-un harness .NET 8 cu substituenți
pentru JsonUtility/Mathf și pompa EditorApplication. Conexiunile WebSocket
și serverul Java sunt reale; acest harness nu testează randarea Unity.
Serverul izolat a folosit portul 18091, numai loopback, profil dev, furnizori
AI/traducere fake și delay scurt, fără a modifica serverul sau a apela OpenAI.
Rezultatele sunt în AssetReview/three-respondents-verification.txt.

Testele parcurg în paralel meciuri cu 2, 3 și 4 oameni: șase jumătăți,
3 răspunsuri, buletine complete și diferite, media votanților, scor negativ,
DRAW în meciul în doi, ID-uri publice noi, ownAnswerSubmitted și ownVotes
la RESUME, profilurile HUMAN la reveal, scoruri personale și revanșă.
Proba de revanșă verifică resetul în lobby; nu joacă al doilea meci complet.
Testul de traducere verifică și ghilimelele și diacriticele în cheia dinamică.

Pentru repetarea din Unity: pornește backendul separat pe localhost:18091 cu
profil dev și furnizori fake; folosește meniul I'm Human > Tests >
Three respondents network (localhost 18091). Proba durează cel puțin
60 secunde din cauza countdown-ului și își creează camere separate.

### Ce mai necesită Play Mode și două PC-uri

1. Doi jucători: întrebarea merge celor trei; editorul rămâne blocat după
   trimitere și reconectare. Derulează toate fișele, compară aliasurile cu
   locurile și confirmă că butonul cere toate cele trei alegeri.
2. Trei sau patru oameni: ambii respondenți umani trimit independent;
   coechipierii aleg buletine diferite, iar tabela afișează media serverului.
3. Reveal: toate trei vizierele pornesc împreună, camera încadrează fețele,
   profilurile și numele corespund locurilor, iar vocile nu se suprapun.
   La SYNC în aceeași fază, animația nu se reia.
4. Jumătatea următoare: toate vizierele/numele dispar și maparea este nouă
   sub blackout. Chatul și indicatorii de vorbitori nu păstrează ID-urile vechi.
5. Testează F în chat/terminal, microfonul, redarea audio, mute local,
   rezoluții/aspect ratio diferite și lizibilitatea celor trei fișe.
6. Verifică finalul cu scor negativ, EGALITATE albastră, victorie/înfrângere,
   abandon, reconectare la final și un nou meci după Revanșă. Joacă și cele
   șase jumătăți din Demo offline.

Proba extinsă a trecut și pentru chat și voce PCM: lobby comun, canal de
meci izolat pe echipă, mesaj propriu o singură dată, fără voce proprie
returnată și asocieri noi după primul blackout. Sunt verificate pe wire,
nu prin microfonul/difuzoarele Unity; proba acustică rămâne în Play Mode.

Ultima rerulare a trecut inclusiv reconectarea în ANSWER după trimiterea
proprie, cât timp al doilea om respondent încă scrie. Compilarea separată
fără UNITY_EDITOR a trecut, de asemenea. Serverul izolat de test a fost
oprit după verificări; configurația și serverul utilizatorului nu au fost schimbate.

## Scene foto pentru web — 21 noiembrie 2026

Au fost adăugate trei scene independente WebPhoto, fără UI sau networking,
cu Space Buddy dansând pe decorul meniului. Vezi Docs/WEB_SCREENSHOTS.md
pentru dependențe, fișiere, comenzi, export PNG și pașii de verificare.
ShipMenuDance și ShipEmergencyStage au opțiuni folosite exclusiv de scena
foto. Meniul și scena de meci își păstrează comportamentul anterior.

## Simulare How to play pentru website — 21 noiembrie 2026

Scena WebHowToPlay încarcă decorul de meci și prezintă cinci cadre exemplu,
folosind interfața reală: întrebare, alegeri, confirmare, reveal și clasament.
Nu autentifică și nu conectează serverul; nu reprezintă un meci real.
Vezi Docs/HOW_TO_PLAY_WEB.md pentru fișierele schimbate, dependențe,
comenzile 1–5/F9, textele pentru site și verificările Play Mode rămase.
Compilarea C# cu referințele Unity a trecut.

## Video pentru fundalul site-ului — 22 noiembrie 2026

Export real din Unity, verificat în editorul grafic: 300 cadre la 1280x720,
30 fps, 10 secunde, fără audio. MP4 H.264 1.290.264 bytes și WebM VP8
1.139.420 bytes. Cadrele inițial, intermediar și final au fost inspectate;
prima variantă a fost înlocuită după observarea unei poziții inițiale vechi.
Varianta finală face warm-up și blend de animație 0,5s la racord. Nu a fost
validată redarea în toate browserele; tentativa automată Chrome a expirat.

Livrabile: Screenshots/Web/Video/ready-for-web — MP4, WebM, poster JPG,
preview.html și README cu integrarea și opțiunea prefers-reduced-motion.
Sursa capturii finale: Screenshots/Web/Video/20261122-010948.

Fișiere schimbate: Presentation/ShipMenuDance.cs adaugă eșantionare foto
manuală, mixarea începutului/sfârșitului și cameră pentru hero; noul
Editor/WebDanceExport.cs exportă direct camera URP prin MediaEncoder.
Nu se modifică scena, modelele, materialele originale sau ProjectSettings.
Exportul se activează numai în scena foto, prin meniu, în Play Mode.
Compilarea a trecut și exportatorul a rulat în Unity 6000.6.7f1.

## Corecție vot blocat înainte de trimitere — 22 noiembrie 2026

Simptom: în VOTE, clientul afișa „Buletin înregistrat”, fără alegeri marcate,
și dezactiva butoanele. Cauză confirmată cu JsonUtility real în Unity:
ownVotes:null devine un tablou cu Length=0, în timp ce verificarea veche
considera orice tablou nenul ca fiind deja trimis. Harness-ul .NET folosit
anterior păstra null și nu reproducea acest comportament al Unity.

ShipWireJson normalizează tablourile goale la null. ShipOnlineController,
CrewTerminalView, CrewBallotView și ShipSession verifică și lungimea listei,
ca afișarea, editarea și trimiterea să fie consecvente. Buletinele populate
rămân blocate după confirmare și reconectare. Serverul nu se modifică.

BallotJsonRegression.cs, exclus din player, testează JsonUtility real pentru
null, [], câmp absent și trei alegeri confirmate. Include verificarea UI în
scenă preview temporară: alegere permisă cu tablou gol, confirmare după trei
alegeri, păstrarea alegerilor la snapshot și blocarea după confirmare.
Meniu: I'm Human > Tests > Ballot JSON regression.
Raport: AssetReview/ballot-json-regression.txt.

Integrare: așteaptă recompilarea Unity și reintră în meci. Pentru executabil,
este necesar un build nou; executabilele deja distribuite nu se actualizează
prin modificarea surselor. Proba finală în meci real: toate cele trei opțiuni
se pot selecta, Confirmă se activează doar după 3/3 și apoi votul rămâne blocat.

## Audit după întreruperea lucrului — 22 noiembrie 2026

Implementarea termenelor și a votului holografic este prezentă în surse;
regulile confirmate sunt în GAME_DESIGN v0.5, iar ghidul scenei în
TIMED_ROUND_PREVIEW.md. Raportul timed-phase-verification.txt confirmă probele
de rețea cu backend izolat: early submit, expirarea întrebării, om absent,
RESUME în countdown și reset în ANSWER. Backendul nu a fost modificat.

Ultima probă vizuală a verificat selecția 1/3–3/3, confirmarea și reveal-ul
simultan. Au fost observate și corectate ulterior: transparența terminalului
la reapariție, pending rămas după resetarea scenariului, nickname-ul omului
expirat pe card și suprapunerea plăcuței de penalizare. Aceste ultime corecții
NU au fost confirmate printr-o nouă probă completă în Play Mode.

Raportul ballot-json-regression.txt este din 02:23:09, iar testul a fost
extins ultima dată la 02:28:46 cu verificarea resetării hologramelor: extensia
necesită rerulare. Nu considera vechiul PASS dovadă pentru extensia nouă.
Rămân proba vizuală finală, scenariile de timeout/reset după ultimele corecții,
verificarea PHASE_EXPIRED/INVALID_PHASE în meci real și un build nou pentru
probe pe două PC-uri. AI_TIMEOUT este verificat prin fixture/deserializare,
nu prin provocarea unei erori reale de provider.

## Interfață Wenrexa — 22 noiembrie 2026

Au fost inspectate pachetele din UI UX și importate 36 PNG-uri originale din
cele două pachete holografice. SHA256: 36/36 corespund sursei. Tema comună acoperă
meniul, setările, vestiarul, lobby/dialoguri, comunicarea, terminalele,
countdown-ul, cardurile de vot, reveal-ul și rezultatele. Meniul are JOACĂ central
jos, navigație dreapta sus și ajutor pliabil. Fonturile și stările butoanelor sunt
comune. Grafica se încarcă din Resources; nu necesită conectări în Inspector.

Compilare Editor și Player: fără erori. Regresia Unity pentru JSON/buletine,
inclusiv două ținte eligibile și resetarea pending, a fost rerulată cu PASS la
19:05. În Play Mode s-au verificat meniul, setările și dropdown-ul limbii,
vestiarul, terminalul, countdown-ul, votul 1/3–3/3, confirmarea, reveal-ul și
rezultatele. S-au corectat spațierea cardurilor, contrastul plăcuțelor, marginile
tabelei și mesajul Editorului suprapus peste feed. Cache-ul sprite-urilor
recreează resursele distruse la ieșirea din Play Mode.

Inventarul fișierelor, instrucțiunile Unity și probele rămase sunt în
UI_WENREXA.md. Capturi reale: Screenshots/UI-Wenrexa. Nu s-a generat un executabil
nou și nu s-a rerulat un meci multiplayer pe două PC-uri pentru această temă.
Backendul și scenele/prefaburile/materialele existente nu au fost modificate.

## Meniu Canvas editabil — 22 noiembrie 2026

MainMenuCanvas.prefab este instalat în ShipPreview și păstrează grafica Wenrexa.
ShipMenuCanvasView gestionează controale și stări UI; ShipOnlineController
păstrează sesiunea și persistența setărilor. Pozițiile și dimensiunile sunt
serializate, fără reconstrucție la runtime. Sprite-urile persistente folosesc
PNG-urile existente. Feed-ul camerei trece prin RawImage, cu adaptarea culorii
pentru Canvas. Nu s-au schimbat regulile, protocolul, backendul sau modelele.

Compilare Editor/Player: exit 0. Proba Play Mode: Play, progresul de căutare,
anulare, setări, taburi Audio/Joc, valori audio încărcate, lista limbilor,
salvare/revenire. Ultima Console: 0 erori, 0 warnings. Comanda Edit main menu
layout deschide Scene și selectează panoul cu Rect Transform în Inspector.
Inventar complet, integrare, pași de editare și probe rămase: EDITABLE_MENU.md.
Fără build nou sau meci multiplayer complet în această etapă.

## Etichete decorative eliminate — 22 noiembrie 2026

ShipMenuCanvasView nu mai presupune că textele decorative există. Eliminarea
Brand/Welcome din scena editată provoca NullReferenceException în Present;
LateUpdate nu mai ajungea la actualizarea RawImage-ului camerei. SetText verifică
referințele Text, iar feed-ul se actualizează înaintea prezentării meniului.
Nu sunt recreate obiectele eliminate și nu sunt rescrise aranjările autorului.

Fișiere: ShipMenuCanvasView.cs, ShipOnlineController.cs și testul Editor
MenuCanvasRegression.cs. Compilare Editor și Player: exit 0. Regresia Unity
șterge Welcome/Status/Play Caption/Room Caption într-o copie izolată a prefab-ului,
verifică meniul și setările și confirmă păstrarea poziției JOACĂ. Raport PASS:
AssetReview/menu-label-regression.txt. În Play Mode scena editată pornește fără
erori în Console, iar feed-ul astronautului se actualizează. Nu au fost salvate
sau resetate modificările nesalvate ale utilizatorului în scenă.

How to play permanent: ShipMenuCanvasView activează ghidul și ascunde vechiul toggle, cu verificări pentru elemente lipsă. Prefab-ul MainMenuCanvas are aceleași stări implicite; coordonatele nu au fost schimbate. ShipMenuCanvasBuilder reflectă decizia și în editor. Compilare Editor: exit 0. Pentru probă: Play în ShipPreview, ghid vizibil direct, fără buton CUM SE JOACĂ.
Proba Play Mode confirmată: ghid vizibil direct în dreapta sus, fără buton de activare; aranjările curente ale utilizatorului păstrate, Console 0 erori.

## Meniu aerisit — 24 noiembrie 2026

S-a reorganizat Home pe Canvas: astronaut centrat, JOACĂ între Personaj și
Prieteni, Setări/Ieșire sus dreapta, nickname și portret mic sus stânga. Ghidul
permanent are cinci sfaturi cu săgeți. Prieteni deschide un drawer; invitațiile
rămân simulate. Echipajul și chatul apar numai după acceptarea unui coechipier.
Panourile mari au suprafețe calme și linii discrete, fără editarea PNG-urilor.
Căutarea arată timpul trecut și se poate anula la hover. Test offline este
ascuns în builduri release. Pozițiile rămân editabile în Unity.

Fișiere și integrare: MAIN_MENU_LAYOUT.md. Backup: AssetReview/MenuBackup.
Scene/prefab actualizate prin editor; geometria, materialele și modelele navei
nu au fost schimbate. În ShipMenuDance s-a schimbat doar offsetul camerei pentru
noul meniu; capturile foto folosesc în continuare traseele lor.

Compilare Editor și Player: exit 0. Probe Play Mode: meniul singur, drawer
Prieteni, nickname Kira, invitație în așteptare, acceptare simulată, coechipier
și chat vizibile, schimbarea sfaturilor, Play cu progres și cronometru, anulare,
deschiderea setărilor și încărcarea volumelor. Serverul de test nu era accesibil
la proba de căutare; reconectarea și anularea au rămas funcționale. Nu s-a
verificat acceptarea unui meci real și nu s-a generat build nou.
La proba finală, textul este reîmprospătat și după redimensionarea Game View. Noul meniu a rămas deschis în Play Mode, fără erori în Console.

## Inputuri minimaliste — 24 noiembrie 2026
ShipMenuInputLayout.cs aplică suprafețe plate și ColorTint discret pe cele cinci InputField din Canvas; PNG-urile Wenrexa nu se modifică. Înălțime 48, padding 12/8, text 18 și placeholder 17, aliniate vertical la mijloc. Invita/Trimite sunt plate, înalte de 48, cu text 19. Builder-ul folosește stilul și pentru instalări noi. Prefab-ul și scena sunt salvate, cu backup înainte de schimbare. Compilare Editor: exit 0. Proba Play Mode: nickname scris, focus discret, invitație trimisă și acceptată, chat de echipă afișat. Elementele rămân editabile prin Rect Transform; nu există redimensionare la runtime. Integrare automată; pentru verificare deschide Prieteni, scrie nickname, acceptă invitația simulată și probează câmpul de chat. Nu s-a generat build nou.

## Fața salvată în meniu — 24 noiembrie 2026

MenuProfilePortrait.cs randează o singură imagine a capului Cute Mini, fără cască,
cu accesoriile salvate și fundal transparent. Studioul de captură este izolat,
camera se oprește după randare, iar textura rămâne statică. CuteMiniPortrait.cs
acceptă acum și montaj fără decuparea accesoriilor la cască; apelurile existente
folosesc în continuare ajustarea la cască implicită.

ShipMenuDance.cs folosește modelul SpaceBuddyPrepared, care păstrează animația
Salsa și are viziera separată. MenuCrewFace.cs montează profilul pe osul Head.
SpaceBuddyHelmet.ShowMenuHumanThroughGlass creează un material transparent doar
pentru exemplarul din meniu. Nu modifică materialele partajate și nu este apelat
pe personajele din meci. ShipOnlineController și ShipMenuCanvasView folosesc
noua textură de profil în locul decupajului din camera dansatorului.

Integrare: automată la Play în ShipPreview; fără referințe de conectat sau
modificări la ProjectSettings, scene, prefaburi ori GLB-uri. Salvează din
Personaj pentru actualizarea feței pe dansator și a portretului. Păstrează
pălăria/ochelarii/masca alese. Editor: F5 exportă portretul în
AssetReview/saved-profile-portrait.png pentru verificare.

Compilare Editor/Player trecută. Probe native Play Mode: fața vizibilă prin
vizieră în timpul dansului, portret fără cască, revenire din Personaj. Schimbarea
Piele Deschis -> Natural a produs un PNG diferit; restaurarea Deschis a refăcut
exact hash-ul inițial. Portretul este constant între capturi, deși astronautul
își schimbă poziția. Opțiunea inițială a utilizatorului a fost restaurată.
Nu s-a făcut build nou sau meci multiplayer pentru această schimbare.

## Blue Cartoon — 24 noiembrie 2026
Paleta: CrewBluePalette.cs; stil comun: CrewUiTheme.cs; generare/migrare: CrewBlueThemeAuthoring.cs. Asseturi native generate în Resources/UI/BlueCartoon și UI/BlueCartoon; originalele Wenrexa sunt păstrate. MainMenuCanvas.prefab și instanța din ShipPreview au noua temă; autorarea ulterioară prin ShipMenuCanvasBuilder, ShipMenuHomeLayout și ShipMenuInputLayout o păstrează. CrewTerminalView, CrewBallotView și CrewResponseHolograms folosesc fontul și contrastul actualizate.
Integrare: deschide ShipPreview și Play. Reaplicare opțională prin I'm Human/UI/Apply blue cartoon theme. Probe: meniul principal și setările Audio verificate în Play Mode; cardurile celor trei respondenți verificate în TimedRoundPreview. Regresia ballot JSON a trecut; compilare Player a trecut. Test recomandat: Prieteni și input, dropdown limbă, toate trei alegerile OM/AI și confirmare, apoi un meci real cu doi clienți. Nici backendul, nici un build distribuit nu au fost reverificate pentru această schimbare vizuală.


## Prieteni de probă pregătiți pentru Steam
Fișiere: MenuFriendsPreview.cs (date și interacțiuni locale separate), MenuFriendsAuthoring.cs (Canvas serializat), ShipMenuCanvasView.cs (legătura la party-ul existent), MainMenuCanvas.prefab, ShipPreview.unity și Resources/UI/FriendAvatars (cinci texturi mock). Avatarul fiecărui rând este RawImage; la integrare va primi textura Steam, id-ul mock va fi înlocuit cu SteamID și prezența cu starea reală. Acceptă demo este numai unealtă de probă, nu acceptare reală în numele prietenului.
Integrare: deja instalat în ShipPreview. În Unity: Play > Prieteni > Invită > Acceptă demo. Redeschide Prieteni pentru Scoate. Offline este dezactivat. Caută filtrează numele. Party-ul are maximum trei locuri inclusiv liderul. Layoutul este editabil în Canvas; autorare manuală prin I'm Human/UI/Install friends preview, în afara Play Mode.
Verificat în Play Mode: lista, avatarele, statusurile, invitație și acceptare către Luna, apariția party 2/3 și chatului. Compilarea Player a trecut. De probat separat: căutarea, limita party, scoaterea și resetul după ieșirea din Play. Steam și backendul nu sunt conectate la acest mock.


## Bule compacte de vot — 25 noiembrie 2026
Modificat CrewResponseHolograms.cs: lățime de referință 278 față de 350, înălțime adaptată textului în locul panoului fix de 250, text scalat, controale OM/AI de 29 și linie de asociere de un pixel cu punct la capăt. Răspunsurile lungi păstrează scroll. Nu sunt modificate scene, asseturi, protocolul sau regulile de vot. Compilarea Player a trecut; verificarea vizuală în Play Mode rămâne de făcut. Integrare automată prin script; probă din I'm Human/UI/Preview voting holograms: răspuns scurt, lung cu scroll, trei alegeri și confirmare, respondent fără răspuns, ferestre de dimensiuni diferite.


Ajustare bule vot: ridicate cu încă 62 de unități de referință, cu limita superioară la 74; punctul de legătură este înlocuit de un vârf de săgeată orientat către astronaut. Compilarea Player a trecut; necesită confirmare vizuală în Play Mode.


## Reacții simultane la reveal
CrewGroupReveal.cs pornește animațiile și sunetele pe același frame după deschiderea căștilor și așteaptă o singură dată durata maximă. ShipAudioDirector folosește deja PlayOneShot, care permite suprapunerea. Fără schimbări de scene sau backend. Compilare Player trecută; probă necesară în Play Mode: trei respondenți, reveal cu un timeout și trecerea la blackout. Integrare automată după recompilarea Unity.


## Audio rapid compact — 26 noiembrie 2026
ShipAudioDirector.cs: controale locale cu thumb 12x16 fără overflow, șină de 6px, font 14 și titlu explicit lizibil. Nu afectează sliderele mari din setările principale. Compilarea Player a trecut; verificare vizuală și drag 0–100% necesare în Play Mode > Audio/volum.


## Countdown în monitor — 26 noiembrie 2026
CrewTerminalView.cs construiește bara de timp și eticheta în monitorul fizic. ShipOnlineController.LateUpdate transmite timpul monotonic sincronizat din PhaseClock în fiecare frame; fără durată hardcodată. Bara este albastră; ultimele cinci secunde pulsează roșu numai pentru acțiunea locală netrimisă, fără cerere în curs. La zero așteaptă serverul; validarea și blocarea existente rămân autoritative. CrewResponseHolograms.cs adaugă progresul alegerilor de vot deasupra confirmării. Contractul backend consultat încă nu definește deadline pentru VOTE; nu simulăm expirarea votului. Compilarea Player trecută; necesită Play Mode cu server: countdown QUESTION/ANSWER, trimitere devreme, ultimele cinci secunde, reconectare și expirare. Demo offline nu folosește noul countdown din controllerul online.


Corecție countdown: LateUpdate verifica session.Busy fără protecție când sesiunea nu exista încă. Accesul este acum condiționat explicit de sesiune nenulă și mod online; previzualizările/offline nu activează alerta. Compilarea Player trecută; de verificat pornirea și demo offline în Play Mode.


## Timer în demo offline
LocalTurnDemo.cs conduce acum același SetPhaseCountdown ca online cu o durată locală explicită de probă de 30 secunde. QUESTION și ANSWER au bară și alertă în ultimele cinci secunde; răspunsul trimis devreme așteaptă termenul înainte de vot. Expirarea fără trimitere blochează editorul și explică faptul că acesta este un preview vizual, fără a simula penalizările serverului. Pentru o nouă probă repornește demo-ul. ShipOnlineController nu suprascrie afișajul demo în LateUpdate. Compilare Player trecută; necesită probă vizuală Play Mode. Votul rămâne fără deadline, conform protocolului.


## Probă locală de ritm la 15 secunde
LocalTurnDemo QUESTION/ANSWER folosesc 15 secunde pentru probă. CrewResponseHolograms are timer opțional de preview pentru vot, 15 secunde, cu bara în butonul Confirmă și secunde în text. La zero votul demo nu este trimis automat și alegerile nu sunt inventate; rămâne confirmabil manual pentru test vizual. Nu există deadline online pentru vot. CrewPhaseTimer.DrawScreenAlert colorează discret ecranul cu roșu pulsant în ultimele cinci secunde, exclusiv în demo și înainte de confirmare. Nu modifică protocolul/serverul. Compilare Player trecută; necesită probă Play Mode pentru lizibilitate și intensitatea pulsului.


## Enter la terminal
CrewTerminalView.cs: Enter și Numpad Enter trimit întrebarea/răspunsul prin aceeași acțiune ca butonul, numai când editorul și trimiterea sunt active și textul nu este gol. Shift+Enter păstrează rândul nou prin MultiLineSubmit. Pierderea simplă a focusului nu trimite. Butonul indică TRIMITE · ENTER. Compilare Player trecută; de probat în demo și online: Enter, Shift+Enter, câmp gol, expirare și cerere în curs.


## Sticlă transparentă la reveal
SpaceBuddyHelmet.cs salvează materialele originale ale vizierelor la Configure și folosește un material runtime URP transparent, double-sided, alpha 0.10 fără umbre când viziera este ridicată. SetOpen/Close restaurează toate sloturile originale și shadow mode. Materialele sursă, prefaburile și scenele nu sunt modificate. Compilare Player trecută; necesită probă Play Mode: reveal HUMAN/AI, închidere/blackout/reveal repetat și mascota din main menu.


## Revenire în camera existentă după reautentificare — 29 noiembrie 2026
ShipSession.cs: ROOM_STATE poate restaura roomId când clientul nu are o cameră locală și snapshot-ul serverului conține explicit ParticipantId autentificat în members. Anterior acest snapshot era ignorat, lăsând serverul în cameră și clientul în meniu. Snapshot-urile altei camere și reviziile mai vechi rămân filtrate; după ACK LEAVE_ROOM recuperarea automată este oprită pentru a evita readoptarea unui snapshot întârziat. Log local fără token indică restaurarea. Compilare Player trecută înainte de gardul suplimentar LEAVE; test necesar cu doi clienți: meci complet, revanșă/lobby, ieșire și reautentificare, începutul meciului următor. Cauza observată în cod este plauzibilă, fără reproducere confirmată a raportului original. Buildul din 29 noiembrie 01:36 nu include această corecție.


## Capturi How to play — 29 noiembrie 2026
Trei PNG-uri verificate vizual în Screenshots/HowToPlay/2026-11-29: 01-pune-intrebarea.png, 02-ghiceste-om-sau-ai.png, 03-dezvaluirea.png. Capturi reale din Unity cu fixture-uri offline, fără interfața editorului. HowToPlayStudio.cs folosește acum bulele actuale de vot la pasul 2 și countdown ilustrativ la pasul 1. Export repetabil: creează Temp/capture-guide.request înainte de Play în WebHowToPlay; seria se exportă automat, apoi markerul este șters. Nicio scenă, model sau material sursă nu a fost schimbat.


## Recuperare în meci activ — 1 decembrie 2026
Backendul Lobby.snapshot elimină members când match există; Match proiectează selfId separat de ParticipantId de sesiune. ShipSession.ContainsLocalMembership acceptă acum proiecția serverului numai cu matchId, selfId prezent în participants și identitate locală HUMAN, după autentificare. Gardul LEAVE confirmat și filtrarea reviziilor rămân. MembershipRegression.cs acoperă lobby, meci fără members cu ID public rotit, lipsă autentificare, selfId invalid și AI. Marker pentru rulare la import: Temp/verify-membership.request; raport AssetReview/membership-regression.txt. Compilarea Player trecută. Necesită reproducere reală cu două PC-uri: ieșire în ANSWER, redeschidere, revenire în ANSWER/VOTE/REVEAL și sincronizare scor. Buildurile anterioare nu conțin corecția.


## Reacție timeout HUMAN
CrewGroupReveal.cs setează miniFace 13 pentru early reveal și pornește Angry plus sunetul de pierdere după deschiderea căștii. Funcționează și la restaurarea unui reveal final cu timedOut. openedIds evită repetarea pe snapshot-uri succesive în aceeași tură. Integrare automată. Compilare Player trecută; probă Play Mode prin TimedRoundPreview > Om absent și online: nu trimite răspunsul, verifică −1, expresie, gest și sunet o singură dată. Buildul anterior nu include modificarea.


## Localizare UI completă RO/EN/RU — 1 decembrie 2026
Catalog local de 408 intrări și selector separat în Setări/Joc. Schimbare imediată, persistență locală, parametri dinamici și chirilică verificate. Lista fișierelor, arhitectura și probele sunt în LOCALIZATION.md. Rapoartele de localizare și ballot JSON au trecut. Fără modificări de backend sau build nou în această etapă.



## Scene sincronizate — 15 decembrie 2026
Contract: `im-human-server/Docs/SCENES.md`. Backendul nu a fost modificat.

- `ShipSceneCatalog.cs`: singurul loc cu maparea sceneId → scenă Unity; furnizează și lista de scene pentru build.
- `ShipSceneSync.cs`: aduce clientul în scena cerută de ultimul snapshot. Decizia se reia în fiecare cadru, deci o încărcare terminată după reset sau ieșire nu confirmă nimic. Sesiunea WebSocket și codul de playtest sunt statice și sunt preluate de controllerul scenei noi. Domain reload este dezactivat în proiect, de aceea starea se resetează la SubsystemRegistration.
- `ShipSession.ConfirmScene()`: trimite SCENE_LOADED o singură dată per meci și conexiune. O reconectare permite o nouă confirmare. O eroare produce SYNC și buton de reîncercare, fără retry automat.
- `ShipOnlineController.cs`: confirmă numai după maparea locurilor, terminale și cele șase personaje active (limită locală 15 secunde, apoi eroare). Desenează ecranul de încărcare și erorile.
- `ShipMenuCanvasView.PresentRooms`: listă de camere creată la rulare în panoul existent; prefabul nu este modificat.

Locație nouă: scena are nevoie de un `ShipPreviewController` cu șase locuri; adaug-o în `ShipSceneCatalog` și în Build Settings, distribuie buildul, apoi activează ID-ul în `game.scene-ids` pe server. Ordinea contează: un client fără acea scenă afișează eroare și blochează startul.

Test: `I'm Human > Tests > Scene sync network (environment)` sau batch cu `-executeMethod ImHuman.Online.SceneSyncVerification.Run`, fără `-quit`. Variabilele de mediu sunt descrise în antetul fișierului. `ThreeRespondentsVerification` confirmă acum LOADING.


## Scena Laboratory — 15 decembrie 2026
Sursa este `IH_Laboratory_3v3.unitypackage`. Asseturile proprii sunt în `Assets/Art/Laboratory`, scena în `Assets/Scenes/Laboratory.unity`, cu GUID nou. Au fost adăugate șase locuri `SpaceBuddySeatPreview`, `ShipPreviewController`, un AudioListener și eticheta MainCamera.

Nu importa pachetul cu Import Package peste proiect: ar suprascrie `Cosmic_Retro_Mesa_Props.mat` și `Cosmic_Retro_Laboratory_Props_Opacity.mat`, folosite și de alte scene. Varianta mesei fără emisie este copiată separat în `IH_Lab_Table.mat`.

`ShipPreviewController.maxRowDistance` limitează distanța camerei de vot și reveal. Este 2.05 în Laboratory și 0 (fără limită) în rest.

## Explorator de scene — 15 decembrie 2026
`I'm Human > Explorează scenele` (Ctrl+Shift+E) pornește Play Mode cu o cameră liberă. `SceneExplorer.cs` există numai în Editor și oprește meniul, camera jocului și partea online; nu salvează nimic și nu necesită server. Lista vine din `ShipSceneCatalog`, deci o scenă adăugată acolo și în Build Settings apare automat. Comenzile sunt afișate în panou.


## Atelier Blender Cute Mini — 15 decembrie 2026 (Codex)
`ArtSource/Characters/CuteMini/EyeColorPrototype/CuteMini_EyeColor_Workshop.blend` este un prototip separat, nu un asset runtime. Folosește Head.fbx și Male/Female_Emotion_Usual_01.fbx din Resources/CuteMini, cu textura palette împachetată. Ochii originali nu au iris separat: scriptul adaugă discuri pentru iris, pupilă și reflex, fără să modifice geometria originală. Materialele EDIT_EyeColor_Blue/Green sunt independente de sprâncene și gură.

Regenerare: rulează Blender în background cu `--python Tools/prepare-cute-mini-eyes.py` din rădăcina proiectului. Suprascrie copia de atelier și randarea; salvează manual variantele sub alt nume înainte de regenerare. Instrucțiunile utilizatorului sunt în README-ul alăturat.

Verificat: Blender 5.3.1 a generat, randat și redeschis fișierul; patru obiecte IRIS, o textură împachetată. PNG inspectat vizual. Nu s-au modificat scene, materiale Unity, profile sau protocol. Urmează export de probă în Unity și suport pentru expresiile diferite, inclusiv ochii închiși; nu aplica aceiași iriși automat tuturor celor 40 de expresii. Culoarea nu este încă salvată în profil sau sincronizată online.

## Kit facial Cute Mini original — 15 decembrie 2026 (Claude)
Kit modular generat în Blender de `Tools/build-cute-face-kit.py`; README în `ArtSource/Characters/CuteMini/FaceKit/README.md`. Toate piesele stau pe sfera frontală a capului și au pivot comun, deci aspectul permanent (ochi, gene, sprâncene, buze, mărime gură) se combină cu oricare din cele 14 emoții. Emoțiile rotesc piesele în jurul pivotului; pleoapele se închid prin blend shapes și sunt convertite la runtime în `SkinnedMeshRenderer`. Efectele (`sweat`, `anger_mark`, `shock_lines`, `tears`, `blush`, `sparkles`) sunt piese separate, animate de `CuteFaceEmotePlayer`: atac 0,14 s, menținere implicită 1,4 s, revenire 0,38 s.

Nu este integrat în joc: `CuteMiniPortrait`, profilul și protocolul sunt neschimbate. Fețele originale au topologii diferite pe expresie, deci nu s-au generat blend shapes între ele.

Problemă găsită: la camera de reveal, gulerul căștii acoperă gura, atât la kit cât și la fețele originale. Remedierea ar fi ridicarea portretului în cască (`CuteMiniPortrait`), care mută și accesoriile. Necesită decizie.

### Propunere de câmpuri de profil (neimplementată)
Ar intra în `AvatarAppearance` versiunea 2 și ar fi validate de server ca liste închise. Emoțiile nu se salvează: sunt trimise ca evenimente de joc, dacă vor fi sincronizate.

| Câmp | Valori permise | Implicit |
|---|---|---|
| `faceEyeShape` | `round`, `oval`, `sleepy` | `round` |
| `faceIris` | `blue`, `green`, `brown`, `amber`, `gray`, `violet` | `brown` |
| `faceLashes` | `none`, `soft`, `bold` | `none` |
| `faceBrows` | `thin`, `thick`, `arched`, `straight`, `short`, `fluffy`, `quirky`, `bold` | `thick` |
| `faceBrowColor` | `hair`, `black`, `dark_brown`, `brown`, `blond`, `ginger`, `gray` | `hair` |
| `faceLips` | `none`, `thin`, `medium`, `full` | `none` |
| `faceLipColor` | `natural`, `rose`, `red`, `berry`, `coral` | `natural` |
| `faceMouthSize` | `small`, `regular`, `comic` | `regular` |

Pe fir pot fi trimise ca indici în ordinea de mai sus, ca `miniFace`. Profilurile versiunii 1 primesc valorile implicite; `miniFace` rămâne pentru fețele originale până la decizia de înlocuire. Fața rămâne ascunsă de cască până la reveal, ca acum.

### Emoții de reveal în demo — 15 decembrie 2026 (Claude)
`CrewGroupReveal.useFaceKit` este activ doar în `LocalTurnDemo`. După `SetPortrait`, `HelmetRevealView.UseFaceKit` înlocuiește fața stoc din portretul Cute Mini (`SpaceBuddyHelmet.CustomPortrait`). La reacții, `CuteFaceRevealReactions` alege o emoție stabilă după jucător și rundă:
- respondent nedepistat: `relieved`, `evil_happy` sau `wink`;
- depistat: `busted_angry` sau `busted_gloom`;
- timp expirat: `busted_gloom`.

Emoția este redată cu menținere nelimitată până se închide casca. Aspectul feței este derivat din `head` și id-ul jucătorului, nu salvat. Câmpul `motion` din catalog dă mișcarea din timpul menținerii, limitată la primele 1,6 s. `FK_Shade` este URP Unlit transparent; efectul `shade` se estompează, nu se scalează.

### Portret ridicat în cască — 15 decembrie 2026 (Claude)
`CuteMiniPortrait.HelmetOffset` = (−0,2; −14,95; −2,9), cu 2,25 unități mai sus decât calibrarea inițială, ca gura să nu fie ascunsă de guler la `FrameCrewRow`. Accesoriile sunt tăiate de `HelmetAccessoryFit` după mutare, deci rămân în deschiderea vizierei.

### Sursa kitului este `.blend`-ul — 15 decembrie 2026 (Claude)
`Tools/cute-face-kit-export.py` este inclus în `CuteMini_FaceKit.blend` ca textul `export_to_unity.py` (`use_module`) și adaugă butonul **Cute Face Kit > Export to Unity**.

Exportul:
- coace `matrix_basis` al fiecărei piese în mesh, cu tot cu shape keys, și readuce originea pe pivot;
- citește metadatele din Custom Properties, grupul din colecție, culorile din `FK_*` (fără copiile `.001`) și restul catalogului din textul `catalog_settings.json`;
- scrie FBX-ul cu aceleași setări ca generatorul și salvează fișierul.

Generatorul cere acum `--force` și folosește același export.

### Kitul facial în tot jocul — 15 decembrie 2026 (Claude)
`CuteMiniPortrait.Create(..., faceKit: true)` (implicit) apelează `CuteFaceKit.ReplaceMiniFace` cu `CuteFaceRevealReactions.LookFor(appearance)`.
- Aspectul este derivat determinist din câmpurile existente ale `AvatarAppearance`: gen, piele, păr, culoarea părului, ochelari, pălărie și mască.
- Expresia pornește din `EmotionForMiniFace(appearance.miniFace)`.
- Reveal-ul (`CrewGroupReveal`, `useFaceKit` implicit `true`) redă reacțiile animate.
- Pentru fața veche din pachet se trimite `faceKit: false`.

Alegerea liberă a ochilor, irisului și sprâncenelor rămâne pentru câmpurile de profil propuse mai sus.

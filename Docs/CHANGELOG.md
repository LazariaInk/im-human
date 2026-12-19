# Jurnal de schimbări — I'm Human

Jurnal comun pentru Codex, Claude și modificări manuale. Cea mai nouă intrare stă sus.
Istoricul de dinainte de 15 decembrie 2026 este în `DEVELOPMENT.md` și `PROGRESS.md`.

## Șablon

```md
## AAAA-LL-ZZ — Titlu scurt
- **Autor:** Codex | Claude | Manual
- **Cerință:** ce s-a cerut
- **Schimbări:** ce face diferit jocul sau proiectul
- **Fișiere:** căile modificate
- **Integrare în Unity:** pașii necesari sau „niciunul”
- **Verificat:** ce s-a rulat efectiv și rezultatul
- **De verificat:** ce a rămas de probat
- **Corecții ulterioare:** completat dacă schimbarea a trebuit reparată
```

---

## 2026-12-19 — Sincronizare GitHub client și backend
- **Autor:** Codex
- **Cerință:** commit și push pentru starea actuală a clientului Unity și a backendului.
- **Schimbări:** pregătirea surselor, scenelor, graficii, sunetelor și atelierelor Blender pentru GitHub; backupurile automate Blender sunt ignorate. Backendul este publicat separat, cu o configurație fără chei, coduri de acces și instrucțiuni NPC locale.
- **Fișiere:** toate modificările locale existente destinate versionării, `.gitignore`, `Docs/CHANGELOG.md`; backend în repository-ul `im-human-server`.
- **Integrare în Unity:** clonează cu Git LFS instalat și rulează `git lfs pull`; deschide proiectul cu versiunea Unity din ProjectVersion.txt.
- **Verificat:** remote-urile ambelor repository-uri și căutare de formate cunoscute de chei API în fișierele text destinate publicării.
- **De verificat:** importul pe un calculator nou și testul complet de joc. Nu s-au rulat builduri sau teste gameplay pentru această sincronizare.
- **Corecții ulterioare:** —


## 2026-12-16 — Propriul astronaut ascuns la terminal; fața nouă nu mai poate bloca meciul
- **Autor:** Claude
- **Cerință (din test):**
  - La scrierea întrebării și a răspunsului, ecranul era acoperit de propriul personaj; utilizatorul nu vrea să-l vadă.
  - Separat: coechipierul a primit votul în loc de răspuns.
- **Schimbări:**
  - `LocalSeatVisibility` (nou): în QUESTION, ANSWER și VOTE ascunde astronautul jucătorului local, doar pentru camera lui, cu `Renderer.forceRenderingOff`. Ceilalți jucători îl văd în continuare. Revine la reveal, la reshuffle și la ieșirea din meci.
  - `CuteMiniPortrait` și `CrewGroupReveal`: crearea feței noi și redarea emoțiilor sunt protejate cu try/catch. O eroare în kitul facial se scrie în log, fața veche rămâne, iar reveal-ul continuă. Fără protecție, o excepție ar fi oprit corutina de reveal.
- **Fișiere:** `Presentation/LocalSeatVisibility.cs` (nou), `Online/ShipOnlineController.cs`, `Presentation/CuteMiniPortrait.cs`, `Presentation/CrewGroupReveal.cs`.
- **Integrare în Unity:** niciunul.
- **Verificat:** compilarea și buildul batch: `Builds/Im-Human-Windows-2026-12-16-000323`, Succeeded, 0 erori.
- **De verificat:**
  - la întrebare și la răspuns se vede terminalul, nu propriul personaj;
  - bug-ul cu votul: cauza nu e găsită. Pe server, cele două echipe au mereu câte un om, iar toată echipa adversă răspunde. Logica de vot și de răspuns nu a fost modificată azi. E nevoie de `Player.log` de pe PC-ul celuilalt jucător.
- **Corecții ulterioare:** —

## 2026-12-15 — Build Windows pentru testare
- **Autor:** Claude
- **Cerință:** build de client pentru testare.
- **Schimbări:**
  - Buildul a fost cerut prin `Temp/build-windows.request`, apoi `WindowsPlaytestBuild` l-a făcut automat după recompilare.
  - Rezultat: `Builds/Im-Human-Windows-2026-12-15-220155/I'm Human.exe`.
- **Fișiere:** doar buildul.
- **Integrare în Unity:** niciunul.
- **Verificat:**
  - compilarea scripturilor a reușit;
  - buildul a reușit: `Succeeded`, 0 erori, 2 avertismente, 616 MB.
- **De verificat:** testarea cerută: creatorul, un meci pe două PC-uri, scena aleatorie și fețele la reveal. Serverul trebuie pornit cu JAR-ul nou.
- **Corecții ulterioare:** —

## 2026-12-15 — Fața aleasă în creator, sincronizată online
- **Autor:** Claude
- **Cerință:** implementarea a ce lipsea la fețele noi înainte de testare.
- **Schimbări:**
  - **Creator:** în secțiunea FAȚĂ apar alegerile Ochi, Culoare ochi, Sprâncene și Buze. Buzele apar numai la fete, iar sprâncenele feminine nu apar la băieți. Fiecare are și varianta „Automat”.
  - **Opțiuni:** vin din catalogul exportat din `.blend`, prin noul `Faces/CuteFaceChoices.cs`. Etichetele sunt traduse în `ui.json` (ro, en, ru).
  - **Aspect:** `AvatarAppearance` are câmpurile `miniEyes`, `miniIris`, `miniBrows` și `miniLips`. 0 înseamnă automat; k înseamnă intrarea k−1 din catalog. `CuteFaceRevealReactions.LookFor` aplică alegerile peste aspectul automat, apoi regula feminin/masculin.
  - **Protocol:** `WireAppearance` trimite `version: 2` cu cele patru câmpuri, iar la reveal acceptă versiunile 1 și 2.
  - **Backend:** `CuteMiniAppearance` acceptă versiunea 2 (13 câmpuri, intervale 0–16) și în continuare versiunea 1. `AppearanceView` întoarce aspectul în versiunea primită. Protocolul e documentat în `PROTOCOL.md`.
  - **Bug reparat:** reacția de la reveal era aleasă după un contor local de reveal-uri. Un client reconectat putea vedea altă emoție decât ceilalți. Acum se folosește tura de la server (`match.round` și `match.half`).
- **Fișiere:**
  - Unity: `AvatarPortraitAssets.cs`, `ShipProtocol.cs`, `ShipOnlineController.cs`, `CrewGroupReveal.cs`, `Faces/CuteFaceRevealReactions.cs`, `Faces/CuteFaceChoices.cs` (nou), `Resources/Localization/ui.json`;
  - backend: `CuteMiniAppearance.java`, `AppearanceView.java`, `GameSocket.java`, `AppearanceVersionTest.java` (nou), `LobbyIntegrationTest.java` (trimite acum versiunea 2), `Docs/PROTOCOL.md`.
- **Integrare în Unity:** niciunul.
  - **Atenție:** clientul nou trimite versiunea 2, pe care serverul vechi o respinge. Pornește JAR-ul nou înainte de test.
- **Verificat:**
  - backend `mvnw.cmd package`: 72 de teste trecute, inclusiv testul WebSocket cu aspect versiunea 2 de la profil până la reveal;
  - JAR-ul a fost reconstruit.
- **De verificat:**
  - compilarea Unity (Unity era deschis);
  - creatorul: opțiunile se schimbă vizibil pe față, iar la schimbarea genului dispar buzele și sprâncenele feminine;
  - online: fața aleasă apare la reveal și pe celălalt PC.
- **Corecții ulterioare:** —

## 2026-12-15 — Kitul facial nou folosit peste tot în joc
- **Autor:** Claude
- **Cerință:** grafica nouă a fețelor să fie în joc, nu doar în demo.
- **Schimbări:**
  - `CuteMiniPortrait.Create` înlocuiește fața Cute Mini din pachet cu kitul facial original. Asta acoperă creatorul de personaje, meniul, portretul de profil, scaunele, reveal-ul online și demo-ul.
  - Fața veche rămâne doar dacă kitul lipsește.
  - Aspectul feței (ochi, iris, sprâncene, buze) e derivat numai din aspectul salvat: gen, piele, păr, culoarea părului și accesorii. Astfel aceeași persoană arată la fel în creator, în meniu și pe toți clienții dintr-un meci. Nu există câmpuri noi de profil, iar protocolul și backendul rămân neschimbate.
  - Codul care încă setează `miniFace` (reveal, meniu, previzualizări) e mapat pe emoțiile kitului (`EmotionForMiniFace`), de exemplu 13 → `busted_angry`, 7 → `happy`, 9 → `sad`.
  - `CrewGroupReveal.useFaceKit` e acum activ implicit. Reacțiile animate de la reveal (`relieved`, `evil_happy`, `wink`, `busted_angry`, `busted_gloom`) rulează și online. Alegerea depinde de id-ul jucătorului și de rundă, deci e aceeași pe toți clienții.
  - Previzualizarea kitului reutilizează kitul existent din portret.
- **Fișiere:** `CuteMiniPortrait.cs`, `CrewGroupReveal.cs`, `LocalTurnDemo.cs`, `Faces/CuteFaceRevealReactions.cs`, `Faces/CuteFaceKitPreview.cs`.
- **Integrare în Unity:** după reimport, **I'm Human > Fețe > Refă materialele și scena kitului**, dacă nu a fost rulat după ultimele schimbări de culori.
- **Verificat:** nimic rulat; Unity era deschis, deci nici compilarea nu e verificată.
- **De verificat:**
  - compilarea;
  - creatorul de personaje și meniul (fața nouă, neutră);
  - un meci online cu două PC-uri: la reveal, aceeași față și aceeași emoție la ambii;
  - Sunbox rămâne neschimbat.
- **Limită:** jucătorul nu poate alege încă ochii, irisul sau sprâncenele. Pentru asta trebuie câmpurile de profil propuse în `DEVELOPMENT.md`, care cer schimbări în protocol și backend.
- **Corecții ulterioare:** —

## 2026-12-15 — ROADMAP actualizat cu stadiul real
- **Autor:** Claude
- **Cerință:** stadiul jocului, backend și Unity, actualizat în documentul de stadiu.
- **Schimbări:**
  - `im-human-server/Docs/ROADMAP.md` era din 12 noiembrie; l-am rescris la data de azi.
  - Secțiunea „Ce avem” e acum împărțită pe backend și Unity și include camerele multiple, scenele sincronizate cu cinci locații și cele 69 de teste.
  - Am adăugat trei iterații noi: scene sincronizate, voice pe echipe în Unity și fețe expresive online.
  - Am adăugat timeout-ul la `LOADING` ca decizie deschisă.
  - Notele din 21–22 noiembrie sunt păstrate la „Istoric”.
- **Fișiere:** `im-human-server/Docs/ROADMAP.md`.
- **Integrare în Unity:** niciunul.
- **Verificat:** nimic rulat; schimbare doar de documentație.
- **De verificat:** procentele (~75–80% pentru versiunea privată, ~45% pentru cea publică) sunt estimări și trebuie confirmate de utilizator.
- **Corecții ulterioare:** —

## 2026-12-15 — Locația meciului aleasă aleatoriu din toate cele cinci scene
- **Autor:** Claude
- **Cerință:** la fiecare meci, scena să fie aleasă aleatoriu și să fie aceeași pentru toți jucătorii din lobby.
- **Schimbări:**
  - Backendul alegea deja aleatoriu din `game.scene-ids`, dar lista conținea doar `ship_main`.
  - În `im-human-server/src/main/resources/application.properties` am pus `game.scene-ids=ship_main,cabin_ward,crew_quarters,night_arcade,laboratory`.
  - Am actualizat `Docs/SCENES.md` din backend.
  - Unity nu a avut nevoie de schimbări: catalogul și Build Settings conțin deja cele cinci scene, iar fiecare are `ShipPreviewController`.
- **Fișiere:** backend: `application.properties`, `Docs/SCENES.md`; JAR reconstruit.
- **Integrare în Unity:** niciunul. Toți jucătorii au nevoie de un build care conține cele cinci scene; altfel clientul afișează eroare și meciul rămâne în `LOADING`.
- **Verificat:**
  - `mvnw.cmd package`: 69 de teste trecute;
  - JAR-ul nou conține lista de cinci scene.
- **De verificat:** câteva meciuri la rând pe două PC-uri, cu aceeași scenă la ambii jucători și scene diferite de la un meci la altul. Alegerea este aleatorie, deci o scenă se poate repeta.
- **Corecții ulterioare:** —

## 2026-12-15 — Părul nu mai iese peste marginea căștii
- **Autor:** Claude
- **Cerință:** chiar dacă părul e mai mare decât casca, casca trebuie să fie „deasupra” lui (ca un z-index mai mare), iar părul să nu mai iasă afară.
- **Schimbări:**
  - `HelmetAccessoryFit` taie deja părul, ochelarii, pălăria și masca la conturul deschiderii căștii. Conturul era calculat după mărimea sticlei vizierei (98 %), care acoperă și marginea roșie, așa că șuvițele treceau peste margine.
  - Tăietura e acum la marginea interioară a deschiderii: 90 % pe lățime și 86 % pe înălțime, cu 32 de segmente în loc de 16. Conturul tăieturii e mai rotund, iar marginea căștii acoperă tăietura.
  - Factorii sunt `OpeningInsetX` și `OpeningInsetY`, ca să poată fi ajustați.
- **Fișiere:** `Assets/Scripts/Presentation/HelmetAccessoryFit.cs`.
- **Integrare în Unity:** niciunul. Se aplică în joc și în previzualizarea kitului facial, cu opțiunea „În casca jocului”.
- **Verificat:** nimic rulat; Unity era deschis.
- **De verificat:** frizura „Păr 1” și o frizură înaltă în cască. Dacă se vede o tăietură dreaptă în păr, factorii trebuie măriți; dacă părul încă trece peste margine, trebuie micșorați.
- **Corecții ulterioare:** —

## 2026-12-15 — Umbra de la evil_happy cu gradient de sus în jos
- **Autor:** Claude
- **Cerință:** tonul unic nu arată bine; violetul trebuie să scadă treptat de sus în jos.
- **Schimbări:**
  - Textura nouă `Resources/CuteFaceKit/ShadeGradient.png` (4×256) conține doar alfa: violet plin pe creștet, aproximativ 30 % în zona ochilor și 0 la marginea de jos.
  - `Fx_shade_Shell` are UV-uri verticale: V=0 la marginea de jos și V=1 pe creștet.
  - `CuteFaceKit.SetEffect` pune textura în `_BaseMap` prin property block, deci funcționează și fără meniul de materiale.
  - `CuteFaceKitTools` atribuie textura materialului `FK_Shade` și setează Clamp la import.
  - În `.blend`, materialul folosește aceeași textură pentru alfa.
  - Generatorul a fost sincronizat.
- **Fișiere:**
  - `CuteMini_FaceKit.blend`;
  - FBX reexportat, `ShadeGradient.png` (nou);
  - `CuteFaceKit.cs`, `CuteFaceKitTools.cs`;
  - `Tools/build-cute-face-kit.py`.
- **Integrare în Unity:** reimport automat. Meniul **Refă materialele și scena kitului** este recomandat, pentru Clamp.
- **Verificat:**
  - exportul a reușit (179 de piese);
  - în randarea Blender, umbra e plină pe creștet, scade peste frunte și dispare sub ochi;
  - generatorul trece verificarea de sintaxă.
- **De verificat:** aspectul în Unity (Unity era deschis).
- **Corecții ulterioare:** —

## 2026-12-15 — Umbra de la evil_happy: violet închis, opac, sub ochi
- **Autor:** Claude
- **Cerință:** la `evil_happy`, umbra să fie un violet închis uniform, netransparent, și să coboare sub ochi.
- **Schimbări:**
  - În `.blend` am refăcut `Fx_shade_Shell` din capul de referință, cu tăietura la înălțimea 0,758 (înainte 0,818). Acum trece sub ochi și se oprește deasupra gurii.
  - `FK_Shade` are culoarea `#3B1461`, opacă (înainte `#2B0D4D` la 46 %).
  - În Unity, `FK_Shade` rămâne pe materialul Unlit cu amestec alfa, ca umbra să apară treptat. Când apare complet, e opacă.
  - Am aplicat aceleași valori și în generator.
- **Fișiere:** `CuteMini_FaceKit.blend`, FBX și `catalog.json` reexportate, `Tools/build-cute-face-kit.py`, `Assets/Editor/CuteFaceKitTools.cs`.
- **Integrare în Unity:** după reimport, **I'm Human > Fețe > Refă materialele și scena kitului**.
- **Verificat:**
  - exportul a reușit (179 de piese);
  - într-o randare Blender, umbra acoperă capul până sub ochi, ochii și sprâncenele rămân deasupra ei, iar gura rămâne liberă.
- **De verificat:** nuanța și apariția treptată în Unity, la reveal (Unity era deschis).
- **Corecții ulterioare:**
  - Utilizatorul a cerut din nou un singur ton, fără transparență.
  - `CuteFaceKit.SetEffect` ia culoarea umbrei din `catalog.json`, nu din material. Astfel umbra e opacă la final și înainte să fie rulat meniul de materiale.
  - În `.blend`, `FK_Shade` folosește un nod Emission. Previzualizarea din Blender arată un singur ton, fără umbre de lumină. Exportul citește în continuare Base Color din Principled.
  - Neverificat în Unity.

## 2026-12-15 — Buze și sprâncene feminine doar la fete
- **Autor:** Claude
- **Cerință:** băieții să nu poată pune buze și sprâncene feminine; acestea rămân doar pentru fete.
- **Schimbări:**
  - Catalogul are lista nouă `femaleOnly`: sprâncenele `thin` și `arched` și toate mărimile de buze în afară de `none`. Lista se editează în `.blend`, în textul `catalog_settings.json`.
  - `CuteFaceCatalog`: `BrowStylesFor`, `LipSizesFor` și `Enforce`. La un personaj masculin, `Enforce` scoate alegerile feminine.
  - Previzualizarea kitului: la mostra masculină, opțiunile de buze nu mai apar, iar lista de sprâncene nu mai conține stilurile feminine.
  - Fața de la reveal aplică și ea regula.
- **Fișiere:**
  - `CuteMini_FaceKit.blend` și `catalog.json`, reexportat;
  - `Tools/build-cute-face-kit.py`;
  - `CuteFaceCatalog.cs`, `CuteFaceKitPreview.cs`, `CuteFaceRevealReactions.cs`;
  - `Docs/GAME_DESIGN.md`.
- **Integrare în Unity:** niciunul.
- **Verificat:** exportul din `.blend` (179 de piese); lista `femaleOnly` apare în `catalog.json`.
- **De verificat:**
  - compilarea în Unity, care era deschis;
  - în `I'm Human > Fețe > Previzualizare kit facial`, mostra masculină nu are rândul „Buze”, iar la sprâncene nu apar `thin` și `arched`.
- **Diferență față de designul anterior:** până acum, oricare dintre stiluri era disponibil pentru oricine.
- **Corecții ulterioare:** —

## 2026-12-15 — Picătura de transpirație deasupra liniilor de șoc
- **Autor:** Claude
- **Cerință:** la `shocked`, picătura se amesteca cu liniile de șoc; trebuie să fie deasupra lor.
- **Schimbări:** picătura stătea la aceeași înălțime ca liniile, iar conturul ei sub ele. În `.blend` am ridicat de pe suprafața capului:
  - conturul la 0,0080;
  - picătura la 0,0086;
  - luciul la 0,0092.

  Liniile au rămas la 0,0070. Am aplicat aceleași valori și în generator.
- **Fișiere:** `CuteMini_FaceKit.blend`, `Tools/build-cute-face-kit.py`, FBX și `catalog.json` reexportate.
- **Integrare în Unity:** reimport automat; nu trebuie rulat niciun meniu.
- **Verificat:** exportul din `.blend` (179 de piese); înălțimile noi măsurate în mesh-uri.
- **De verificat:** aspectul în Unity (`shocked`, `panicked`). Randarea de control din Blender nu a afișat efectele pe capul de previzualizare.
- **Corecții ulterioare:** —

## 2026-12-15 — Kitul facial se editează direct în Blender
- **Autor:** Claude
- **Cerință:** utilizatorul vrea să retușeze singur fețele în Blender, fără script.
- **Schimbări:**
  - `CuteMini_FaceKit.blend` este acum sursa kitului.
  - În Blender, tab-ul **Cute Face Kit** are butonul **Export to Unity**, care:
    - coace în mesh mutările pieselor;
    - readuce originile pe pivot;
    - scrie FBX-ul și `catalog.json`;
    - salvează fișierul.
  - Metadatele pieselor sunt proprietăți pe obiecte, culorile vin din materialele `FK_*`, iar emoțiile și listele sunt editabile în textul `catalog_settings.json`.
  - Generatorul nu mai suprascrie `.blend`-ul fără `--force`.
- **Fișiere:** `Tools/cute-face-kit-export.py` (nou), `Tools/build-cute-face-kit.py`, `ArtSource/Characters/CuteMini/FaceKit/CuteMini_FaceKit.blend`, `README.md` (kit), FBX și `catalog.json` reexportate.
- **Integrare în Unity:** niciunul.
- **Verificat:**
  - Generatorul refuză fără `--force`; cu `--force` a generat fișierul.
  - Catalogul exportat are aceleași 179 de piese și metadate ca înainte. Diferă doar ultima cifră hexa la `FK_Shade` și `FK_Shock`, din rotunjire.
  - Într-o copie a fișierului am mutat și scalat o piesă și am mutat o pleoapă cu shape keys, apoi am rulat operatorul butonului (`cutefacekit.export`). Originile au revenit pe pivot, shape keys au rămas, exportul a reușit. Apoi am reexportat din sursa neatinsă.
- **De verificat:** butonul în interfața Blender, folosit manual. Importul în Unity: captura automată nu a rulat, pentru că Unity era deschis.
- **Corecții ulterioare:** —

## 2026-12-15 — Corecții la emoțiile kitului facial
- **Autor:** Claude
- **Cerință:** observațiile utilizatorului după testul în demo.
- **Schimbări:**
  - `confused` și toate emoțiile cu `sweat`: picătura e de 1,3× mai mare și mai jos, sub linia părului. Liniile de șoc au coborât puțin ca să nu se suprapună cu ea.
  - `comic_angry` și `busted_angry`: semnul de nervi e mai jos, deasupra capătului sprâncenei, și de 1,3× mai mare. Forma nouă urmează imaginea de referință: patru arce separate, îndoite spre centru, cu capetele răsfrânte și spații între ele. Liniile radiale lasă loc pentru el.
  - `evil_happy`: umbra este acum un singur strat violet uniform peste toată jumătatea de sus a capului, inclusiv creștetul și spatele, construit din mesh-ul capului (`Fx_shade_Shell`). Treptele și dungile au dispărut.
  - `panicked`: gura `panic` nu mai are zeci de colți. Acum e o gură simplă, înaltă, cu colțuri rotunjite, un rând de dinți sus și limba jos, după imaginea de referință. Picătura s-a mutat puțin spre exterior, ca să nu atingă ochii de șoc.
  - `busted_angry`: gura `shout` e inversată, arcuită sus și dreaptă jos, ca să arate furie, nu râs. Colțul atârnă de sus, limba e jos.
  - Buzele apar doar pe gurile obișnuite: `line`, `smile`, `grin`, `laugh`, `o_small`, `o_big`, `frown`, `flat_down` și `cheeky`. Gurile comice (`wavy`, `squiggle`, `evil_grin`, `grit`, `panic`, `shout`, `dismay`, `wail`, `smirk`, `pout`) nu mai au buze, care arătau ca un bug. Atinge emoțiile confused, embarrassed, evil_happy, comic_angry, panicked, crying, smug, busted_angry și busted_gloom.
  - `evil_happy`: rânjetul `evil_grin` are colțuri rotunjite, contur subțire și doar trei linii de dinți. Vârfurile ascuțite făceau conturul să se umfle în pene negre.
  - `busted_gloom`: valurile mov sunt mai lungi și mai groase. Gura e una nouă, `dismay`: deschisă, ca un „D:” întors, cu tremur ușor.
- **Fișiere:** `Tools/build-cute-face-kit.py`, `Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit/CuteFaceKit.fbx`, `catalog.json`, `ArtSource/Characters/CuteMini/FaceKit/*`.
- **Integrare în Unity:** după reimport, rulează `I'm Human > Fețe > Refă materialele și scena kitului`, ca umbra să primească noua culoare și transparență.
- **Verificat:** generare Blender fără erori și foaia de emoții inspectată pentru cele patru emoții.
- **De verificat:** în Unity și în demo. Captura automată nu a rulat, pentru că Unity era deschis.
- **Corecții ulterioare:** —

## 2026-12-15 — Fața Cute Mini ridicată în cască
- **Autor:** Claude
- **Cerință:** gura să se vadă la reveal; gulerul căștii o acoperea, atât la fețele originale cât și la kitul nou.
- **Schimbări:** portretul Cute Mini stă cu 2,25 unități mai sus în cască (y −17,2 → −14,95). Asta include capul, fața, părul, ochelarii, pălăria și masca, și se aplică în demo, online și How to play. Portretul din meniu se recentrează singur și nu e afectat. Calibrarea este acum `CuteMiniPortrait.HelmetOffset`.
- **Fișiere:** `Assets/Scripts/Presentation/CuteMiniPortrait.cs`
- **Integrare în Unity:** niciunul. Buildul Windows existent nu include schimbarea.
- **Verificat:**
  - Capturi în batch la patru înălțimi (0; 1,5; 2,25; 3), cu kitul: unghiul jocului, lateral și toată casca, plus o variantă cu ochelari și pălărie.
  - La 1,5 gura atinge încă gulerul. La 3 pălăria atinge marginea de sus. La 2,25 gura e liberă și capul rămâne în cască.
  - Capturile kitului refăcute cu valoarea finală.
- **De verificat:** fețele originale (nu kitul) și măștile într-un meci real; toate coafurile și pălăriile, mai ales cele înalte.
- **Corecții ulterioare:** —

## 2026-12-15 — Emoții de reveal în kitul facial, testabile în demo
- **Autor:** Claude
- **Cerință:** cinci emoții noi după imaginea de referință, animate și testabile în demo: fericit că nu a fost prins, „evil happy”, face cu ochiul, enervat că a fost depistat, deprimat că a fost prins.
- **Schimbări:**
  - Emoții originale noi în kit: `relieved`, `evil_happy`, `wink`, `busted_angry`, `busted_gloom`.
  - Piese noi: ochi „răi” strălucitori și ochi care face cu ochiul; gurile `evil_grin`, `shout`, `pout` și `cheeky`; efectele `shade`, `burst`, `gloom` și `wink_star`.
  - Animație: atac rapid. În primele ~1,6 s, chicotit, tremur de nervi sau oftat, apoi fața stă pe loc. Ochiul face cu ochiul după o clipă cu ochii deschiși; efectele sunt animate.
  - În demo (`LocalTurnDemo`), respondentul HUMAN cu Cute Mini primește fața din kit la reveal. Dacă scapă, joacă una din primele trei emoții; dacă e prins sau îi expiră timpul, una din ultimele două. Online, How to play și runda cronometrată rămân neschimbate.
  - Genele se ascund când pleoapa e mult coborâtă.
- **Fișiere:** `Tools/build-cute-face-kit.py`, `Assets/Art/Characters/CuteFaceKit/*` (FBX, catalog, 3 materiale noi), `CuteFaceCatalog.cs`, `CuteFaceKit.cs`, `CuteFaceEmotePlayer.cs`, `CuteFaceRevealReactions.cs` (nou), `CrewGroupReveal.cs`, `HelmetRevealView.cs`, `SpaceBuddyHelmet.cs`, `LocalTurnDemo.cs`, `CuteFaceKitTools.cs`, `ArtSource/Characters/CuteMini/FaceKit/*`.
- **Integrare în Unity:** niciunul; materialele noi au fost create de meniul kitului.
- **Verificat:** generare Blender fără erori; foaia de emoții inspectată. Unity, în batch: compilare fără erori și captură în cască (`unity-helmet-reveal.png`: aproape, unghiul jocului, lateral) pentru ambele mostre, inspectată vizual.
- **De verificat:** demo în Play Mode: fața apare la deschiderea căștii, animația, alternarea emoțiilor pe runde. Gulerul căștii ascunde gura la camera de reveal. Dacă aspectul salvat folosește Sunbox, fața kitului nu apare.
- **Corecții ulterioare:** —

## 2026-12-15 — Kit facial Cute Mini original (previzualizare)
- **Autor:** Claude
- **Cerință:** fețe Cute Mini personalizabile și originale: ochi cu iris recolorabil, gene, sprâncene, buze și mărimea gurii, 14 emoții temporare și efecte opționale, verificate întâi pe o mostră masculină și una feminină în cască.
- **Schimbări:** kit nou generat în Blender, cu 164 de piese pe un pivot comun și un catalog cu id-uri stabile. Unity primește scripturi de previzualizare și animație și o scenă de dev. Jocul, profilul, backendul și asseturile cumpărate sunt neschimbate. Detalii în `DEVELOPMENT.md` și în README-ul kitului.
- **Fișiere:** `Tools/build-cute-face-kit.py`, `ArtSource/Characters/CuteMini/FaceKit/*`, `Assets/Art/Characters/CuteFaceKit/*`, `Assets/Scripts/Presentation/Faces/*`, `Assets/Editor/CuteFaceKitTools.cs`, `Assets/Scenes/Dev/CuteFaceKitPreview.unity`, `Docs/DEVELOPMENT.md`, `Docs/CHANGELOG.md`.
- **Integrare în Unity:** `I'm Human > Fețe > Refă materialele și scena kitului`, apoi `Previzualizare kit facial`. Scena nu este în build.
- **Verificat:** generare Blender 5.3 fără erori; foi de contact inspectate. Unity, în batch: compilare și import fără erori, plus captură automată în cască din unghiul jocului, lateral și de sus, pentru ambele mostre, toate emoțiile și opțiunile, inspectată vizual. Pleoapele au fost refăcute cu blend shapes după ce primele variante lăsau pete pe piele.
- **De verificat:** animația în Play Mode; panoul scenei de previzualizare, folosit manual; dacă L este stânga personajului; integrarea în `CuteMiniPortrait`. La camera de reveal gulerul căștii ascunde gura, la fel ca la fețele originale; trebuie decis dacă se ridică portretul.
- **Corecții ulterioare:** —

## 2026-12-15 — Prototip Blender pentru ochi colorați Cute Mini
- **Autor:** Codex
- **Cerință:** pregătirea editării fețelor în Blender, începând cu ochii colorați.
- **Schimbări:** copie de lucru cu două capete și expresiile Usual_01, iris editabil separat, pupilă și reflex. Originalele și jocul rămân intacte. Detalii în `DEVELOPMENT.md` și README-ul prototipului.
- **Fișiere:** `Tools/prepare-cute-mini-eyes.py`, `ArtSource/Characters/CuteMini/EyeColorPrototype/*`, `Docs/DEVELOPMENT.md`, `Docs/CHANGELOG.md`.
- **Integrare în Unity:** niciunul deocamdată; fișierul este intenționat în afara Assets.
- **Verificat:** analiză FBX, generare și randare cu Blender 5.3.1; verificare vizuală a PNG; redeschidere blend cu patru obiecte IRIS și textura împachetată.
- **De verificat:** editare manuală, export și import Unity, potrivirea în cască și adaptarea tuturor expresiilor. Nu este încă o funcționalitate în joc.
- **Corecții ulterioare:** —

## 2026-12-15 — Masă mai lungă în Laboratory
- **Autor:** Claude
- **Cerință:** jucătorii stăteau prea aproape unul de altul.
- **Schimbări:** distanța dintre locuri a crescut de la 1,35 m la 1,70 m; masa are 4,9 m în loc de 4,2 m. Scaunele, monitoarele, luminile și grinzile au fost mutate sau lungite la fel. Unghiul camerei a trecut de la 69° la 74°, ca toți trei să încapă la vot.
- **Fișiere:** `Assets/Scenes/Laboratory.unity`
- **Integrare în Unity:** reîncarcă scena dacă este deschisă. Buildul existent nu include schimbarea.
- **Verificat:** randări într-un proiect temporar: vedere generală și cadrul de vot pentru echipa roșie, la 16:9 și 16:10.
- **De verificat:** un meci în Play Mode, inclusiv terminalul și reveal-ul.
- **Corecții ulterioare:** —

## 2026-12-15 — Extraterestru mai mare în Laboratory
- **Autor:** Claude
- **Cerință:** extraterestrul din capsulă era prea mic.
- **Schimbări:** mărit cu 30% și centrat în capsulă.
- **Fișiere:** `Assets/Scenes/Laboratory.unity`
- **Integrare în Unity:** reîncarcă scena dacă este deschisă. Buildul existent nu include schimbarea.
- **Verificat:** măsurat și randat într-un proiect temporar, în poziția de repaus; rămâne în interiorul sticlei.
- **De verificat:** animația în Play Mode.
- **Corecții ulterioare:** —

## 2026-12-15 — Scena Laboratory și exploratorul de scene
- **Autor:** Claude
- **Cerință:** adăugarea scenei primite și o interfață pentru alegerea și explorarea scenelor.
- **Schimbări:** laboratorul este locație de meci (`laboratory`); meniul `I'm Human > Explorează scenele` oferă cameră liberă în cele cinci scene.
- **Fișiere:** `Assets/Art/Laboratory`, `Assets/Scenes/Laboratory.unity`, `SceneExplorer.cs`, `ShipSceneCatalog.cs`, `ShipPreviewController.cs`, `EditorBuildSettings.asset`, `GAME_DESIGN.md`, `DEVELOPMENT.md`
- **Integrare în Unity:** niciunul. Nu reimporta pachetul original peste proiect.
- **Verificat:** capturi din explorator; test online cu doi jucători simulați în Laboratory; build Windows reușit cu cinci scene.
- **De verificat:** votul și reveal-ul într-un meci real în Laboratory; comenzile exploratorului cu tastatura și mouse-ul.
- **Corecții ulterioare:** —

## 2026-12-15 — Scene sincronizate și lista de camere
- **Autor:** Claude
- **Cerință:** contractul backend `SCENES.md`: aceeași scenă pentru toți jucătorii unui meci.
- **Schimbări:** încărcare comună înainte de prima întrebare, progres, erori, reconectare și alegerea camerei din meniu.
- **Fișiere:** `ShipSceneCatalog.cs`, `ShipSceneSync.cs`, `ShipSession.cs`, `ShipProtocol.cs`, `ShipOnlineController.cs`, `ShipMenuCanvasView.cs`, `ui.json`, `WindowsPlaytestBuild.cs`, `EditorBuildSettings.asset`, `SceneSyncVerification.cs`, `ThreeRespondentsVerification.cs`
- **Integrare în Unity:** niciunul. Pe server se activează scenele în `game.scene-ids`, după distribuirea buildului.
- **Verificat:** compilare, localizare și test de rețea trecut pentru fiecare scenă și pentru un ID necunoscut.
- **De verificat:** două PC-uri reale. `ThreeRespondentsVerification` (meci complet) pică la „early answers leaked”; cauza nu este confirmată.
- **Corecții ulterioare:** eroarea de inițializare a personajelor se ștergea la fiecare cadru; reparată înainte de predare.

## 2026-12-15 — Jurnal comun de schimbări
- **Autor:** Claude
- **Cerință:** documentarea fiecărei schimbări, pentru a putea compara Codex cu Claude.
- **Schimbări:** jurnal nou și regula de completare a lui. Fără modificări în joc.
- **Fișiere:** `Docs/CHANGELOG.md`, `AGENTS.md`
- **Integrare în Unity:** niciunul
- **Verificat:** nu este cazul; s-a schimbat numai documentația.
- **De verificat:** nimic
- **Corecții ulterioare:** —

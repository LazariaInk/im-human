# ShipPreview conectat la backend

Acest mod de dezvoltare folosește proiecția per jucător din protocolul v1 al
backendului. BLUE este la Z negativ și RED la Z pozitiv. UUID-urile publice din
meci sunt asociate stabil cu locurile până la schimbarea matchId. Personajul
local vine din match.selfId. Identificatorul sesiunii este folosit separat în lobby.

## Pornire locală

Din rădăcina backendului, cu Java 21.

```powershell
.\mvnw.cmd verify
java -jar target/im-human-server-0.1.0-SNAPSHOT-exec.jar --spring.profiles.active=dev --server.address=127.0.0.1 --server.port=8081 --ai.provider=fake --translation.provider=fake --spring.config.import=
```

1. În Unity deschide ShipPreview și pornește Play. În **Settings** poți alege
   numele, limba mesajelor și volumul. Adresa implicită este ws://127.0.0.1:8081/ws.
   În meniul principal apasă **Play**.
2. Când apare camera administrată 000001, apasă **Acceptă**. În browser deschide
   http://127.0.0.1:8081/dev-client, folosește alt nume și intră în aceeași cameră.
3. Countdown-ul începe după al doilea jucător. Serverul confirmă startul.
   Scrie și votează pe terminalele navei când acțiunea îți este disponibilă.
4. După reveal, apasă **Tura următoare (dev)**. La final compară câștigătorul
   și rândurile scorului cu browserul, apoi folosește **Reia meciul (dev)**.
5. Pentru varianta offline repornește Play și alege **Demo offline**.

Sesiunea se păstrează în memoria clientului în timpul întreruperilor de
WebSocket. Poți proba o întrerupere temporară de rețea fără a opri procesul
backend. Clientul face RESUME, reconfigurează limba și cere SYNC. Oprirea Play
creează o nouă sesiune la pornire. La restartul backendului sesiunea veche expiră.

## Integrare și fișiere

- ShipSocket gestionează WebSocket și fragmentele text. ShipSession gestionează
  comenzile, ACK/ERROR, snapshot-urile, timeout-ul și reconectarea. ShipProtocol
  conține DTO-urile proiecției serverului.
- ShipOnlineController aplică starea în Update, controlează terminalele, camera
  și reveal-ul, și afișează lobby-ul, coechipierii și tabela serverului.
- ShipPreviewController instalează selectorul și pornește LocalTurnDemo numai
  când se alege offline. CrewTerminalView păstrează aceleași ecrane fizice.
  Nu este necesară editarea scenei sau instalarea unui pachet Unity.
- Reveal-ul este deduplicat după matchId și turnId. Un snapshot nou în aceeași
  fază poate actualiza traducerea fără a reseta textul scris sau camera.
- Controalele development de avansare, retry și reset apar numai în fazele
  relevante. Scorul și drepturile sunt validate de server.

## Verificări efectuate

Unity a parcurs un meci local cu un al doilea client WebSocket de test. Au
trecut lobby-ul, countdown-ul real, RESUME și SYNC, nouă ture, trei răspunsuri
umane și șase NPC, vizierele în scenă, câștigătorul identic și resetul. La
QUESTION, proiecția Unity nu conținea identități adverse. Raportul este în
AssetReview/VintageCrew/online-probe.txt. Scriptul backend full-game.mjs a
trecut separat până la tabel și reset cu providerul fake.

A doua conexiune din proba automatizată a fost un client de protocol.
Interfața browser dev-client se verifică manual cu pașii de mai sus.

### Cameră la așteptarea răspunsului

În QUESTION, ANSWER și VOTE, camera rămâne la terminalul echipei atribuite
jucătorului local de server. Pe celălalt terminal apare doar un mesaj neutru.
Întrebarea și răspunsul deja publicate de server apar pe terminalul propriu.
La REVEAL, camera merge la astronautul indicat de server.

Repornește Play, intră din Unity și browser în aceeași cameră și verifică
echipa din HUD. Pune o întrebare din browser. Unity trebuie să rămână la
propriul terminal cât timp adversarul scrie și după ce trimite întrebarea.
Verifică răspunsul și votul în turele în care Unity are rolul respectiv.
La reveal verifică astronautul selectat. Echipele sunt atribuite aleatoriu
de backend la start, inclusiv în testul cu doi jucători.


## Meniu, lobby și telefon

ShipFrontMenu desenează meniul peste ShipPreview. ShipOnlineController
folosește lista reală din ShipSession, actualizată periodic cât timp caută
o cameră. Acceptă trimite JOIN_ROOM. Lobby-ul arată membrii și countdown-ul
serverului, apoi intră automat în meci. Părăsește lobby-ul trimite LEAVE_ROOM.
Chatul este o simulare locală, cu cel mult 20 de mesaje. Numele și limba
mesajelor sunt păstrate în PlayerPrefs. Reglajele Muzică, Ambient și Efecte
folosesc ShipAudioDirector. Regiunea este afișată ca Auto pentru acest test.

Pentru telefon, păstrează backendul de dezvoltare pe 127.0.0.1:8081.
Conectează telefonul și PC-ul la aceeași rețea Wi-Fi. Din rădăcina proiectului
Unity rulează comanda de mai jos. Folosește adresa IPv4 Wi-Fi a PC-ului dacă
aceasta se schimbă.

```powershell
node Tools/ship-phone-preview.mjs 192.168.0.102
```

Deschide http://192.168.0.102:8082/dev-client pe telefon. Autentifică-te cu
alt nume și intră în camera 000001. Adaptorul redirecționează pagina și
WebSocket-ul spre același backend local. În pagina servită prin LAN, un
contor local înlocuiește crypto.randomUUID pentru corelarea mesajelor.
Folosește adaptorul pe rețeaua de test și oprește-l cu Ctrl+C când termini.
Dacă pagina nu se deschide pe telefon, verifică rețeaua și accesul la portul
8082 în firewallul PC-ului.

Verificat de pe PC prin adresa LAN. Pagina răspunde, scriptul HTML se parsează,
upgrade-ul WebSocket cu Origin identic reușește, iar AUTH_DEV primește ACK.
Proba de pe telefon și aspectul meniului în Play se verifică separat.

### Backend care ascultă pe adresa LAN

În configurația verificată, backendul ascultă pe 192.168.0.102:8081.
ShipOnlineController acceptă adrese ws/wss LAN și convertește o singură dată
valoarea locală veche la ws://192.168.0.102:8081/ws. Setările permit schimbarea
adresei dacă se schimbă rețeaua sau backendul revine pe localhost. Repornește
Play și apasă Play în meniu. Verificarea WebSocket a trecut pentru AUTH_DEV
și LIST_SERVERS, cu camera 000001 disponibilă. Compilarea Unity C# a trecut.


### Probă vizuală la masă

ShipPreviewController încadrează terminalul și astronauții. CrewTerminalView
retrage monitorul advers și estompează propriul ecran la reveal. ShipOnlineController
dirijează cadrele și ordinea verdict/scor. CrewTurnMarker și SpaceBuddySeatedIdle
folosesc locurile publice pentru marcaj și priviri. ShipFrontMenu include regula
de bluff în lobby. Schimbările sunt instalate la runtime.

Repornește Play și intră cu Unity și browserul în aceeași cameră. La întrebare,
verifică monitorul propriu și vizierele adverse în același cadru. La răspuns,
verifică diamantul auriu și privirile spre respondent. Votează și verifică
ordinea vizieră → verdict → scor. Dacă avansezi tura din browser, așteaptă
finalul animației din Unity. Capturile de regie folosesc text de probă.

Verificare efectuată în Unity Play. Capturile crew-at-table.png și crew-writing.png
din AssetReview/VintageCrew arată terminalul în cadru cu echipajul. După
retragerea monitorului advers sunt vizibile toate cele trei viziere din cadrul
de așteptare. Captura verifică regia vizuală, nu o tură live prin WebSocket.

### Camera rămasă în meci după deconectare

Dacă LIST_SERVERS raportează joinable=false și fază de meci, Unity afișează
camera și starea ei. Serverul păstrează meciul chiar și când players=0.
În tabul browser folosit în acel meci, apasă Conectare / reconectare, apoi
Reia meciul · test. Dacă sesiunea nu mai există, repornește backendul local.
Lista din Unity se actualizează automat și afișează Acceptă când camera revine.
Schimbarea de prezentare este în ShipOnlineController.cs.

### Nickname la reveal și privire din scaun

ShipProtocol citește match.result.nickname. După animația vizierei,
ShipOnlineController poziționează eticheta deasupra căștii asociate cu
match.respondentId și o elimină la schimbarea turei sau meciului.
Când serverul vechi nu trimite nickname, eticheta lipsește.

ShipPreviewController permite privirea limitată pe orizontală și verticală
în cadrul de la masă. Ține apăsat click dreapta și mișcă mouse-ul. Eliberează
butonul pentru revenirea lină la terminal. CrewTerminalView indică dacă
inputul este focalizat. Privirea cedează când scrii, când fereastra pierde
focusul și când camera pornește reveal-ul.

Integrare: pornește backendul cu JAR-ul actualizat și repornește Play în Unity.
Testează click dreapta și revenirea la ecran, apoi intră în câmpul de text
și verifică eliberarea cursorului. La un reveal HUMAN și unul AI verifică
nickname-ul deasupra căștii, absența sa înainte de reveal și dispariția la tura
următoare. Compilarea C# a trecut. Proba live rămâne de rulat.

### Play, căutare și Party

ShipFrontMenu desenează Play jos, centrat, Settings și Exit sus în dreapta,
și Party și Demo offline jos în stânga. ShipOnlineController păstrează
scena meniului pe durata căutării. Butonul afișează SEARCHING și trece la
CANCEL la hover. Escape anulează căutarea. Când serverul oferă o cameră,
dialogul Meci găsit permite Acceptă sau Refuză. Acceptă trimite JOIN_ROOM
și afișează nava după confirmare.

Party este o previzualizare locală cu lider și două locuri pentru invitații
simulate. Nickname-urile introduse rămân în client. Invitarea efectivă,
grupul sincronizat și intrarea în aceeași echipă cer suport din backend.

Integrare: repornește Play în ShipPreview. Verifică poziția butoanelor,
Settings, Party, Play → SEARCHING → hover → CANCEL, apoi Play → Meci găsit
→ Acceptă → lobby. Repetă cu Refuză și verifică revenirea în meniu.
Compilarea C# a trecut.

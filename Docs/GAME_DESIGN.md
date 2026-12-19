<!--
I'm Human — Game Design Document v0.5
Documentul sursă pentru implementare. Nu trata valorile marcate TBD ca reguli confirmate.
Actualizare: 2026-11-22
-->

# I’M HUMAN

> Game Design Document (GDD) — documentație inițială

Concept v0.5  |  22 noiembrie 2026  |  Platformă: PC (de confirmat)  |  Motor: Unity 3D

STATUS: Concept / pre-producție. Acest document descrie viziunea jocului și propunerile de prototip; valorile numerice și deciziile marcate „TBD” nu sunt finale.

## 1. Rezumatul jocului

I’m Human este un joc multiplayer 3D de social deduction, cu două echipe formate din personaje controlate de oameni reali și personaje NPC conduse de modele AI. Membrii unei echipe cunosc identitățile HUMAN/AI ale coechipierilor. Identitățile adversarilor sunt ascunse până la reveal.

Meciul are loc într-o navă spațială prietenoasă, la o masă comună. Echipele formulează întrebări pe rând; fiecare întrebare merge la toți cei trei adversari. Oamenii echipei care întreabă identifică separat fiecare răspuns ca HUMAN sau AI și confirmă un singur buletin cu trei alegeri. Cele trei căști se deschid simultan. Nimeni nu este eliminat definitiv. Meciul are trei runde complete, cu două jumătăți fiecare.

Actualizare confirmată la 21 noiembrie 2026: mecanica `THREE_RESPONDENTS` înlocuiește selecția unui singur respondent și cursa până la cinci puncte. Envelope-ul WebSocket rămâne v1.

## 2. Identitatea și experiența dorită

- Gen: multiplayer social deduction / party game / întrebări și bluff.
- Ton: prietenos, comic, ușor misterios; fără atmosferă horror.
- Fantezia centrală: „Poți să deosebești un om de un AI doar după cum răspunde?”
- Momentul reprezentativ: viziera se ridică; în cască există o față umană personalizată sau nu se află nimeni (AI).
- Ritm: ture scurte, discuții distractive, momente cinematice și un blackout care resetează pozițiile la masă.
## 3. Personaje, echipe și informații ascunse

Fiecare personaj este un „astronaut” cu un costum exterior similar/identic în meci. Sub costum, un jucător uman are propriul avatar/skin. Pentru AI, casca nu conține un cap uman: la reveal apare un mic monitor cu ochi digitali. Monitorul este ascuns înainte de reveal.

| Element | Regulă de concept |
| --- | --- |
| Echipe | Două echipe opuse; structură exactă de matchmaking: TBD. |
| Componență | Amestec de oameni reali și NPC-uri AI în fiecare echipă. |
| Secret | Identitatea HUMAN / AI este cunoscută în propria echipă și ascunsă adversarilor până la reveal. |
| Aspect | Același model de astronaut pentru toți; echipa A albastru mai saturat, echipa B roșu mai saturat, păstrând aspectul retro. Paleta indică numai echipa, niciodată identitatea HUMAN/AI. |
| După vot | Toate personajele rămân în meci; fără eliminare permanentă. |
| Vot | Voturile care contează sunt exprimate numai de oameni; AI-urile nu votează. |

Vertical slice-ul curent are șase personaje, câte trei în fiecare echipă. Locurile fără oameni sunt completate de NPC-uri AI.

### Comunicare în echipă

- Voice chat privat între oamenii din aceeași echipă, pentru pregătirea întrebărilor și discutarea votului. Adversarii nu aud conversațiile.
- Participarea vocală a NPC-urilor și fazele exacte în care canalul este disponibil rămân TBD.
- Răspunsurile către adversari rămân text pentru MVP; răspunsurile vocale sunt o decizie separată, încă TBD.
- Anonimizarea și reshuffle-ul urmăresc să împiedice reidentificarea de către adversari; coechipierii pot continua să se recunoască.

## 4. Bucla principală a meciului

1. Intrare în lobby / conectare în meci; serverul atribuie echipe, locuri și personaje anonime.
1. Serverul alege aleatoriu locația meciului, aceeași pentru toți jucătorii. Întrebarea începe numai după ce fiecare om a încărcat-o.
1. Un om desemnat din echipa activă trimite întrebarea până la termenul serverului. Durata curentă este 30 secunde; clientul citește termenul primit.
1. Toți cei trei adversari primesc aceeași întrebare. Fiecare om răspunde la terminalul propriei echipe; serverul completează răspunsurile NPC-urilor.
1. După trimitere, editorul propriu este blocat inclusiv după reconectare. Răspunsurile rămân ascunse până la expirarea termenului de răspuns (curent 30 secunde), chiar dacă toate sunt gata devreme. Mesajul de așteptare este neutru.
1. Echipa care a întrebat discută; fiecare om alege HUMAN sau AI pe holograma deasupra fiecărui respondent eligibil și confirmă un singur buletin complet. Pot exista 1–3 ținte eligibile. Buletinele individuale rămân private.
1. Camera încadrează rândul advers și toate cele trei viziere se deschid simultan. Fețele și plăcuțele holografice rămân vizibile; vocile reacțiilor sunt redate succesiv.
1. Se afișează rezultatul și punctajul; personajele continuă să participe.
1. La momentul de blackout stabilit, luminile se sting, astronauții își schimbă locurile / indicatoarele anonime și jocul continuă.
## 5. Reveal-ul: momentul semnătură

După încheierea votului, camera încadrează cei trei respondenți. Căștile se deschid simultan, apoi apar numele și identitățile. Pentru HUMAN cu profil se aplică aspectul Cute Mini publicat de server; în lipsa profilului se folosește aspectul implicit. AI afișează monitorul digital. Sunetele reacțiilor sunt decalate ca să nu se suprapună.

| Identitate | Ce vede echipa | Reacție posibilă |
| --- | --- | --- |
| HUMAN | Se vede fața / skinul avatarului uman de sub scafandru. | Zâmbet ironic, facepalm, gest comic „m-ați prins” / „nu m-ați ghicit”. |
| AI | Fără cap uman; monitor cu ochi digitali în interiorul căștii. | Bucuros dacă păcălește votul; nervos dacă este identificat. |

Reacția poate depinde de corectitudinea votului și poate fi personalizată prin emote-uri deblocate sau cumpărate. Reveal-ul este temporar: înainte de reluarea jocului, viziera se închide.

## 6. Blackout și reshuffle

La schimbarea fiecărui `turnId`, vizierele se închid și numele sunt ascunse. În timpul blackout-ului, clientul șterge maparea locurilor și o reconstruiește din noua proiecție a serverului. La aprinderea luminilor începe jumătatea următoare.

- Scop: să reducă posibilitatea de a urmări un personaj deja identificat și să ofere o tranziție memorabilă între runde.
- Serverul schimbă toate ID-urile publice, inclusiv `selfId`, la fiecare jumătate. Sunt reconstruite și asocierile chat/voice; audio-ul tamponat și indicatoarele vechi sunt șterse.
- Pentru a funcționa, sunt necesare identificatoare publice temporare legate de locuri / runde, nu nume de cont persistente.
- Riscuri de design: memorarea vocii, istoricului de chat, stilului de scris, skinului sau urmăririi mișcării poate dezvălui continuitatea identității; trebuie testate soluții de anonimizare și reguli de comunicare.
Important: reshuffle-ul schimbă locul/identitatea publică, NU realitatea că un personaj este controlat de același om sau AI. Nu se schimbă apartenența la echipă decât dacă se proiectează explicit un mod separat.

## 7. Vot și punctaj

- Fiecare identificare corectă aduce +1 punct personal; fiecare identificare greșită aduce −1. Un buletin complet poate aduce −3, −1, +1 sau +3.
- Echipa primește media punctelor votanților, calculată exclusiv de server. Scorul poate fi fracționar și negativ.
- Unity afișează `result.teamPoints` cu semn și totalurile `scoreboard.rows[].points`. Nu mai există verdict agregat sau prag de cinci puncte.
- Panoul final arată fiecare om din `scoreboard.players`: nickname, echipă, puncte, identificări corecte și greșite. Nu se publică buletinele celorlalți.

### Termene și excepții confirmate — 22 noiembrie 2026

- Countdown-ul folosește `phaseDeadline - serverTime`, apoi un ceas monoton local. La zero clientul blochează trimiterea și așteaptă serverul, fără a avansa faza sau a calcula penalizări. SYNC/RESUME păstrează termenul.
- Dacă întrebarea nu este trimisă, serverul scade 1 punct echipei și trece automat la jumătatea următoare. Notificarea se afișează o singură dată pentru jumătatea expirată.
- Omul care nu răspunde pierde 1 punct personal. Numai după termen, `earlyReveals` autorizează deschiderea căștii sale înaintea votului: nickname și „Timp expirat · −1 punct personal”. Holograma răspunsului arată „Nu a răspuns”, fără butoane de vot. El nu este inclus în buletin și nu aduce puncte pentru identificare.
- Dacă un AI nu poate livra răspunsul la termen, jumătatea este anulată tehnic, cu 0 puncte și fără dezvăluirea identităților sau penalizări personale. Nu se inventează replici. Această regulă are prioritate față de răspunsurile HUMAN lipsă.
- O jumătate anulată consumă una dintre cele șase. Ultima poate încheia direct meciul, fără respondenți în rezultat. Tabela finală afișează și `timeoutPenalties`; punctele personale sunt corecte minus greșite minus penalizările de răspuns.
- Votul nu are încă termen. Modificarea duratelor online rămâne responsabilitatea backendului; clientul nu fixează 30 secunde în cod.

## 8. Condiții de victorie

Meciul se încheie după trei runde complete, adică șase jumătăți. Echipele alternează întrebările. Interfața arată `match.round`, `match.half` și `scoreboard.totalRounds`. La final, YOU WIN rămâne verde și YOU LOSE roșu. `finishReason=DRAW` cu `winnerTeam=null` afișează EGALITATE într-o hologramă albastră. Se păstrează revanșa și finalul prin abandon.


## 9. NPC-urile AI: comportament și prompt

NPC-urile trebuie să încerce să răspundă credibil ca oameni reali, însă nu toate la fel. Fiecare poate avea o personalitate, un vocabular și o istorie fictivă consecventă. Răspunsurile nu trebuie să fie mereu perfecte, dar nici să introducă artificial greșeli evidente.

- Identitățile coechipierilor nu sunt secrete în propria echipă. NPC-urile nu primesc identitățile ascunse ale adversarilor; contextul despre coechipieri se limitează la ce este necesar rolului lor.
- AI-ul nu votează și nu primește acces la voturile oamenilor sau la informații ascunse care nu îi sunt permise.
- NPC-urile pot discuta, pune întrebări sau reacționa în limitele unui design care nu trădează că sunt AI; contribuția lor la pregătirea întrebărilor este TBD.
- Sistemul trebuie să apere prompturile interne de întrebări care încearcă să le extragă; personajul poate face bluff în ficțiunea jocului.
- Pentru fairness, aceeași prezentare vizuală și un tratament comparabil al timpilor de răspuns pentru oameni și AI.
Arhitectură sugerată: Unity comunică cu un game server autoritativ, iar serverul cheamă separat un serviciu AI. Prompturile și cheile API nu ajung în client.

## 10. Direcție artistică, cameră și sunet

- Scena principală `ShipPreview` folosește decorul cumpărat Expanded Colony pentru podea, pereți, masa de briefing, cele șase scaune, zona de pauză și bancul de diagnostic. Sala păstrează fereastra spre spațiu și iluminarea caldă. Cele două terminale de echipă folosesc monitoarele din același pachet și afișează interfața de întrebări și răspunsuri direct în rama fizică a ecranului.
- Scena alternativă `CabinWard` pune doi pereți cu câte trei cabine de WC față în față, cu un pat de operații în culoarul central. În această scenă, interfața de întrebare și răspuns se proiectează în fața locului jucătorului. Proiecțiile de scriere se sting la vot, iar răspunsurile și butoanele de vot apar deasupra celor trei respondenți.
- Pe patul din `CabinWard` stă o mumie stilizată, culcată pe burtă, cu membre scurte și înfășurate. Plăcuța „use this papper” și rola de bandaj fac gluma vizuală din încăpere.
- Scena alternativă `CrewQuarters` este un dormitor compact de navă, cu câte trei paturi de-a lungul celor doi pereți. Astronauții stau culcați pe o parte, cu capul sprijinit într-o mână, și respiră discret. Interfața de întrebare și răspuns se proiectează în fața patului.
- Scena alternativă `NightArcade` este sala de recreere a navei, cu automate de joc și snackuri. Astronauții stau în două rânduri de câte trei și se apleacă peste consolele portabile. Proiecțiile de scriere se sting la vot și lasă vizibile hologramele răspunsurilor.

- Scena alternativă `Laboratory` este un laborator de specimene. Echipele stau pe taburete, față în față, la o masă cu monitoare, sub lumini cyan și portocalii. Un specimen se zbate într-un tub lângă perete. Camera de vot stă mai aproape decât în celelalte scene, deoarece încăperea este îngustă.

- Decor: navă cosmică cu o masă comună; stil 3D stylized, friendly, recognoscibil.
- Lumini: calde și colorate, accente SF; blackout scurt cu eventuale lumini de urgență.
- Camere: cadru general al mesei, close-up pe cel care răspunde, close-up de reveal, revenire fluidă la cadru general.
- Cadrul general este din interiorul încăperii, aproape de nivelul astronauților, cu pereți și tavan vizibili; evităm aspectul de machetă privită de sus, din exterior.
- Cadrul general poate avea o mișcare cinematică lentă și discretă, cu opțiune de oprire; close-up-urile rămân stabile.
- Sunet: ambianță discretă de navă, mecanism de cască, reacții comice, stingere/reaprindere lumină și efecte de vot.
- Emote-uri: gesturi scurte și expresive; fără a obtura textul sau a distrage de la răspuns.
- Model ales pentru prototip: Space Buddy pe toate cele șase locuri demonstrative, cu idle de șezut, respirație, priviri și gesturi scurte. Numărul de locuri rămâne o valoare de prezentare, nu componența finală a meciului.
- Viziera Space Buddy este o piesă separată, cu balama; reveal-ul arată o față stilizată pentru HUMAN și interior gol pentru AI. Deschiderea și închiderea sunt animate, cu un mecanism sonor discret. Înainte de reveal, viziera este opacă pentru ambele variante.
- Direcție UI confirmată: scriere direct pe ecranul fizic al unui terminal de pe masă, cu apropierea camerei, fără modală suprapusă. După vot, camera trece la cosmonaut pentru reveal. Nu stabilește încă drepturile de alegere a întrebării în echipă.
- Fiecare echipă are propriul terminal pe latura ei a mesei, orientat spre membrii echipei. Ambele terminale permit scrierea și citirea cu scroll; nu sunt împărțite în terminal de scriere și terminal de citire.
- Fluxul camerei: ecranul echipei A pentru întrebare → ecranul echipei B pentru răspuns → ecranul A pentru vot → respondentul din B pentru reveal. La tura următoare rolurile se inversează. Accesul este automat, după o scurtă pauză, fără click obligatoriu pe ecran.
Instrumente Unity sugerate: Cinemachine pentru camere, Timeline/Animator pentru reveal și blackout, Audio Mixer pentru mixaj.

## 11. Meniu principal, profil, progresie și cosmetice

Meniul principal va fi tot într-o scenă 3D cinematică, cu o cameră în mișcare și o prezentare a astronautului / navei. Designul final este încă TBD.

- Acțiuni principale: Play / Find Match; Create Lobby / Invite Friends (forma exactă de matchmaking și server: TBD).
- Setări de bază: sunet, muzică, grafică, limbă, controale, accesibilitate.
- Profil și personalizare: avatar, față/skin de sub scafandru, emote-uri, eventual accesorii non-competitive.
  - Confirmat (15 decembrie 2026): buzele și sprâncenele feminine (`thin`, `arched`) se pot alege numai la personajele feminine. Băieții au gura fără buze și doar stiluri de sprâncene masculine.
- Recompense: XP, rating competitiv și monedă pentru cosmetice — mecanismul economic TBD.
- Skinurile trebuie să fie vizibile în lobby, meniu, reveal și victorie, fără să ofere indicii despre HUMAN / AI înainte de reveal.
## 12. Multiplayer și sisteme tehnice

| Modul | Responsabilitate |
| --- | --- |
| Unity 3D client | Scena, personaje, camere, animații, UI, sunete, input. |
| Networking / Game Server | Lobby, echipe, state machine, ture, selecție aleatorie, voturi, scor, sincronizare. |
| Serviciu AI | Generare de răspunsuri, personalități NPC, moderare, timp de răspuns. |
| Backend / Bază de date | Conturi, inventar skinuri, progresie, economie, rating și istoric, dacă sunt introduse. |

Tehnologia concretă de networking și găzduire nu este aleasă. Serverul transmite clientului identitățile HUMAN/AI ale propriei echipe, dar ascunde identitățile adversarilor până la reveal-ul permis de faza curentă. Voturile individuale rămân private. Accesul la voice chat este controlat pe echipe.

## 13. MVP — ce construim prima dată

1. O singură scenă de navă + masă + camere cinematică / generală.
1. Un lobby simplu și două echipe cu personaje HUMAN/AI anonime.
1. Întrebări și răspunsuri text, cu ture gestionate de server.
1. Voice chat privat în echipă și afișarea identităților HUMAN/AI ale coechipierilor.
1. Un NPC AI cu prompt stabil, apoi 2–3 personalități.
1. Vot HUMAN / AI numai de către oameni, fără a afișa cine votează.
1. Reveal-ul căștii: față umană versus cască goală; o reacție comică de bază.
1. Blackout + reshuffle anonim funcțional.
1. Scor, final de meci și buton de rejucare.
Se amână pentru versiuni viitoare: matchmaking public sofisticat, ranking complex, magazin cu economie completă, multe skinuri, răspunsuri vocale către adversari, multe hărți și sezon competitiv.

## 14. Decizii deschise (TBD)

- Câți oameni reali și câte NPC-uri AI sunt obligatorii într-un meci și în fiecare echipă?
- Când se face reshuffle-ul: după fiecare vot sau după două ture / o rundă?
- Cum aleg membrii echipei întrebarea și ce drept au NPC-urile în acea discuție?
- Ce anume este anonimizat față de adversari: nume, număr, chat, stil de scriere? Identitățile coechipierilor sunt cunoscute, iar voice chat-ul este privat pe echipă.
- Cum prevenim reidentificarea între runde (inclusiv prin informații dezvăluite în chat)?
- Extindem răspunsurile către adversari de la text la voce? Dacă da, cum păstrăm fairness și anonimitatea după reshuffle?
- Ce soluție de voice chat folosim, în ce faze este disponibil și participă vocal și NPC-urile?
- Care sunt punctajele, durata meciului, regula de egalitate și condiția de final?
- Votul se face individual, cu majoritate, și cum sunt tratate egalitățile / lipsa voturilor?
- Ce informații apar în UI înainte/după reveal și cât din istoric rămâne vizibil?
- Ce este disponibil din skinuri în timpul meciului și care este progresia economică?
- Ce soluție de networking / backend / găzduire și ce furnizor AI folosim?
## 15. Viziunea într-o propoziție

La bordul unei nave spațiale, două echipe de astronauți identici încearcă să-și dea seama cine este om și cine este AI, punând întrebări, votând și asistând la dezvăluiri comice, înainte ca luminile să se stingă și identitățile să fie amestecate din nou.

Document de bază pentru iterare. Următorul pas recomandat: wireframe-ul unei ture complete și un prototip Unity de 2–4 minute care include întrebare → răspuns → vot → reveal → blackout → reshuffle.

## Note pentru implementarea cu Codex

- Acest document descrie **ce** trebuie să facă jocul, nu mandatează tehnologia multiplayer sau furnizorul AI.
- Regulile confirmate au prioritate față de exemplele de MVP sau valori **TBD**.
- Înainte de modificări majore de gameplay, verificați `Docs/GAME_DESIGN.md` și actualizați deciziile deschise.
- Prioritatea inițială este un vertical slice: **întrebare → răspuns → vot → reveal → blackout → reshuffle**.
- Transmiteți clientului identitățile propriei echipe; nu divulgați identitățile ascunse ale adversarilor, voturile individuale sau cheile API. Izolați voice chat-ul pe echipe.
- Nota de design: reveal-ul temporar și reshuffle-ul trebuie testate împreună pentru a evita recunoașterea facilă a jucătorilor între runde.

## Istoric decizii

- 2026-11-05 — v0.2: voice chat privat în echipă confirmat; oamenii cunosc identitățile HUMAN/AI ale coechipierilor. Înlocuiește regula v0.1 care ascundea identitățile inclusiv în propria echipă. Identitățile adversarilor rămân ascunse până la reveal; răspunsurile către adversari rămân text pentru MVP.
- 2026-11-06 — v0.3: utilizatorul confirmă Space Buddy pentru întregul echipaj, bleu deschis versus roșu deschis vintage pe echipe, animații de șezut/reacții și reveal prin viziera articulată. Terminalele aparțin echipelor, sunt pe laturi opuse și sunt folosite direct în world-space, cu tranziții automate ale camerei.


### Expresivitate vizuală confirmată — 6 noiembrie 2026

Culorile echipelor sunt accentuate față de pastelurile inițiale. Personajele au reacții cosmetice nervos, mâinile sus și salut, cu simboluri în spațiul scenei. Idle-ul include priviri către alte personaje și saluturi rare, decalate per astronaut. Reacțiile sunt disponibile identic pentru HUMAN și AI; nu indică identitatea și nu afectează votul sau scorul. În demonstrația locală se probează din Prezentare echipaj; sincronizarea multiplayer rămâne de implementat.


Corecție vizuală confirmată: inimioara și pumnul în masă au fost retrase după verificarea în scenă. Inserția neagră originală din cap este eliminată din modelul derivat; AI păstrează numai interiorul concav al căștii.

## Ambient audio — prototip local

Direcție de prezentare: fundal instrumental spațial discret, fără voce, zumzet de
ventilație și semnale electronice pentru terminal, trimitere mesaj, confirmare vot,
reveal și blackout. Muzica scade în timpul reveal-ului. Semnalele nu codifică
identitatea HUMAN/AI. Compoziția și mixajul sunt variante de probă, ajustabile după audiție.

### Reveal AI cu monitor — decizie confirmată

Înlocuiește prezentarea anterioară a AI ca interior complet gol: în cască există un mic ecran cu ochi digitali și clipit discret. Nu există cap uman sau microfon interior. Ecranul apare numai când viziera este suficient deschisă la reveal. După verdict este vesel dacă adversarii au votat HUMAN și nervos dacă au votat AI. Nu schimbă punctajul sau regulile TBD.

Monitorul interior AI are formă sferică bombată, nu panou pătrat; ochii și gura
urmează suprafața sa. Aceasta este o ajustare vizuală confirmată, fără schimbări de reguli.

### Integrare online ShipPreview — 8 noiembrie 2026

Proba de dezvoltare folosește backendul separat prin WebSocket JSON v1.
Serverul decide fazele, selecția, identitățile, votul și scorul. Terminalele
și camera din ShipPreview reprezintă starea primită, cu mod offline separat.
Parametrii de test ai backendului, inclusiv pragul de cinci identificări corecte,
se citesc din snapshot și nu stabilesc regulile finale de echilibrare.

### Cameră online în timpul întrebării

În online, fiecare jucător rămâne la terminalul echipei pe care i-a atribuit-o
serverul pe durata întrebării, răspunsului și votului. Ecranul advers rămâne
neutru. Textul publicat în tură apare pe terminalul propriu, cu acțiuni
disponibile conform rolului primit. Camera se mută la respondent la reveal.

### Intrarea în joc și lobby

Meniul din navă oferă Play, Settings, Demo offline și Exit. Play caută o
cameră disponibilă și cere accept înainte de intrare. Lobby-ul prezintă
echipajul, countdown-ul serverului și un chat local demonstrativ. Setările
păstrează numele de test, volumele și limba mesajelor. Regiunea rămâne Auto
până când există servere regionale. Chatul comun și limba întregului UI
rămân de implementat.


### Regia unei ture

Cadrul de la masă include terminalul propriu și echipajul advers. Camera se
apropie discret pentru redactare și se ridică în așteptare. Monitorul advers
este retras în perspectiva locală pentru a păstra vizierele la vedere.
Locul activ este marcat vizual, iar echipajul privește spre personajul
selectat, cu aceleași semnale pentru HUMAN și AI. După trimiterea votului,
terminalul confirmă votul și păstrează dialogul pentru recitire. La reveal,
terminalul se estompează, viziera se deschide, apare verdictul și apoi scorul.

### Nickname și privire din scaun

Nickname-ul respondentului se afișează deasupra căștii după reveal, din
proiecția serverului. Jucătorul poate privi în jur din scaun cu click dreapta,
apoi camera revine la terminal. Scrierea și reveal-ul au prioritate asupra
privirii libere.

### Portret HUMAN original

Fața stilizată de la reveal este cea originală a modelului Space Buddy,
cu ochii, textura și căptușeala originală a căștii. Aceasta înlocuiește
portretul procedural folosit în primele probe.

### Scena meniului principal

În meniu, un astronaut Space Buddy dansează salsa pe masă, într-un cadru
dedicat al navei. Apăsarea Play trece la scena cu echipajul așezat și
terminalele de meci. Dansul delimitează meniul de jocul propriu-zis.

### Decor separat pentru meniul principal

Astronautul dansează pe o platformă într-o încăpere fără ferestre, sub
o lampă roșie de avarie. Lumina crește din întuneric și pulsează lent.
Aceasta înlocuiește dansul pe masa folosită în timpul meciului.

### Estetica de supraveghere a meniului

Scena dansului este prezentată ca imaginea gri a unei camere de
supraveghere vechi, cu granulație, linii fine și marcaj CAM 03.
Lumina neutră înlocuiește roșul de avarie din varianta anterioară.

### Intrarea prin meniul principal

Play stă jos, centrat, iar Settings și Exit sus în dreapta. Același buton
afișează starea căutării și permite anularea. O cameră disponibilă este
confirmată într-un dialog. Party prezintă local interfața de invitații,
pentru viitoarea integrare cu backendul.

Ghidul de bord din meniu prezintă regulile și comenzile utile. Party are
listă de membri, stări de invitație și chat de probă. Acestea sunt elemente
de prezentare locală înaintea integrării cu un serviciu de party.

Party este integrat în meniul principal. Cardurile, invitațiile și chatul
sunt vizibile în același panou.

### Creatorul de personaje

Meniul principal deschide vestiarul Personaj, cu previzualizare în cască
și salvare locală. Aspectul salvat apare la reveal-ul HUMAN în demo-ul
offline. Reveal-ul AI păstrează ecranul cu ochi digitali.

În multiplayer, numele public și aspectul se trimit prin SET_PROFILE
după autentificare. Serverul fixează profilul la startul meciului și
publică aspectul numai pentru respondentul HUMAN dezvăluit, alături de
nickname. Lista de participanți păstrează aliasurile în meci.

#### Vestiarul echipajului

Creatorul trece la Cute Mini și se deschide într-un compartiment separat
al navei. Astronautul stă în picioare, cu viziera ridicată. Panoul afișează numele de meci și opțiunile Față, Păr și Accesorii pe aceeași pagină, cu derulare când spațiul e insuficient. Jucătorul poate roti astronautul cu
mouse-ul și schimba încadrarea între corp întreg și față. Creatorul
oferă Păr lung, Codițe și Dreaduri pentru Feminin și Fără păr, Dreaduri și Scurt pentru Masculin. Frezele au o paletă de culori. Pălăria ascunde părul cât timp este purtată. Mai sunt disponibile trei perechi de ochelari, patru pălării, o mască și douăzeci de fețe pentru fiecare variantă masculină și feminină. Astronautul are un idle discret în picioare, cu respirație, balans ușor și priviri scurte. Înapoi abandonează schimbările, iar Salvează păstrează aspectul și numele trimis la următoarea conectare.

### Audio la reveal

După deschiderea vizierei, respondentul are o reacție de înfrângere la o ghicire corectă și una de victorie când păcălește echipa care votează. Pentru HUMAN alegem aleatoriu un clip din grupul masculin sau feminin, în funcție de capul avatarului dezvăluit. NPC-ul folosește sunetele AI. Interfața are semnale distincte pentru meci găsit, click în meniu, acțiuni la terminal și finalul reveal-ului.
În demo, «Prezentare echipaj» redă independent cele șase rezultate. Pentru HUMAN, expresia se poate alege înainte de probă sau se folosește automat un zâmbet la victorie și o față tristă la înfrângere. Proba nu schimbă profilul salvat. În meci, monitoarele de la masă se ascund pe durata reveal-ului pentru locul din mijloc. Stilul holografic al plăcuței continuă în meniuri, chat și fereastra de victorie. La reveal, suspansul precedă viziera, apoi apar plăcuța cu numele și reacția. Terminalul afișează verdictul după plăcuță, iar sunetul de confirmare marchează apariția scorului după reacție.

### Comunicare în lobby și între coechipieri

În lobby și countdown, oamenii conectați din aceeași cameră pot comunica
prin text și voce. Din startul meciului până la final, serverul livrează
mesaje și voce doar oamenilor conectați din echipa expeditorului. Vocea
este push-to-talk cu F și are mute local per persoană. La revenirea în
lobby, canalul redevine comun.

### Expresii dinamice și nume la reveal
Expresia este neutră în vestiar și nu se mai selectează de jucător. La reveal, fiecare respondent identificat de cel puțin un votant are reacție supărată; cel care îi păcălește pe toți are reacție fericită. Backendul trimite identified pentru fiecare rezultat. Cele trei plăcuțe holografice au text mărit și lățime limitată pe coloane.

### Interfață comună Wenrexa

Meniurile, setările, vestiarul, comunicarea, terminalele, votul și rezultatele
folosesc elementele holografice din pachetele Wenrexa furnizate în UI UX.
Acestea înlocuiesc fundalurile și butoanele generice ale prototipului. JOACĂ
rămâne central jos, Personaj și Prieteni lângă el. Setări și Ieșire stau discret în dreapta sus. Echipajul și chatul apar în stânga numai după alăturarea unui coechipier.
Ghidul How to play este permanent vizibil în meniul principal, fără buton de activare. Titlurile Rajdhani și textul lizibil păstrează o
ierarhie comună, iar hover-ul și selecția sunt vizibile. Votul rămâne ancorat la
astronautul corespunzător; confirmarea cere toate alegerile eligibile. Schimbarea
este vizuală și de organizare a interfeței, fără schimbarea regulilor de meci.
Detalii de integrare și probă: UI_WENREXA.md.

### Meniu editabil în Unity

Meniul principal, party/chatul de probă, ajutorul, setările și acceptarea meciului
sunt acum un Canvas cu prefab serializat în ShipPreview. Autorul poate muta și
redimensiona elementele în Scene, fără modificări de cod; aranjarea se salvează
în scenă sau în prefab. Codul actualizează numai datele și stările interfeței.
Față de etapa Wenrexa inițială, aceste ecrane nu mai sunt desenate prin IMGUI.
Vestiarul, lobby-ul și interfața din meci vor fi migrate separat. Instrucțiuni:
EDITABLE_MENU.md.

### Meniu aerisit — 24 noiembrie 2026
Astronautul dansează în centrul compoziției. Profilul cu nickname și portret mic stă sus în stânga. Prieteni deschide un panou la cerere; locurile goale și chatul nu ocupă meniul când jucătorul este singur. Ghidul rămâne permanent vizibil și afișează câte un sfat, cu săgeți. Căutarea arată timpul trecut și anulare la hover. Panourile mari au suprafețe întunecate și accente fine; butonul JOACĂ rămâne accentul principal. Demo offline este doar unealtă de test pentru Editor/development build. Invitațiile din meniu sunt încă simulate, fără integrare nouă cu backendul.


Câmpurile de text din meniul Canvas folosesc suprafețe simple, fără glow, text centrat vertical și padding constant. Acțiunile de lângă câmpuri sunt aliniate la aceeași înălțime și au hover discret.

Portretul de lângă nickname este acum o imagine statică a capului Cute Mini salvat, fără cască și fără filtrul CCTV. Astronautul din meniul principal poartă aceeași față și aceleași opțiuni de aspect, sub vizieră transparentă. Portretul și fața se actualizează la salvarea personajului. Vizierele din meci păstrează ascunderea identității până la reveal.

### Direcție vizuală albastră — 24 noiembrie 2026
Interfața folosește albastru ceriu, suprafețe bleumarin, forme rotunjite și font sans mai plin, potrivite cu fețele Cute Mini. Înlocuiește accentele mint și glow-ul puternic din etapa Wenrexa. Tema este comună meniurilor, setărilor, terminalelor și buletinelor holografice. Culorile echipelor și semantica victorie/înfrângere rămân distincte. Layoutul Canvas rămâne editabil în Unity.


### Prieteni și avatare Steam — 24 noiembrie 2026
Panoul Prieteni folosește imagini de profil Steam, independente de aspectul Cute Mini. Până la integrare, lista este locală cu cinci prieteni fictivi, avatare cu inițiale și status În joc/Online/Offline. Include căutare și invitație, acceptare demo și scoatere din party. Nu trimite invitații reale și nu pornește matchmaking de grup pe backend. Portretul personal de lângă nickname rămâne capul personajului salvat.


### Bule compacte de vot — 25 noiembrie 2026
Răspunsurile deasupra astronauților folosesc bule compacte cu înălțime adaptată textului și o linie subțire către personaj. Alegerile OM/AI rămân în bulă, în format mic; răspunsurile lungi au scroll intern. Confirmarea buletinului rămâne comună pentru toate țintele eligibile.


### Reacții simultane — 26 noiembrie 2026
După deschiderea vizierelor, animațiile și vocile reacțiilor tuturor respondenților pornesc simultan. Înlocuiește decalarea anterioară a vocilor. Reveal-ul așteaptă cea mai lungă reacție, nu suma duratelor; oamenii dezvăluiți anterior prin timeout își păstrează tratarea existentă.


### Timpul în monitor
Monitorul afișează timpul serverului pentru întrebare și răspuns printr-o bară albastră și secunde rămase. Alerta vizuală pulsează roșu în ultimele cinci secunde numai când jucătorul mai are acțiunea de trimis. Votul afișează progresul alegerilor; countdown-ul său necesită un termen definit de backend.


### Viziera ridicată transparentă
La reveal, sticla ridicată devine transparentă cu tentă albastră, înlocuind aspectul de capac alb opac. La închidere se restaurează materialul opac original pentru ascunderea identității. Mascota din meniu își păstrează sticla transparentă separată.


### Reacție la răspuns expirat
Omul penalizat pentru răspuns lipsă afișează expresie supărată și animație Angry, cu sunetul de reacție la pierdere, după deschiderea vizierelor. Penalizarea rămâne exclusiv calculată de server.


### Locație comună, aleasă aleatoriu — 15 decembrie 2026
Înlocuiește scena fixă a meciului. Serverul alege o locație din catalogul său la crearea fiecărui meci; toți jucătorii din aceeași cameră primesc aceeași locație, care rămâne neschimbată toate cele șase jumătăți. La meciul următor se alege din nou și se poate repeta. Clientul nu alege și nu înlocuiește locația.

Între countdown și prima întrebare există faza de încărcare. Ecranul arată câți jucători sunt gata, fără nume. Timerul întrebării pornește întreg după ultima confirmare. Locațiile pregătite în client sunt `ship_main`, `cabin_ward`, `crew_quarters`, `night_arcade` și `laboratory`; serverul decide care sunt active. După ieșirea din meci se revine în scena meniului. Meniul afișează toate camerele; prietenii aleg aceeași cameră ca să joace împreună.

TBD: ce se întâmplă dacă un jucător nu termină încărcarea. Momentan ceilalți așteaptă sau pot părăsi meciul.


### Interfață în română, engleză și rusă — 1 decembrie 2026
Toată interfața clientului folosește un catalog local RO/EN/RU: meniuri, profil, prieteni, lobby, terminale, vot, timere, reveal, scoruri, comunicare și notificări. Limba interfeței se alege separat de limba întrebărilor/răspunsurilor și se păstrează local. Textele jucătorilor și nickname-urile nu sunt localizate prin catalog. Traducerea lor rămâne funcția backendului. Scenele de demo au traduceri pentru datele de exemplu. Detalii: LOCALIZATION.md.


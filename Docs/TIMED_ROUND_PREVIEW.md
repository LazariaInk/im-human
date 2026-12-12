# Timer și vot deasupra astronauților — scenă de test

Deschide Assets/Scenes/TimedRoundPreview.unity și apasă Play, apoi Game.
Alternativ: I'm Human > Test timed holograms (Ctrl+Shift+F11), cu Play oprit
și scena curentă salvată. Dublu-click pe tabul Game îl maximizează.
Scena se deschide direct pe trei holograme interactive, deasupra astronauților.
Alege OM/AI pentru fiecare și confirmă un singur buletin complet.

## Scenarii

- 1 / butonul Răspuns + timer: editor și progres descrescător. Scrie și trimite
  devreme: editorul se blochează, dar răspunsurile rămân ascunse până la termen.
- 2 / Întrebare: lasă întrebarea goală până expiră. Simularea notifică −1
  pentru echipă și arată blackout-ul către o jumătate nouă.
- 3 / Om absent: așteaptă termenul. Se deschide viziera omului fără răspuns;
  nickname-ul și marcajul de expirare apar, iar votul are numai două ținte.
- 4 / SYNC: reface snapshot-ul de timp fără să repornească termenul.
- 5 / Reset: termen nou; răspunsurile și identitățile vechi sunt șterse.
- 6: anulare AI la final, fără respondenți de dezvăluit.
- 7 / Vot: revine direct la cele trei holograme, fără a aștepta cronometrul.

Când scrii la terminal, cifrele rămân text și nu schimbă scenariul; folosește
butoanele din colț. Preview Seconds din Inspector este 12 implicit pentru
probe rapide. Poți seta 30 înainte de Play. Aceasta este exclusiv configurația
simulării; clientul online nu fixează durata, ci citește termenul serverului.

## Ce este simulat

Scena încarcă decorul ShipPreview aditiv, oprește controllerul online și
folosește date de exemplu. Nu se conectează la backend și nu schimbă profilul.
Penalizările și tranzițiile din această scenă sunt fixture-uri locale pentru
prezentare. În meciul real, numai serverul stabilește fazele și scorurile.

## Integrarea online

- ShipPhaseClock: phaseDeadline minus serverTime, ancorat într-un ceas monoton.
  Nu folosește ora PC-ului. Snapshot-urile vechi nu prelungesc termenul.
- ShipSession: blochează trimiterea la zero; PHASE_EXPIRED/INVALID_PHASE cer
  SYNC și produc un mesaj scurt. RESUME/SYNC și resetul aplică termenul primit.
- ShipProtocol: phaseDeadline, lastHalf, earlyReveals, voteEligible,
  result.outcome, timedOut și timeoutPenalties.
- ShipBallotRules: mulțimea exactă de 1–3 ținte eligibile, fără duplicate.
- CrewResponseHolograms: răspuns și alegere OM/AI pe fiecare astronaut;
  confirmare unică după toate țintele eligibile. Textele lungi se derulează.
- CrewPhaseTimer: număr de secunde și bară holografică de timp, cu accent
  portocaliu în ultimele secunde și indicator de așteptare a serverului la zero.
- CrewGroupReveal/HelmetRevealView: reveal timpuriu numai din earlyReveals,
  nickname și explicația penalizării; păstrează fața deschisă până la blackout,
  fără a redeschide inutil la reveal-ul final.
- ShipOnlineController: notifică lastHalf o singură dată per turnId, remapează
  la tura nouă, publică răspunsurile numai în VOTE și acceptă final fără reveal.
- MatchHologram: afișează și timeoutPenalties primite, fără recalcularea scorului.
- ShipCommunication: se restrânge la vot și se mută jos, pentru a lăsa libere
  răspunsurile; se poate deschide manual în continuare.
- LocalTurnDemo: folosește aceleași holograme de vot. HowToPlayStudio și
  testele de buletin au fixture-uri actualizate cu eligibilitate explicită.

Decorul sursă, modelele, materialele, prefaburile și ProjectSettings nu au
fost schimbate. Sfera decorativă Hologram core este ascunsă doar la runtime
în cadrele de rând/vot/reveal și reapare la terminal/cadru general. Dependența
este cea creată de ShipPreviewBuilder, nu o parte a modelului astronautului.

## Verificări automate

Raport: AssetReview/timed-phase-verification.txt. Testul folosește codul real
ShipSession/ShipSocket și un backend Java real, izolat pe localhost:18092,
profil dev, provider AI/traducere fake, cu termene de 4 secunde prin argumente
CLI. Niciun fișier din backend nu este modificat; serverul de test este oprit
la final. Harness .NET 8, fără randare, cu substituenți pentru API-urile Unity.

Au trecut: întrebare expirată și −1 din server; răspuns trimis devreme ascuns
până la termen; RESUME în ANSWER păstrează countdown și ownAnswerSubmitted;
om fără răspuns în earlyReveals și buletin de două ținte; reset în ANSWER și
absența callback-urilor vechi. Probele locale verifică un termen de 17 secunde
în anul 2040, deci independent de ora PC-ului și de durata 30; SYNC, snapshot
vechi, reset, buletine de una/două ținte și FINISHED cu rezultat gol.

BallotJsonRegression verifică în Unity și buletinul redus la două ținte.
Pentru rulare: I'm Human > Tests > Ballot JSON regression.

Înainte de distribuirea unui executabil nou, verifică un meci real cu două
PC-uri la termenele serverului de producție: microfoane, chat, traduceri,
rezoluții/aspecte diferite, expirare în timp ce scrii și reconectare. Proba
AI_TIMEOUT din scenă este simulată; testele de rețea nu au provocat o eroare
reală de provider AI. Nu se retrimit automat texte sau voturi după reconectare.

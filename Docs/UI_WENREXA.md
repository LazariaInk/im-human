# Interfața Wenrexa — 22 noiembrie 2026

## Direcție și integrare

Interfața folosește grafica furnizată în `UI UX/1. Free Hologram Interface Wenrexa`
și `UI UX/2. More UI Hologram Interface Wenrexa`: panouri, butoane cu stări,
suprafețe pentru text, progres, slidere și pictograme. Au fost importate 36 PNG-uri
nemodificate în `Assets/Resources/UI/Wenrexa`, aproximativ 1,27 MB pe disc.
`AssetReview/wenrexa-integrity.json` compară fiecare fișier cu sursa prin SHA256.
Pachetele de poțiuni, vrăji și obiecte RPG nu sunt utilizate.

Stilul comun este definit în `Assets/Scripts/Presentation/CrewUiTheme.cs`:
fundal închis, contururi holografice turcoaz, Rajdhani pentru titluri și font
lizibil pentru text. Butoanele au hover, selecție și stare dezactivată. Tema
este folosită atât de meniurile IMGUI, cât și de terminalele Unity UI.
Resursele partajate nu sunt distruse de ferestrele care le folosesc.

Nu sunt necesare referințe de conectat în Inspector: Resources se încarcă automat.
Nu s-au schimbat scenele, prefabricatele, materialele existente sau ProjectSettings.
Camerele auxiliare pentru meniu/vestiar sunt create și curățate la runtime; ele
previn suprapunerea mesajului Editorului «No cameras rendering» peste feed.

## Ce s-a schimbat

- Meniu: JOACĂ central jos, navigație în dreapta sus, panou de echipaj în stânga,
  ghid pliabil, chat cu hint, căutare animată și anulare la hover.
- Setări: aceleași panouri și butoane, slidere cu grafică Wenrexa, selectoare cu
  indicator de deschidere, fonturi comune; Escape închide setările.
- Personaj: păstrează vestiarul și opțiunile existente, primește tema comună.
- Lobby, acceptarea meciului, comunicare și dialoguri: aceeași familie vizuală.
- Meci: terminale cu suprafețe și butoane reale din pachet, countdown cu progres,
  carduri de răspuns deasupra astronauților, alegeri OM/AI evidențiate, plăcuțe
  de reveal și tabelă finală. Verdele victoriei și roșul înfrângerii rămân distincte.

Party-ul din meniul principal este în continuare o simulare, indicată explicit.
Chatul și vocea din camerele online păstrează transportul existent. Tema nu schimbă
protocolul, eligibilitatea la vot, termenele, scorul, profilul sau reconectarea.

## Fișiere

Noi: `CrewUiTheme.cs`, `Assets/Editor/WenrexaReviewTools.cs`, folderul Resources/UI
și metadatele aferente.

Adaptate în `Assets/Scripts/Online`: `ShipFrontMenu.cs`, `ShipOnlineController.cs`,
`ShipCommunication.cs`, `MatchHologram.cs`.

Adaptate în `Assets/Scripts/Presentation`: `CrewResponseHolograms.cs`,
`CrewPhaseTimer.cs`, `CrewTerminalView.cs`, `CrewBallotView.cs`, `HelmetRevealView.cs`,
`ShipSecurityFeed.cs`, `ShipWardrobeFeed.cs`, `ShipMenuDance.cs`, `LocalTurnDemo.cs`,
`TimedRoundPreview.cs`, `HowToPlayStudio.cs`, `ShipAudioDirector.cs`,
`ShipPreviewController.cs`.

## Previzualizare fără server

Oprește Play Mode înainte să deschizi altă previzualizare, apoi folosește meniul
**I'm Human → UI**:

- **Preview main menu** — Ctrl+Shift+F8. Deschide ShipPreview și pornește jocul.
- **Preview voting holograms** — Ctrl+Shift+F9. Deschide TimedRoundPreview;
  alege OM/AI pe fiecare card, apoi confirmă. Butoanele din stânga jos oferă
  răspuns cu timer, om absent și revenire la vot.
- **Preview results and terminals** — Ctrl+Shift+F7. Deschide WebHowToPlay.
  **F6** afișează tabela finală de probă. Tastele 1–5 existente selectează pașii
  când Game View primește input de la tastatură.
- **Capture current view** — F10. Salvează Game View la 2× în
  `Screenshots/UI-Wenrexa`. Capturile sunt din joc, nu randări conceptuale.

## Verificare

Compilarea surselor pentru Editor și Player a trecut cu referințele Unity 6000.6.7f1.
Testul Unity `I'm Human → Tests → Ballot JSON regression` a fost rerulat;
raportul este `AssetReview/ballot-json-regression.txt`.

În Play Mode au fost inspectate meniul, setările audio/profil, deschiderea listei
limbilor, vestiarul, terminalul, votul 1/3 → 2/3 → 3/3, confirmarea, reveal-ul
simultan și tabela finală. Testele de rețea din raportul anterior nu sunt o probă
nouă pentru această temă. Mai sunt necesare o probă multiplayer pe două PC-uri,
verificarea rezoluțiilor/extremelor de aspect și un build distribuit actualizat.

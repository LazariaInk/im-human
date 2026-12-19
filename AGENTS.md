# Instrucțiuni pentru Codex — I'm Human

## Context
Proiect Unity 3D multiplayer de social deduction. Citește `Docs/GAME_DESIGN.md` înainte de implementarea mecanicilor de joc.

## Reguli de lucru
- Respectă ideile confirmate: două echipe, identități HUMAN/AI cunoscute în propria echipă și ascunse adversarilor până la reveal, voice chat privat între oamenii din aceeași echipă, votare exclusiv umană, fără eliminare permanentă, reveal prin deschiderea căștii și blackout cu reshuffle.
- Nu presupune că valorile marcate **TBD** sunt finale. Propune variante și cere o decizie când alegerea afectează designul.
- Nu modifica scene, prefaburi, materiale, asseturi sau ProjectSettings fără să verifici dependențele și să explici schimbările.
- Nu combina logică UI, logică de networking, orchestration AI și calcul de scor într-un singur script.
- Menține serverul ca autoritate pentru identități secrete, fazele meciului, voturi și scor; clientul primește identitățile propriei echipe, dar nu identitățile ascunse ale adversarilor sau voturile individuale. Voice chat-ul trebuie izolat pe echipe.
- Nu plasa chei API, system prompts sau secrete în Unity client sau în repository.
- Pentru fiecare funcționalitate: prezintă fișierele schimbate, instrucțiuni de integrare în Unity și pași de testare.
- Evită implementarea sistemelor viitoare (shop, matchmaking public, ranked complex) înaintea vertical slice-ului.

## MVP prioritar
`lobby → echipe → întrebare → selecție aleatorie → răspuns → vot → reveal → punctaj → blackout/reshuffle → rundă nouă → final`.

## Regula de documentare
Când o decizie de design este confirmată, actualizează `Docs/GAME_DESIGN.md` și explică orice schimbare față de versiunea anterioară.

## Jurnal de schimbări (Codex și Claude)
Regulile din acest fișier sunt valabile pentru orice asistent AI care lucrează în proiect.

- După **fiecare** schimbare, adaugă o intrare în `Docs/CHANGELOG.md`, cea mai nouă sus, după șablonul de acolo, cu autorul real (`Codex` / `Claude` / `Manual`).
- Scrie la „Verificat” numai ce ai rulat efectiv; restul trece la „De verificat”.
- Detaliile tehnice rămân în `Docs/DEVELOPMENT.md`, iar regulile de joc în `Docs/GAME_DESIGN.md`. Jurnalul rezumă și trimite la ele.
- Înainte de lucru, citește ultimele intrări și verifică `git status`, ca să nu suprascrii munca celuilalt asistent.

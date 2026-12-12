# Proba Windows cu doi jucători

Din Unity, oprește Play Mode și folosește **I'm Human → Build Windows playtest**.
WindowsPlaytestBuild.cs exportă ShipPreview în Builds/WindowsPlaytest, cu
BuildPipeline.BuildPlayer pentru Windows x64. Raportul este build-status.txt.
Arhivează folderul cu executabilul și toate fișierele auxiliare. Jocul pornește
din executabilul extras. Unity Editor nu este necesar pe calculatorul invitatului.

## Server pentru probă locală

Serverul dedicat de test rulează pe aceeași rețea cu cele două calculatoare.
Pentru adresa IP a gazdei, folosește IPv4-ul plăcii din rețeaua comună.

```powershell
java -jar target/im-human-server-0.1.0-SNAPSHOT-exec.jar --spring.profiles.active=dev --server.address=192.168.0.102 --server.port=8083 --ai.provider=fake --translation.provider=fake --spring.config.import=
```

În fiecare joc, în Settings → Conexiune, pune ws://192.168.0.102:8083/ws.
Alegeți nickname-uri diferite, apăsați Play și acceptați camera 000001.
Party este încă o simulare locală. Intrați individual în aceeași cameră.
Portul 8083 separă proba de backendul OpenAI deja folosit pe 8081.
Pentru rețele diferite, aveți nevoie de o adresă comună accesibilă ambilor.

## Ce urmărim în primele ture

- Cât durează de la deschiderea jocului până la o acțiune în meci.
- Dacă fiecare înțelege când îi vine rândul fără explicații din afară.
- Dacă terminalul este lizibil și dacă acțiunile se confirmă clar.
- Dacă verdictul și scorul coincid. Comparați o tură cu respondent uman
  și una cu NPC, apoi opriți proba sau continuați până la final.

## Rezultatul exportului

Build Windows x64 a trecut cu 0 erori și 0 avertismente. Prima pornire a
identificat shaderul Unlit eliminat din player. ShipRuntimeMaterials încarcă
șablonul ShipUnlitRuntime.mat din Resources pentru indicator, emote-uri și
monitorul AI. După corecție, executabilul a deschis ShipPreview, a încărcat
toți cei șase astronauți și nu a raportat excepții la pornire.
Arhiva este Builds/Im-Human-Windows-Playtest.zip. Meciul între cele două
calculatoare rămâne proba propriu-zisă.

## Export 29 noiembrie 2026
Build Windows x64: Builds/Im-Human-Windows-2026-11-29-013641. Arhivă: Im-Human-Windows-2026-11-29-013641.zip (244347675 bytes). Raport: 0 erori, 1 avertisment API obsolete în HowToPlayStudio. Test de pornire headless: cei șase Space Buddy s-au încărcat; mediul restricționat a raportat PlayerPrefsException la salvarea preferințelor, deci salvarea trebuie verificată la pornirea normală pe PC. Nu s-a testat un meci online sau randarea în executabil. Nu a fost publicat pe Steam sau încărcat pe un serviciu extern. WindowsPlaytestBuild exportă acum în folder cu timestamp, păstrând buildurile anterioare.


## Build cu recuperarea camerei — 29 noiembrie 2026
Builds/Im-Human-Windows-2026-11-29-184634: build Windows x64 reușit, 0 erori și 1 avertisment. Include recuperarea membership-ului din ROOM_STATE autentificat și protecția după LEAVE_ROOM. Arhiva cu același nume este destinată ambelor PC-uri. Testul cu doi clienți pentru lobby după primul meci rămâne de executat; nu este declarat rezolvat printr-o reproducere reală.


## Build 1 decembrie 2026 — recuperare meci activ
Builds/Im-Human-Windows-2026-12-01-030959: export Windows x64 reușit, 0 erori, 1 avertisment. Include adoptarea proiecției active match/selfId după reautentificare. Toate cele cinci verificări MembershipRegression au trecut în Unity; raport AssetReview/membership-regression.txt. Necesită test real pe două PC-uri după ieșirea din ANSWER și redeschiderea clientului. Arhiva ZIP este lângă folderul buildului.


# Localizarea interfeței — RO / EN / RU

## Folosire
În Play Mode: **Setări → Joc → Limba interfeței**. Selectează Română, English sau Русский. Schimbarea este imediată și salvată local în `ShipMenu.UiLanguage`. Nu necesită server sau servicii AI.

Selectorul existent **Limba întrebărilor și răspunsurilor** rămâne separat și folosește `SET_LANGUAGE`. Localizarea UI nu traduce și nu rescrie nickname-uri, chat, întrebări sau răspunsuri reale. Datele de exemplu din scenele de preview au propriile traduceri. Aliasurile Crew și denumirile furnizate de server rămân date originale.

## Arhitectură și fișiere
- `Assets/Resources/Localization/ui.json`: catalogul de 408 intrări RO/EN/RU. `ro` este sursa implicită; `key` este opțional pentru coduri de eroare stabile. Se editează acest JSON pentru corecturi.
- `Assets/Scripts/Localization/UiLocale.cs`: alegerea și salvarea limbii, căutare exactă, formatarea șabloanelor și mesaje de eroare. Nu efectuează înlocuiri în textul jucătorilor.
- `Assets/Scripts/Localization/MenuLocaleView.cs`: etichetele Canvas și selectorul de limbă. Exclude câmpurile de input, nickname-urile, avatarurile și istoricul chatului. Folosește același stil albastru și fontul existent, verificat pentru chirilică.
- `ShipMenuCanvasView.cs`, `MenuFriendsPreview.cs`: actualizarea imediată a meniului, sfaturilor și stărilor prietenilor.
- `ShipFrontMenu.cs`, `ShipOnlineController.cs`, `ShipCommunication.cs`, `ShipVoice.cs`, `ShipSession.cs`, `MatchHologram.cs`: textele din lobby, profil, comunicare, conexiune, faze, erori și rezultate. Valorile de protocol sunt păstrate.
- `CrewTerminalView.cs`, `CrewBallotView.cs`, `CrewResponseHolograms.cs`, `CrewPhaseTimer.cs`, `CrewGroupReveal.cs`, `HelmetRevealView.cs`, `ShipAudioDirector.cs`: terminal, vot, timer, reveal și audio.
- `LocalTurnDemo.cs`, `TimedRoundPreview.cs`, `HowToPlayStudio.cs`, `ShipPreviewController.cs`: instrucțiuni și date de probă localizate.
- `Assets/Editor/WenrexaReviewTools.cs`: apel tipizat pentru rezultatul din preview; evită coliziunea cu metoda Show a hologramelor.
- `Assets/Scripts/Online/Development/LocalizationRegression.cs`: verificări pentru catalog, meniuri, input, chirilică și protocolul voturilor.

Scenele, prefaburile, materialele 3D și ProjectSettings nu sunt rescrise pentru localizare. Selectorul nou este construit în pagina Joc din aceeași structură de controale Canvas. Nu s-au adăugat pachete sau dependențe externe. Backupul surselor de dinaintea migrării este în `AssetReview/LocalizationBackup`.

## Convenții pentru texte noi
Folosește `UiLocale.T("Sursa română")` numai la texte de interfață, iar `UiLocale.F("Scor: {0}", points)` pentru valori dinamice. Toate variantele trebuie să păstreze aceiași parametri și aceleași formate numerice. Nu localiza ID-uri, comparații de stare, valorile HUMAN/AI trimise în rețea sau datele jucătorilor.

Listele statice de freze/culori și sfaturi păstrează sursele; se traduc la afișare, nu o singură dată la inițializarea clasei. Denumirile native ale limbilor se păstrează pentru recunoaștere.

## Verificări executate
- Compilare Player și import/compilare în Unity: trecute.
- `LocalizationRegression`: traduceri complete și parametri potriviți; schimbare RO/EN/RU; input cu numele „Înapoi” rămâne intact; formatul buletinului; glyph-uri chirilice; valorile HUMAN/AI neschimbate.
- Regresia existentă `BallotJsonRegression`: trecută.
- Play Mode: meniuri și setări în engleză/rusă, editor de personaj și prieteni în rusă; trei alegeri și confirmare plus reveal în rusă; terminal și tabela finală în engleză.
- Rapoarte: `AssetReview/localization-regression.txt` și `AssetReview/ballot-json-regression.txt`.

De verificat într-un build nou: un meci online cu limbi UI diferite pe cele două PC-uri, mesaje de reconectare/timeout în toate limbile și rezoluții/aspecte diferite. Nici backendul, nici traducerea automată a conversațiilor nu au fost modificate. Buildurile anterioare nu conțin această localizare.

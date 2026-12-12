# Meniu principal — 24 noiembrie 2026

Meniul are o acțiune principală clară și lasă loc astronautului. JOACĂ este jos
în centru; Personaj și Prieteni sunt lângă el. Setări și Ieșire sunt sus în
dreapta. Profilul afișează nickname-ul și un portret static al capului Cute Mini salvat,
fără cască și fără filtrul CCTV. Camera portretului este oprită după captură; imaginea se reface numai la schimbarea profilului. Încadrarea dansatorului este centrată.

Prieteni deschide un panou de invitații de probă, marcat ca simulare. Lista și
chatul de echipă apar în meniu numai după acceptarea unui coechipier. Închiderea
panoului nu pierde invitațiile. Scoaterea ultimului coechipier ascunde chatul.
Acesta este party-ul local de test; chatul și vocea din meci păstrează backendul.

Ghidul permanent afișează un singur sfat și un contor; săgețile schimbă sfatul.
Căutarea arată timpul trecut, progres animat și anulare la hover. Indicatorul
«CLIENT PREGĂTIT» se referă la client, nu pretinde o conexiune activă la server.
Demo offline apare numai în Editor sau development build.

Panourile mari folosesc fundaluri calme și linii subțiri. Butoanele păstrează
grafica Wenrexa, cu luminozitate redusă pentru acțiunile secundare. Nu s-au editat
PNG-urile originale. Setările și interfața din meci păstrează tema și funcțiile
existente.

## Editare în Unity

Totul rămâne salvat în `Assets/Resources/UI/MainMenuCanvas.prefab`, cu instanță
în `Assets/Scenes/ShipPreview.unity`. Oprește Play și folosește **I'm Human → UI →
Edit main menu layout**. În Home găsești:

- `Play - move or resize me`, `Character`, `Friends - open drawer`: acțiunile de jos;
- `Your profile`: nickname și portret static; Rect Transform ajustează poziția și dimensiunea;
- `Navigation`: Setări și Ieșire;
- `Tips - always visible`: ghidul și săgețile;
- `Friends drawer - local preview`: panoul de invitații, dezactivat implicit;
- `Party - visible with teammates`: echipaj/chat, dezactivat implicit;
- `Search status`, `Build version`, `Client status`: indicatoarele discrete.

Pentru a aranja un panou ascuns, activează-l temporar din Inspector. T permite
mutare/redimensionare; Ctrl+S salvează scena. Runtime-ul schimbă vizibilitatea și
textele, fără să rescrie pozițiile. Pentru toate scenele, aplică schimbările în
prefab. Instrucțiuni generale: EDITABLE_MENU.md.

Migrarea este un pas de autorare, nu rulează la fiecare pornire. Comanda
**Apply calmer home layout** poate readuce layoutul Home la această bază; nu o
folosi pentru salvarea ajustărilor manuale. Copiile anterioare sunt în
`AssetReview/MenuBackup`.

## Fișiere

- `ShipMenuCanvasView.cs`: sfaturi, panoul de prieteni, chat condiționat, timer de
  căutare și reîmprospătarea textelor după inițializarea fonturilor.
- `ShipMenuHomeLayout.cs` (Editor): autorarea layoutului și migrarea prefab-ului.
- `ShipMenuCanvasBuilder.cs` (Editor): folosește noul layout și la instalări noi.
- `ShipOnlineController.cs`: păstrează comenzile existente; Escape închide întâi
  panoul de prieteni și activează încadrarea centrală în meniu.
- `ShipMenuDance.cs`: încadrare centrală pentru noul meniu; capturile foto își
  păstrează camerele existente.
- `MainMenuCanvas.prefab`, `ShipPreview.unity`: aranjarea serializată.

## Probă

Au trecut compilările Editor și Player. În Play Mode s-au verificat meniul fără
chat când ești singur, deschiderea Prieteni, introducerea nickname-ului, invitația,
acceptarea de probă, apariția coechipierului și a chatului și schimbarea sfaturilor.
Un meci real cu doi clienți și un build distribuit nu au fost refăcute pentru
această schimbare vizuală.

Câmpurile de text au fost simplificate: fundal plat, fără textura luminoasă, înălțime 48, text 18 și padding orizontal 12. Invitația și chatul au butoane plate de aceeași înălțime. Autorare: ShipMenuInputLayout.cs; comanda Apply minimal input style aplică doar aceste controale, fără să refacă restul layoutului.

Actualizare profil: personajul dansator folosește fața salvată sub vizieră transparentă; portretul de lângă nume este static, fără cască, cu accesoriile alese. Ambele se actualizează după Salvează personajul. Detalii și probe: DEVELOPMENT.md, secțiunea Fața salvată în meniu.

Tema actuală este Blue Cartoon: câmpurile păstrează dimensiunile și paddingul descrise mai sus, cu fundal albastru închis și contur discret la focus. Butoanele au colțuri rotunjite și umbră fină. Apply minimal input style reaplică automat și această temă. Pentru reaplicarea generală: I'm Human > UI > Apply blue cartoon theme, în afara Play Mode. Nu resetează pozițiile sau dimensiunile RectTransform.


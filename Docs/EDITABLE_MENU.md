# Aranjarea meniului în Unity

Meniul principal, party/chatul de probă, ajutorul, setările și fereastra de
acceptare a meciului sunt acum obiecte Canvas salvate în prefab. Vestiarul,
lobby-ul online și interfața din meci păstrează implementarea anterioară.

## Pași pentru editare

1. Oprește Play Mode (butonul de sus să nu fie albastru).
2. Deschide scena `Assets/Scenes/ShipPreview.unity`.
3. Din bara de sus: **I'm Human → UI → Edit main menu layout**.
   Pentru setări: **Edit settings layout**. Comanda deschide Scene în 2D,
   selectează panoul și îl încadrează. Dacă Game ocupă toată fereastra,
   Shift+Space revine la panourile obișnuite.
4. În Hierarchy deschide **MainMenuCanvas → Home - arrange these panels**.
   Alege obiectul pe care vrei să-l aranjezi:
   - `Play - move or resize me`: butonul JOACĂ;
   - `Navigation`: grupul Setări / Personaj / Ieșire / Ajutor;
   - `Crew and party chat`: panoul de echipaj;
   - `Brand`: titlul și mesajul de bun venit;
   - `Search status`: mesajul de conectare/căutare.
5. Apasă **T** pentru Rect Tool. Trage obiectul pentru mutare și marginile
   dreptunghiului pentru redimensionare. **F** în Scene încadrează selecția.
6. În Inspector, **Rect Transform** oferă **Pos X / Pos Y**, **Width / Height**.
   Modifică-le pentru ajustări precise. Pentru interfața 2D folosește aceste
   dimensiuni; păstrează Scale la 1. La obiectele întinse prin anchors vei vedea
   Left/Right/Top/Bottom în locul unora dintre câmpuri.
7. Pentru mărimea textului selectează copilul **Label**, apoi **Text → Font Size**.
   Pentru culoare: **Text → Color** sau **Image → Color**. Copiii Label ai
   butoanelor se întind împreună cu butonul.
8. **Ctrl+S** salvează aranjarea în scenă. Apoi Play pentru probă. Nu este
   necesar să-mi trimiți valorile ca să le fixez în cod.

Pentru setări: `MainMenuCanvas → Settings overlay → Settings panel - edit size here`.
Paginile Audio/Profile/Connection sunt copii ai acestui panou. Activează pagina
pe care o editezi din bifa de lângă numele obiectului în Inspector.
Fereastra meciului găsit este `MainMenuCanvas → Match found`, dezactivată implicit;
activeaz-o temporar pentru aranjare. Stările sunt corectate automat la Play.

## Scenă sau prefab

Scena conține o instanță a `Assets/Resources/UI/MainMenuCanvas.prefab`.
Ctrl+S păstrează modificările în această scenă. Pentru același layout în toate
locurile care încarcă prefab-ul, selectează MainMenuCanvas și folosește
**Overrides → Apply All**, sau deschide prefab-ul direct din Project și editează-l.
Nu aplica All dacă ai și alte overrides pe care nu dorești să le incluzi.

Codul actualizează texte dinamice, progres, volume și stări active/interactable;
nu rescrie pozițiile, dimensiunile sau fonturile. Nu șterge componentele Button,
InputField, Slider, Dropdown, Canvas ori referințele componentei ShipMenuCanvasView.
Nu există Layout Group pe panourile principale care să-ți anuleze mutările.

## Implementare și verificare

- `Assets/Scripts/Presentation/ShipMenuCanvasView.cs`: vedere și interacțiuni UI,
  inclusiv party simulat. Nu gestionează WebSocket sau scoruri.
- `Assets/Scripts/Online/ShipOnlineController.cs`: leagă comenzile și setările la
  sesiunea existentă. Păstrează autentificarea și profilul.
- `Assets/Editor/ShipMenuCanvasBuilder.cs`: autorare inițială și comenzi de editare.
  Instalarea nu regenerează un prefab existent peste aranjările utilizatorului.
- `Assets/Resources/UI/MainMenuCanvas.prefab` și `Assets/UI/Sprites/*.asset`:
  layout și 13 sprite-uri serializate, legate la PNG-urile Wenrexa existente.
- `Assets/Scenes/ShipPreview.unity`: instanța prefab-ului, salvată de Unity.
- `ShipSecurityFeed.cs`, `ShipMenuDance.cs`, `SecurityFeed.shader`: imaginea
  camerei ajunge într-un RawImage Canvas, cu conversia de culoare potrivită.

Compilările Editor și Player au trecut. În Unity Play Mode au fost verificate
Play → căutare cu progres → anulare, deschiderea setărilor, volumele încărcate,
taburile Audio/Joc, dropdown-ul limbilor și Salvează și revino. Console fără erori
la ultima probă. Scena și prefab-ul sunt salvate pe disc. Nu s-a produs un build
nou și nu s-a verificat un meci multiplayer complet în această etapă.

Proba recomandată după o aranjare: mută JOACĂ în afara Play Mode, Ctrl+S,
pornește/oprește jocul și confirmă că poziția rămâne. Verifică apoi și la 16:9,
într-o fereastră mai mică și cu setările deschise.

Textele decorative (inclusiv Brand/Welcome) pot fi șterse fără să oprească meniul sau imaginea camerei. Nu șterge controalele funcționale ori componentele enumerate mai sus.

How to play este acum permanent vizibil în meniul principal. Butonul de activare/dezactivare este ascuns. Poți muta și redimensiona panoul How to play din Navigation; codul îi păstrează aranjarea.

Layoutul Home actualizat din 24 noiembrie este descris în MAIN_MENU_LAYOUT.md. Ghidul se numește acum Tips - always visible și este copil direct al Home; panoul de invitații Friends drawer - local preview se deschide din PRIETENI. Chatul de party apare numai cu coechipieri.

# Kit facial Cute Mini (original)

Fețe noi, desenate de la zero, pentru capul Cute Mini. Asseturile cumpărate (`Assets/Resources/CuteMini`) nu sunt modificate.
**În joc, kitul este folosit doar în demo**, la reveal (vezi `Docs/DEVELOPMENT.md`). Online rămân fețele originale.

## Ce conține
| Fișier | Rol |
|---|---|
| `CuteMini_FaceKit.blend` | **sursa kitului**; se editează aici și se exportă cu butonul din Blender |
| `Tools/cute-face-kit-export.py` | exportul (inclus și în `.blend` ca `export_to_unity.py`) |
| `Tools/build-cute-face-kit.py` | generatorul inițial; nu mai suprascrie `.blend`-ul fără `--force` |
| `CuteMini_FaceKit.blend` | fișier editabil: colecții Eyes, Lids, Brows, Mouths, Lips, Effects, Preview; textură împachetată |
| `contact-sheet-emotions.png`, `contact-sheet-options.png` | randări Blender: 14 emoții × 2 mostre, toate opțiunile |
| `unity-helmet-*.png`, `unity-bare-emotions.png` | capturi din Unity, în cască, din unghiul jocului, din lateral și de sus |
| `Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit/CuteFaceKit.fbx` | exportul (164 piese, pivot comun) |
| `.../CuteFaceKit/catalog.json` | id-uri stabile: forme, culori, sprâncene, guri, emoții, efecte, preseturi |
| `.../CuteFaceKit/Materials/FK_*.mat` | materiale URP create de meniu (Lit; Unlit pentru reflexe și scântei) |
| `Assets/Scripts/Presentation/Faces/` | `CuteFaceCatalog`, `CuteFaceKit`, `CuteFaceEmotePlayer`, `CuteFaceKitPreview` |
| `Assets/Editor/CuteFaceKitTools.cs` | meniuri și captura automată |
| `Assets/Scenes/Dev/CuteFaceKitPreview.unity` | scena de previzualizare (nu este în Build Settings) |

## Cum funcționează
- Capul are o zonă frontală aproape sferică (centru `0, 0.874, -0.0673`, rază 0.315, abatere ±4 mm). Toate piesele sunt desenate pe această sferă, în straturi la înălțimi fixe, și au **același pivot** în centrul ei.
- **Aspectul permanent** (forma și culoarea ochilor, genele, sprâncenele, buzele, mărimea gurii) se alege din piese. **Emoția** este temporară: rotește piesele în jurul pivotului (sprâncene ridicate, înclinate, privire), schimbă starea ochilor (deschiși, ^^, > <, șoc) și gura. Orice aspect merge cu orice emoție.
- Pleoapele stau doar în conturul ochiului și se închid prin blend shapes (`Close`, `TiltOuter`, `TiltInner`). Unity le transformă la runtime în `SkinnedMeshRenderer` și folosesc materialul pielii capului.
- Gura nu se scalează: mărimea (`small`, `regular`, `comic`) schimbă scara gurii întregi, cu dinți cu tot, iar buzele sunt contururi separate (`thin`, `medium`, `full`).
- Fețele originale au topologii diferite pe expresie. De aceea nu s-au generat blend shapes între ele: kitul le înlocuiește complet.

## Opțiuni (id-uri din catalog)
- Formă ochi: `round`, `oval`, `sleepy`. Iris: `blue`, `green`, `brown`, `amber`, `gray`, `violet`. Gene: `none`, `soft`, `bold`.
- Sprâncene: `thin`, `thick`, `arched`, `straight`, `short`, `fluffy`, `quirky` (asimetric), `bold` (foarte expresiv). Culoare: `hair` (părul, mai închis), `black`, `dark_brown`, `brown`, `blond`, `ginger`, `gray`.
- Buze: `none`, `thin`, `medium`, `full`; culoare `natural`, `rose`, `red`, `berry`, `coral`. Gură: `small`, `regular`, `comic`. Buzele apar doar pe gurile obișnuite (`LIP_MOUTHS` în generator), nu pe cele comice.
- Emoții: `neutral`, `happy`, `laugh`, `surprised`, `shocked`, `confused`, `suspicious`, `comic_angry`, `sad`, `crying`, `embarrassed`, `smug`, `panicked`, `disappointed`; pentru reveal: `relieved`, `evil_happy`, `wink`, `busted_angry`, `busted_gloom`.
- Efecte opționale: `sweat`, `anger_mark`, `shock_lines`, `tears`, `blush`, `sparkles`, `shade`, `burst`, `gloom`, `wink_star`.

## Cum editezi în Blender (fișierul `.blend` este sursa)
1. Deschide `CuteMini_FaceKit.blend` în Blender.
2. **O dată pe sesiune:** tab-ul **Scripting**, alege textul `export_to_unity.py` și apasă **Run Script** (▶). În 3D View apare tab-ul **Cute Face Kit** în bara laterală (tasta **N**).
   - Dacă Blender întreabă de „Auto Run Python Scripts” și accepți, butonul apare singur la deschidere.
3. Modifică ce vrei:
   - **Forma unei piese:** o selectezi în Outliner (colecțiile Eyes, Lids, Brows, Mouths, Lips, Effects), apoi **Tab** pentru Edit Mode; muți, scalezi sau ștergi puncte.
   - **Poziția sau mărimea unei piese întregi** (picătura, semnul de nervi): în Object Mode, cu G / S / R. La export, mutarea e „coaptă” în mesh, iar originea revine singură pe pivot.
   - **Culorile:** materialele `FK_*`, câmpul Base Color; pentru `FK_Shade` și Alpha.
   - **Valorile emoțiilor** (cât se ridică sprâncenele, cât se închid ochii, ce efecte și ce gură are fiecare emoție), listele de culori și preseturile: textul `catalog_settings.json`, tot în tab-ul Scripting.
   - Capetele din colecția **90 Preview** folosesc aceleași mesh-uri, deci vezi imediat schimbarea. Pleoapele și culorile din preview nu se actualizează.
4. Apasă **Cute Face Kit → Export to Unity**. Butonul scrie FBX-ul și `catalog.json` în proiectul Unity și salvează `.blend`-ul.
5. În Unity: comută în fereastră (reimportă singur), apoi **I'm Human → Fețe → Refă materialele și scena kitului** dacă ai schimbat culori.

**Nu schimba:** numele pieselor (Unity le caută după nume), colecțiile și proprietățile Custom Properties ale pieselor. La pleoape (`Lid_*`), dacă le schimbi forma, schimbă la fel și formele `Close`, `TiltOuter` și `TiltInner` din Shape Keys.

Piese noi: duplică o piesă existentă (Shift+D) și redenumește-o după același model. O piesă nouă de efect apare cu efectul scris în proprietatea `effect`.

`Tools/build-cute-face-kit.py` refuză să suprascrie `.blend`-ul. Cu `-- --force` îl reface de la zero, dar pierzi retușurile manuale.

## În Unity
1. `I'm Human > Fețe > Refă materialele și scena kitului`: setează importul FBX (cu blend shapes, fără materiale), creează `FK_*.mat` și scena de previzualizare.
2. `I'm Human > Fețe > Previzualizare kit facial`: deschide scena. În Play Mode, panoul din stânga schimbă opțiunile și emoțiile; `Tab` schimbă mostra, `H` ascunde panoul, butoanele de cadru arată unghiul jocului.
3. Captura automată (batch): `Unity.exe -batchmode -projectPath . -executeMethod ImHuman.EditorTools.CuteFaceKitTools.Capture` scrie PNG-urile `unity-*` de aici.

## Integrare ulterioară (nefăcută)
```csharp
var kit = CuteFaceKit.ReplaceMiniFace(portraitRoot, look);   // după CuteMiniPortrait.Create
kit.GetComponent<CuteFaceEmotePlayer>().Play("laugh", 1.4f, effects: true);
```
`look` vine din `catalog.FindPreset(...)` sau, ulterior, din profil. Câmpurile de profil propuse sunt în `Docs/DEVELOPMENT.md`; backendul nu a fost schimbat.

## Limitări cunoscute
- Portretul a fost ridicat în cască (`CuteMiniPortrait.HelmetOffset`), ca gura să se vadă la reveal.
- L este +X în spațiul capului; nu s-a confirmat că este stânga personajului.
- Semnul de furie este parțial sub păr la unele coafuri.

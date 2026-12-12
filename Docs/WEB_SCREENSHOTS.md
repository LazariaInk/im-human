# Cadre pentru pagina web

Scene separate, fără meniuri, texte sau conexiune la backend:

- Assets/Scenes/WebPhoto_BlueStage.unity — cadru larg, lumină rece și contur albastru.
- Assets/Scenes/WebPhoto_RedEmergency.unity — lumină roșie de avarie, contur rece.
- Assets/Scenes/WebPhoto_WarmPortrait.unity — cadru apropiat, lumină caldă.

Deschide una dintre scene, apasă Play și selectează Game. Decorul, camera și
astronautul se construiesc în Play Mode; scena nu are geometrie vizibilă înainte.
Alege 16:9 / 1920x1080 pentru imagini late. Un click în Game îi dă focalizarea.

Comenzi:
- 1 / 2 / 3: schimbă cadrul și lumina, fără a ieși din Play Mode.
- Space: oprește/reia dansul și pulsul luminii pe poziția curentă.
- F9: exportă PNG fără interfață, la dublul rezoluției Game View.

În editor imaginile se salvează în Screenshots/Web din rădăcina proiectului.
Calea exactă apare în Console. Pentru screenshot manual poți maximiza Game View.
Nu trebuie ascunse manual meniuri și nu este necesar serverul.

Dependențe verificate: ShipMenuDance reutilizează modelul și clipul existente
Resources/SpaceBuddy/SpaceBuddy și decorul ShipEmergencyStage. Modelul,
animația, materialele sursă, scena ShipPreview și Build Settings rămân intacte.
Iluminarea variantelor este aplicată doar în scenele foto; meniul continuă să
folosească iluminarea și filtrul său de supraveghere. Scenele foto au imagine
curată, fără filtrul de rezoluție redusă și fără marcajele CAM/REC.

Fișiere schimbate: ShipMenuDance.cs, ShipEmergencyStage.cs; fișiere noi:
MenuPhotoStudio.cs și cele trei scene WebPhoto, împreună cu metadatele Unity.

Validare: compilare C# cu referințe Unity. Încadrarea, lumina și exportul PNG
necesită probă vizuală în Play Mode înainte de folosirea pe site.

## Video în buclă

Livrabilele finale sunt în Screenshots/Web/Video/ready-for-web:
astronaut-loop.mp4, astronaut-loop.webm, astronaut-poster.jpg și preview.html.
Vezi README.md din acel folder pentru integrarea în site. Clipul este capturat
real din Unity, fără UI, la 1280x720, 30fps, 10 secunde, fără sunet.

Pentru un nou export: deschide o scenă WebPhoto, intră în Play Mode și
folosește I'm Human > Export website dance loop (Ctrl+Shift+F10).
Exportatorul aplică temporar camera pentru hero, iluminare rece constantă
și racord de animație. Fiecare export scrie într-un folder cu dată nouă.

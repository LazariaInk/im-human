# Cute Mini — atelier pentru ochi colorați

1. În Blender: File → Open și deschide `CuteMini_EyeColor_Workshop.blend`.
2. În lista din dreapta sus (Outliner), selectează `Male_Eye_Left_IRIS` sau `Female_Eye_Left_IRIS`.
3. În dreapta, Material Properties (sfera roșie) → materialul `EDIT_EyeColor_Blue` sau `EDIT_EyeColor_Green` → Surface → Base Color.
4. Alege culoarea. Materialul este comun ambilor ochi ai acelui cap.
5. Folosește Material Preview sau Rendered pentru a vedea materialele. F12 produce randarea.
6. File → Save As pentru varianta ta; nu suprascrie originalul assetului.

Fișierul conține capetele și expresiile Usual_01, fără freze. Textura este împachetată. Pupilele și reflexele sunt obiecte separate; nu trebuie recolorate odată cu irisul.

Acesta este un prototip, încă neintegrat în Unity. Celelalte expresii, potrivirea în cască și exportul trebuie verificate înainte de integrare. Originalele cumpărate rămân intacte.

`Tools/prepare-cute-mini-eyes.py` regenerează atelierul și suprascrie fișierele generate. Păstrează editările manuale sub alt nume.

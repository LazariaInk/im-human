# Astronaut dance loop — ready for website

Actual footage rendered from Unity using the existing Space Buddy model and dance.
1280×720, 30 fps, 10 seconds, silent. Fixed camera, clean image, dark background,
subject on the right, space for website title/CTA on the left.

Files:
- astronaut-loop.webm — preferred web source (VP8).
- astronaut-loop.mp4 — H.264 fallback.
- astronaut-poster.jpg — still image before loading / reduced-motion fallback.
- preview.html — local preview with looping and playback controls.

Place these assets together in the website public assets directory, then use:

```html
<video autoplay muted loop playsinline preload="metadata" poster="/assets/astronaut-poster.jpg">
  <source src="/assets/astronaut-loop.webm" type="video/webm">
  <source src="/assets/astronaut-loop.mp4" type="video/mp4">
</video>
```

On the production website respect prefers-reduced-motion: show the poster and do
not autoplay when reduced motion is requested. Keep a pause control available.
If autoplay is denied, retain the poster. Do not crop out the astronaut on mobile;
use the poster or object-position around 73% center when needed.

Export source: Assets/Editor/WebDanceExport.cs + ShipMenuDance photo-only sampling.
To repeat: open a WebPhoto scene, Play, then I'm Human > Export website dance loop
(Ctrl+Shift+F10). Exports go into a new dated directory under Screenshots/Web/Video.
The existing animation is sampled deterministically, with a 0.5-second animation
blend at the loop boundary. Lighting/camera stay fixed. The normal main menu and
match are not changed by export settings, which are temporary in Play Mode.

# I'm Human — Unity client

3D multiplayer social deduction game: two teams ask questions, read three opponents' answers, vote HUMAN or AI, and reveal identities through opening astronaut visors.

## Clone and open in Unity

1. Install Git and Git LFS.
2. Install **Unity 6000.6.7f1** through Unity Hub. Add Windows Build Support if you want to export the Windows client.
3. Clone the repository and download the large assets:

```sh
git lfs install
git clone https://github.com/LazariaInk/im-human.git
cd im-human
git lfs pull
git lfs fsck
```

4. In Unity Hub choose **Add → Add project from disk**, then select the cloned `im-human` folder. This is the folder containing `Assets`, `Packages` and `ProjectSettings`.
5. Open with the editor version above and allow the first asset import and package restore to finish. Unity regenerates `Library` locally; it is not included in Git.
6. Open `Assets/Scenes/ShipPreview.unity` and press Play.

Use a normal Git clone with LFS rather than downloading a source ZIP. If a model or image is a small text file beginning with `version https://git-lfs.github.com/spec/v1`, run `git lfs pull` before opening Unity.

## Included content

- Complete imported `Assets` tree, including `.meta` files, models, textures, materials, scenes, prefabs, fonts, music and sound effects.
- `Packages/manifest.json`, the package lock and `ProjectSettings`.
- `Docs`, `Tools`, gameplay screenshots and original downloaded asset folders/packages.
- RO/EN/RU interface localization. See `Docs/LOCALIZATION.md`.

`Library`, `Temp`, logs, local user settings, asset review backups and standalone builds are generated/local files and are intentionally excluded.

Third-party assets retain their original licenses. Inclusion in this repository does not grant a separate right to redistribute or reuse those assets in other projects.

## Backend and testing

The Java backend is a separate project. A Unity import and the offline demo do not require a live server; online matches, chat and voice do.

Configure the appropriate WebSocket server in **Settings → Connection**. A previously saved local address is not necessarily reachable from another PC. Do not commit access codes or API keys. For playtest authentication use the credentials supplied by the project owner.

The main-menu friends list/party is still a local simulation; Steam integration is not active.

Useful editor menus:

- **I'm Human → UI → Preview main menu**
- **I'm Human → UI → Preview voting holograms**
- **I'm Human → UI → Preview results and terminals**
- **I'm Human → Tests → Localization RO EN RU**
- **I'm Human → Tests → Ballot JSON regression**
- **I'm Human → Build Windows playtest** (stop Play Mode first)

See `Docs/GAME_DESIGN.md`, `Docs/DEVELOPMENT.md`, `Docs/WINDOWS_PLAYTEST.md` and `Docs/LOCALIZATION.md` for current behavior and remaining multiplayer checks.

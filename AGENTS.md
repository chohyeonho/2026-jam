# before-2026-jam working guide

This is a Unity 6000.7.0f1, URP and Input System base for the 2026 game jam, which any game can be built on.
This file is a summary of the rules this repository has decided and a guide to the documents. The details are in `docs/`.

## Starting work

- **Read the documents in the table below that relate to the task.** If the scope of the task changes, read the additional documents.
- Many documents are still on open branches. Read them there (for example `git show origin/<branch>:docs/<file>`) until they reach `develop`.
- A rule marked `pending:` is backed by a document that is not on `develop` yet. Follow it, and check the branch or PR it names.

## Rules that always apply

- Unity 6000.7.0f1 (`ProjectSettings/ProjectVersion.txt`). URP and Input System (`Packages/manifest.json`).
- Code goes in `Assets/Scripts/` under the folders `Core`, `Player`, `Enemy`, `Item`, `UI` and `Stage`, and scene start scripts in `Assets/Scripts/Bootstrap/`. Assets go in the kind folders `Assets/ScriptableObjects`, `Prefabs`, `Art`, `Animations` and `Audio`, each split the same way. Asset Store packs stay as downloaded directly under `Assets`. pending: chore/folders
- Player, Enemy, Item and Stage code does not call UI code. Values shown on screen are announced with C# events, and the UI subscribes and draws them. pending: chore/folders, feature/sample-topdown
- Game numbers (health, speed, stages) live in ScriptableObject value assets that components only read. Do not change an asset's values from code during play. pending: chore/game-values
- Inspector helpers use EditorAttributes, and only `[ReadOnly]`, `[ShowInInspector]`, `[Required]`, `[Clamp]`, `[MinMaxSlider]` and `[Button]`. pending: chore/editor-guards
- Effects use DOTween and Animation Sequencer, and the camera uses Cinemachine, so they are tuned in the Inspector instead of in code. pending: chore/juice-tools, chore/camera-assets
- Dialogue uses Yarn Spinner. pending: feature/sample-vn
- UI uses uGUI and TextMeshPro. This is an exception for this repository only. TextMeshPro resources pending: PR 2, PR 10, PR 11
- Use tool packages as they are, and do not edit inside them. pending: feature/sample-vn
- Do not bring in someone else's sample whole. Copy its logic and values into our own files, and write the source and its license at the head of each file and in `docs/third-party.md`. pending: feature/sample-topdown
- There are no assembly definitions (`.asmdef`) now; code is split by folders only. Change this line when that is decided. pending: chore/tests
- EditMode tests go in `Assets/Tests/Editor/`. Behaviour that needs frames to pass is checked with the play bot. pending: chore/tests, chore/play-bot
- The code editor is VS Code with the extensions in `.vscode/extensions.json`. pending: chore/editor-guide
- A PR merges into `develop` as soon as Unity compiles with no errors; bot and PlayMode tests do not block it. During the jam, no Codex review is opened; work is checked by the compile, by the bot playing the scene, and by 현호님 looking at the screen. See `docs/branches.md`.

## Required reading by task

| Task or impact | Documents |
| --- | --- |
| Folders, where a file goes | `docs/folders.md` (on chore/folders) |
| Starting a scene, wiring parts | `docs/scene-bootstrap.md` (on feature/scene-bootstrap, PR 2) |
| Scenes, moving between them | `docs/scenes.md` (on feature/scenes, PR 11) |
| Game values | `docs/game-values.md` (on chore/game-values) |
| Saving | `docs/save.md` (on chore/save) |
| Inspector helpers | `docs/editor-attributes.md` (on chore/editor-guards) |
| Effects, camera, sprite and sound references | `docs/juice.md` (on chore/juice-tools), `docs/camera-assets.md` (on chore/camera-assets) |
| Samples | `docs/samples.md` (on feature/sample-sidescroll, feature/sample-topdown, feature/sample-vn) |
| Copied code, packages, licenses | `docs/third-party.md` (on feature/sample-sidescroll, feature/sample-topdown, feature/sample-vn) |
| Tests | `docs/tests.md` (on chore/tests), `docs/bot.md` (on chore/play-bot) |
| Code editor | `docs/editor.md` (on chore/editor-guide) |
| Branches, PRs, merging | [docs/branches.md](docs/branches.md) |

Edit detailed rules in their own source document, and do not copy long content into this file.
When a branch above is merged into `develop`, turn its entries into relative links and drop its `pending:` marks.

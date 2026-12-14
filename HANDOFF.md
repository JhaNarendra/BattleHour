# BattleHour handoff for Claude

BattleHour is an original landscape Android spinner battle game in Unity 6000.3.10f1. The current playable milestone is the Garage and offline Test Drive. This handoff records the state as of December 14, 2026.

## Before editing

- Pull the latest `main` and run `git status --short` before editing. The Garage and Practice source and its Unity `.meta` files are in this revision. Transfer any newer local edits separately.
- On a fresh checkout, download and import [Photon Fusion 2.1.1 Stable, build 2177](https://www.photonengine.com/sdks?product=fusion) before compiling. Import the full Unity package and keep its asset GUIDs. Set **App Id Fusion** in the Photon App Settings to the BattleHour project's Fusion App ID. BattleHour sets the multiplayer version to `0.3-loadouts` at runtime, so both clients need the new build. The Fusion project config must weave `Assembly-CSharp`.
- If you have access to the original working folder, transfer its local Photon SDK and settings and `Assets/Resources/BattleHourFirebase.json` with its `.meta` file directly to the other system. The public repo contains the project code and Firebase setup template.
- Generated APKs are ignored by Git. Build on the destination system or transfer a known APK separately. Unity folder access and the editor command line were sufficient for this work.
- Keep Firebase service-account keys, OAuth client secrets, signing keystores, and signing passwords out of the handoff and repository.

## Current implementation

| Area | Starting point | State |
| --- | --- | --- |
| Lobby and player choices | [LobbyManager.cs](Assets/Scripts/LobbyManager.cs), [PlayerSelectionManager.cs](Assets/Scripts/PlayerSelectionManager.cs) | Quick Match, private friend invites, guest entry, account sign-in, and player profile. The current spinner selector uses four legacy indices. |
| Multiplayer | [FriendMatch.cs](Assets/Scripts/FriendMatch.cs), [SpinningTopsGameManager.cs](Assets/Scripts/SpinningTopsGameManager.cs) | Photon Fusion Shared mode. A friend invite includes the region and room code. Both players launch from the same countdown. Online play retains its existing respawn behavior. |
| Combat and Garage | [SpinnerLoadout.cs](Assets/Scripts/SpinnerLoadout.cs), [BattleScript.cs](Assets/Scripts/BattleScript.cs), [PlayerSelectionManager.cs](Assets/Scripts/PlayerSelectionManager.cs) | Four stable legacy body indices have individual tuning. The Garage previews Standard, Grip, and Glide, and can equip unlocked tips. |
| Offline Practice | [SpinnerPractice.cs](Assets/Scripts/SpinnerPractice.cs) | Test any tip against a bot, even before unlocking it. The bout ends when one top runs out of spin or at 35 seconds. Results show spin remaining, **Rematch**, and **Back to Garage**. Each of the first two completed bouts earns a tip choice. Tip unlocks and the equipped tip are saved locally per guest or signed-in account. |
| Accounts and cloud saves | [PlayerProfiles.cs](Assets/Scripts/PlayerProfiles.cs), [FirebasePlayerAccount.cs](Assets/Scripts/FirebasePlayerAccount.cs), [Firebase setup guide](Backend/firebase/README.md) | Guest profiles use local preferences. Firebase supports email/password and an Android Google sign-in button. Cloud saves currently contain the display name and selected spinner. |

## Playtest and verification

- The latest APK built successfully with package `com.CelestialStudio.BattleHour` and Android version code `5`. Copy the local `Builds/BattleHour-Garage-Practice.apk` separately or rebuild it on the destination machine.
- In Unity Play Mode, the practice test verified that a locked Grip tip could be used in Test Drive without changing the equipped tip, both tops kept full spin through countdown, the round awarded a choice, and Grip could then be unlocked and equipped.
- Two separate Unity clients verified private room creation, joining by code, synchronized launch, returning to the lobby, and reloading their guest names and selected spinners. Use the same build on both devices because it uses the `0.3-loadouts` Fusion match version.
- The next device check is **Lobby → Garage → Rivet or Breakwater → Test Drive**. Compare steering and impact on the tablet, complete a bout, unlock a tip, and restart the app to confirm it stays equipped. The APK build and Unity tests passed. This APK's install and play on a physical device are still open.

## Android deployment and Firebase

- The current Android package in [ProjectSettings.asset](ProjectSettings/ProjectSettings.asset) is `com.CelestialStudio.BattleHour` and the bundle version code is `5`. The earlier setup guide references `com.tvfk.spinnertopgame`. Use the package ID in the actual APK when registering it in Firebase.
- Firebase project `battle-hour` has Google and Email/Password enabled and uses the existing Firestore database named `test`. The local checkout had a populated `Assets/Resources/BattleHourFirebase.json`. Use [the configuration example](Backend/firebase/BattleHourFirebase.example.json) if the real config is missing after transfer. The user believed the rules had been published. Verify the [owner-only Firestore rules](Backend/firebase/firestore.rules) on `test` before testing a cloud save.
- A previous version-code-5 build hit a signing mismatch during an in-place tablet install. Use the original signing key to preserve local data. If the user opts for a clean install, removing the old copy clears its PlayerPrefs and other local data. Live Google sign-in and cloud save recovery still need device verification.
- Register the SHA-1 of the exact APK's signing certificate against the exact Android package in Firebase. The prior test build's SHA-1 was `C1:6A:E7:7F:F7:80:7B:9F:16:AC:C0:6C:A8:DB:F6:38:EC:14:7D:A1`. A debug build made on another PC may use a different certificate. For a Play-distributed build, use the Play app-signing certificate.
- After sign-in, change the player name and spinner, check the corresponding `players/{uid}` document in Firestore, then sign in again after a restart and verify both values reload.

## Design direction and recommended next slice

Open the [interactive design board](Design/BattleHour%20Design%20Board.html) in a browser. It contains the roster, [spinner concept art](Design/BattleHour%20Spinner%20Concepts.png), the [Rivet blueprint](Design/BattleHour%20Spinner%20Blueprint.svg), an interactive Garage wireframe, and the [match and progression diagrams](Design/BattleHour%20Match%20and%20Progression.png).

The seven user-imported GLBs are under `Assets/Models/SpinnerTop 3D Models/` on the original machine. All seven have separately named tip meshes and range from about 27,000 to 34,000 triangles each. The APK uses the four existing BattleHour spinner prefabs. The project includes the glTFast importer for model work. The GLBs remain local reference assets, so verify the specific model's usage rights before packaging it or including its source files in the public repo.

1. Playtest Rivet, Switchback, Breakwater, and Longhaul in Practice and tune impact, steering, stability, and spin loss on a tablet. The initial physics values are provisional.
2. Prepare approved replacement visuals. Check the body and tip hierarchy, standardize the pivots, and simplify mobile geometry and materials before assigning the visuals to the starter prefabs.
3. Extend the Practice results and rematch pattern to online play once the competitive round end and rematch agreement are defined.
4. Add cosmetic mastery rewards and account sync. Preserve old profile data when extending the Firestore schema and keep valuable online reward grants behind trusted match verification.

Keep one public matchmaking queue through the first playable milestone. Measure time to first battle, queue abandonment, rematch rate, and whether players try a second top before adding ranked or seasons.

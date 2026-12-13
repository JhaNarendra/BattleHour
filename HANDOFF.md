# BattleHour handoff for Claude

BattleHour is an original landscape Android spinner battle game in Unity 6000.3.10f1. The user is continuing development from another system. The latest design work covers the spinner roster, Garage, upgrade loop, and long-term progression.

## Before editing

- Pull the latest `main` and run `git status --short` before editing. Preserve any existing Unity asset changes and their `.meta` files.
- On a fresh checkout, download and import [Photon Fusion 2.1.1 Stable, build 2177](https://www.photonengine.com/sdks?product=fusion) before compiling. Import the full Unity package and keep its asset GUIDs. Set **App Id Fusion** in the Photon App Settings to the BattleHour project's Fusion App ID and set **App Version** to `0.2` to match the existing test clients. The Fusion project config must weave `Assembly-CSharp`.
- If you have access to the original working folder, transfer its local Photon SDK and settings and `Assets/Resources/BattleHourFirebase.json` with its `.meta` file directly to the other system. The public repo contains the project code and Firebase setup template.
- Generated APKs are ignored by Git. Build on the destination system or transfer a known APK separately. Unity folder access and the editor command line were sufficient for this work.
- Keep Firebase service-account keys, OAuth client secrets, signing keystores, and signing passwords out of the handoff and repository.

## Current implementation

| Area | Starting point | State |
| --- | --- | --- |
| Lobby and player choices | [LobbyManager.cs](Assets/Scripts/LobbyManager.cs), [PlayerSelectionManager.cs](Assets/Scripts/PlayerSelectionManager.cs) | Quick Match, private friend invites, guest entry, account sign-in, and player profile. The current spinner selector uses four legacy indices. |
| Multiplayer | [FriendMatch.cs](Assets/Scripts/FriendMatch.cs), [SpinningTopsGameManager.cs](Assets/Scripts/SpinningTopsGameManager.cs) | Photon Fusion Shared mode. A friend invite includes the region and room code. Earlier two-client testing covered the invite flow and waiting for both players before launch. Preserve that behavior. |
| Combat | [BattleScript.cs](Assets/Scripts/BattleScript.cs), [MovementController.cs](Assets/Scripts/MovementController.cs) | Existing tops still use Attacker/Defender tuning. Per-body physics and swappable gameplay tips are proposed. |
| Accounts and cloud saves | [PlayerProfiles.cs](Assets/Scripts/PlayerProfiles.cs), [FirebasePlayerAccount.cs](Assets/Scripts/FirebasePlayerAccount.cs), [Firebase setup guide](Backend/firebase/README.md) | Guest profiles use local preferences. Firebase supports email/password and an Android Google sign-in button. Cloud saves currently contain the display name and selected spinner. |

## Android and Firebase verification

- The current Android package in [ProjectSettings.asset](ProjectSettings/ProjectSettings.asset) is `com.CelestialStudio.BattleHour` and the bundle version code is `5`. The earlier setup guide references `com.tvfk.spinnertopgame`. Use the package ID in the actual APK when registering it in Firebase.
- Firebase project `battle-hour` has Google and Email/Password enabled and uses the existing Firestore database named `test`. The local checkout had a populated `Assets/Resources/BattleHourFirebase.json`. Use [the configuration example](Backend/firebase/BattleHourFirebase.example.json) if the real config is missing after transfer. The user believed the rules had been published. Verify the [owner-only Firestore rules](Backend/firebase/firestore.rules) on `test` before testing a cloud save.
- The version-code-5 APK built successfully and had the intended package ID. The tablet rejected the in-place install because its existing app used a different signing certificate. Use the original signing key to preserve local data. If the user opts for a clean install, removing the old copy clears its PlayerPrefs and other local data. Confirm the installation and live Google sign-in on a device before calling that flow verified.
- Register the SHA-1 of the exact APK's signing certificate against the exact Android package in Firebase. The prior test build's SHA-1 was `C1:6A:E7:7F:F7:80:7B:9F:16:AC:C0:6C:A8:DB:F6:38:EC:14:7D:A1`. A debug build made on another PC may use a different certificate. For a Play-distributed build, use the Play app-signing certificate.
- After sign-in, change the player name and spinner, check the corresponding `players/{uid}` document in Firestore, then sign in again after a restart and verify both values reload.

## Design direction and recommended next slice

Open the [interactive design board](Design/BattleHour%20Design%20Board.html) in a browser. It contains the roster, [spinner concept art](Design/BattleHour%20Spinner%20Concepts.png), the [Rivet blueprint](Design/BattleHour%20Spinner%20Blueprint.svg), an interactive Garage wireframe, and the [match and progression diagrams](Design/BattleHour%20Match%20and%20Progression.png). The browser prototype illustrates the interactions. Implementing them in Unity is the next stage.

1. Tune the four existing starter tops into the proposed roles. Rivet builds speed for heavy hits. Switchback turns quickly. Breakwater holds center. Longhaul conserves spin. Keep the existing spinner indices compatible when introducing stable body IDs.
2. Make one complete session playable. Let a guest pick a top, practice, queue or invite a friend, wait at full spin until both players are ready, finish a bout, and rematch.
3. Build the Garage around an equipped loadout, a preview, readable tradeoffs, and Test Drive. Start with one functional tip slot. Standard is the default, Grip tightens turns at a spin cost, and Glide preserves spin with wider turns. Try the four bodies with their default tips before opening up all combinations.
4. Add one reachable part choice and a cosmetic mastery reward. Store durable progression against stable body and part IDs. Preserve old profile data when extending the Firestore schema and keep valuable reward grants behind trusted match verification.

Keep one public matchmaking queue through the first playable milestone. Measure time to first battle, queue abandonment, rematch rate, and whether players try a second top before adding ranked or seasons.

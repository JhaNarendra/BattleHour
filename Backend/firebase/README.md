# BattleHour accounts and cloud saves

Photon Fusion runs Quick Match and private rooms. Firebase Authentication supports email/password and Google sign-in on Android. Cloud Firestore stores each verified player's display name and last selected spinner in their own `players/{uid}` document. Guest profiles stay on the device.

## 1. Create the Firestore database

Use a dedicated BattleHour Firebase project on the Spark plan. In the Firebase console, open **Firestore Database → Create database**.

1. Select **Standard edition**.
2. Keep the database ID as `(default)`. Choose a location close to your players. For an India-first launch, Mumbai (`asia-south1`) is an option. Firestore fixes the database location after creation.
3. Choose **Start in production mode**. Client access stays closed until you publish BattleHour's rules.
4. Leave **Daily** and **Weekly** backups unchecked and click **Create**. Scheduled backups require Blaze. The database itself can use Spark within its free quota.

See [Create a Firestore database](https://firebase.google.com/docs/firestore/quickstart), [Locations](https://firebase.google.com/docs/firestore/locations), and [Firestore pricing](https://firebase.google.com/docs/firestore/pricing).

## 2. Publish the player profile rules

1. In the BattleHour project, open **Firestore Database → Rules**. Select `(default)` if the database selector is visible.
2. Open [firestore.rules](./firestore.rules) in this folder. Copy the whole file into the console editor, replacing the starter rules for the dedicated BattleHour database.
3. Click **Publish**. Allow up to a minute for the new rules to cover new requests.
4. The app creates `players/{uid}` at the player's first successful sign-in. The rules let a verified player read and update their own document and restrict writes to a display name and spinner selection. In **Rules Playground**, an unauthenticated `get` on `/players/sample-user` should be denied.

See [Deploy and test rules in the Firebase console](https://firebase.google.com/docs/firestore/security/get-started).

## 3. Connect Unity and enable Google sign-in

1. Open **Project settings → General** and copy the **Project ID** and **Web API Key**. If you need the key, register a web app under **Your apps** and copy `apiKey` from its SDK configuration. Firebase Hosting is optional.
2. Under **Your apps**, register the Android package `com.tvfk.spinnertopgame` or select it if it already exists. Add the SHA-1 fingerprint of the certificate that signs the APK your players install. The current locally signed BattleHour test APK uses `C1:6A:E7:7F:F7:80:7B:9F:16:AC:C0:6C:A8:DB:F6:38:EC:14:7D:A1`. For Google Play builds, also register the **App signing key certificate** SHA-1 from Play Console.
3. Open **Authentication → Sign-in method**. Select **Get started** if prompted. Enable **Email/Password** if you want email accounts. Enable **Google**, choose the project support email, and click **Save**.
4. Copy the **Web OAuth client ID** from the Google provider's web configuration. You can also download the updated Android `google-services.json` from **Project settings → General → Your apps**. Find the entry for `com.tvfk.spinnertopgame` and copy the OAuth `client_id` with `client_type: 3`. This Unity integration reads only the values below.
5. Copy [BattleHourFirebase.example.json](./BattleHourFirebase.example.json) to `Assets/Resources/BattleHourFirebase.json` in the Unity project. Replace the example values with those from your Firebase project.

```json
{
  "projectId": "your-battlehour-project",
  "apiKey": "YOUR_FIREBASE_WEB_API_KEY",
  "googleWebClientId": "YOUR_WEB_OAUTH_CLIENT_ID.apps.googleusercontent.com"
}
```

Use the Firebase client values above and keep service-account keys and OAuth client secrets out of Unity. For an email-only build, leave `googleWebClientId` empty.

See [Set up Google sign-in for Android](https://firebase.google.com/docs/auth/android/google-signin) and [Find your Firebase API key](https://firebase.google.com/docs/projects/api-keys).

## 4. Test sign-in and saved data

1. Build and install a fresh APK after adding the configuration file. Open BattleHour, tap **Sign in with Google**, and choose a Google account from the Android picker. To test **Email/Password**, create an account, follow the verification link in your inbox, and then sign in.
2. In **Player Profile**, edit your display name and tap **Save Profile**. Open **Quick Match** or **Invite a Friend**, choose a different spinner, and tap **Select**.
3. In the Firebase console, find the player in **Authentication → Users** and copy the User UID. In **Firestore Database → Data → players**, open the document with that UID. Confirm it contains `displayName` and `selectedSpinner` with the new values.
4. Restart BattleHour or install it on a second phone, then sign in with the same account. Check that **Player Profile** shows the same name and last spinner. A different account should open its own profile.

Authentication tokens are held in memory for the current app session. Players sign in again after restarting. Spinner choices awaiting a cloud save stay on that device and retry the next time that account signs in.

package com.battlehour.auth;

import android.app.Activity;
import android.util.Base64;

import androidx.annotation.Keep;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.NoCredentialException;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;

import org.json.JSONException;
import org.json.JSONObject;

import java.nio.charset.StandardCharsets;
import java.security.SecureRandom;

@Keep
public final class BattleHourGoogleSignIn {
    @Keep
    public interface Callback {
        void onSuccess(String token);
        void onFailure(String message);
    }

    public static void signIn(Activity activity, String webClientId, Callback callback) {
        activity.runOnUiThread(() -> {
            try {
                byte[] randomBytes = new byte[32];
                new SecureRandom().nextBytes(randomBytes);
                String nonce = Base64.encodeToString(randomBytes, Base64.URL_SAFE | Base64.NO_PADDING | Base64.NO_WRAP);
                GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(webClientId)
                        .setNonce(nonce)
                        .build();
                GetCredentialRequest request = new GetCredentialRequest.Builder()
                        .addCredentialOption(option)
                        .build();

                CredentialManager.create(activity).getCredentialAsync(
                        activity, request, null, activity::runOnUiThread,
                        new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                            @Override
                            public void onResult(GetCredentialResponse result) {
                                complete(result.getCredential(), nonce, callback);
                            }

                            @Override
                            public void onError(GetCredentialException error) {
                                if (error instanceof GetCredentialCancellationException) {
                                    callback.onFailure("Google sign-in was canceled.");
                                } else if (error instanceof NoCredentialException) {
                                    callback.onFailure("No Google account is available. Add one in Android settings and try again.");
                                } else {
                                    callback.onFailure("Google sign-in could not finish. Check Google Play services and try again.");
                                }
                            }
                        });
            } catch (RuntimeException error) {
                callback.onFailure("Could not open the Google account picker.");
            }
        });
    }

    private static void complete(Credential credential, String nonce, Callback callback) {
        if (!(credential instanceof CustomCredential)
                || !GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
            callback.onFailure("Google did not return a sign-in credential.");
            return;
        }

        try {
            String token = GoogleIdTokenCredential.createFrom(credential.getData()).getIdToken();
            String[] parts = token.split("\\.");
            if (parts.length == 3) {
                byte[] payload = Base64.decode(parts[1], Base64.URL_SAFE);
                JSONObject claims = new JSONObject(new String(payload, StandardCharsets.UTF_8));
                if (nonce.equals(claims.optString("nonce"))) {
                    // Firebase verifies the token before accepting it as a sign-in credential.
                    callback.onSuccess(token);
                    return;
                }
            }
        } catch (JSONException | RuntimeException error) {
            // Return a safe message without logging the credential.
        }
        callback.onFailure("Could not verify this Google sign-in attempt. Try again.");
    }
}

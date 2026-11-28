package com.ppxstudio.coinpybara;

import android.app.Activity;
import android.os.CancellationSignal;

import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;

import java.util.concurrent.Executor;

/**
 * Google sign-in for Coinpybara (Credential Manager). C# (AndroidGoogleLogin.cs) calls {@link #signIn};
 * the result comes back through {@link Callback} (an AndroidJavaProxy on the C# side).
 * Libraries are pulled in by Assets/Editor/CoinpybaraLoginDependencies.xml (External Dependency Manager).
 * Keep this file ASCII-only: javac on Windows may read it with the system code page.
 */
public final class GoogleLoginBridge {

    public interface Callback {
        void onSuccess(String idToken, String email, String displayName);

        /** kind: "cancelled", "config", "failed". */
        void onError(String kind, String message);
    }

    private GoogleLoginBridge() { }

    public static void signIn(final Activity activity, final Callback callback) {
        int resId = activity.getResources().getIdentifier("default_web_client_id", "string", activity.getPackageName());
        if (resId == 0) {
            callback.onError("config", "Missing default_web_client_id: add the SHA-1 in Firebase console, download google-services.json again, rebuild.");
            return;
        }
        final String webClientId = activity.getString(resId);

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(webClientId).build();
                    GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
                    CredentialManager manager = CredentialManager.create(activity);
                    Executor direct = new Executor() {
                        @Override
                        public void execute(Runnable r) { r.run(); }
                    };
                    manager.getCredentialAsync(activity, request, new CancellationSignal(), direct,
                            new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                                @Override
                                public void onResult(GetCredentialResponse response) {
                                    handle(response.getCredential(), callback);
                                }

                                @Override
                                public void onError(GetCredentialException e) {
                                    if (e instanceof GetCredentialCancellationException) {
                                        callback.onError("cancelled", String.valueOf(e.getMessage()));
                                    } else {
                                        callback.onError("failed", e.getClass().getSimpleName() + " (" + e.getType() + "): " + e.getMessage());
                                    }
                                }
                            });
                } catch (Exception e) {
                    callback.onError("failed", e.getClass().getSimpleName() + ": " + e.getMessage());
                }
            }
        });
    }

    private static void handle(Credential credential, Callback callback) {
        if (!(credential instanceof CustomCredential)
                || !GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
            callback.onError("failed", "Unexpected credential type: " + credential.getType());
            return;
        }
        try {
            GoogleIdTokenCredential google = GoogleIdTokenCredential.createFrom(credential.getData());
            callback.onSuccess(google.getIdToken(), google.getId(), google.getDisplayName());
        } catch (Exception e) {
            callback.onError("failed", "Cannot read the Google credential: " + e.getMessage());
        }
    }
}

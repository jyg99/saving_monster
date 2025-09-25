package com.ssafy.jeolyakmon.user.config;

import com.google.auth.oauth2.GoogleCredentials;
import com.google.firebase.FirebaseApp;
import com.google.firebase.FirebaseOptions;
import jakarta.annotation.PostConstruct;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.autoconfigure.condition.ConditionalOnProperty;
import org.springframework.context.annotation.Configuration;


@Configuration
@ConditionalOnProperty(name="firebase.enabled", havingValue="true", matchIfMissing=true)
public class FirebaseConfig {


    @Value("${firebase.credentials.path:}")
    private String credentialsPath;

    @PostConstruct
    public void init() throws Exception {
        if (!FirebaseApp.getApps().isEmpty()) return;

        GoogleCredentials creds;
        if (credentialsPath != null && !credentialsPath.isBlank()) {
            try (var is = java.nio.file.Files.newInputStream(java.nio.file.Paths.get(credentialsPath))) {
                creds = GoogleCredentials.fromStream(is);
                System.out.println("[CREDS] Loaded via explicit path. Class=" + creds.getClass().getSimpleName());
            }
        } else {
            creds = GoogleCredentials.getApplicationDefault(); // ← ENV/ADC
        }
        FirebaseApp.initializeApp(FirebaseOptions.builder().setCredentials(creds).build());
    }
}

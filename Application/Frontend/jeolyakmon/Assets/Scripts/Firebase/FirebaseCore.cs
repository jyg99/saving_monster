using System;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;

public static class FirebaseCore
{
    public static FirebaseAuth Auth { get; private set; }
    public static bool Ready { get; private set; }

    public static void Init(Action<bool,string> onDone)
    {
        if (Ready && Auth != null) { onDone?.Invoke(true, null); return; }

        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Exception != null)
            {
                onDone?.Invoke(false, task.Exception.Message);
                return;
            }
            Auth = FirebaseAuth.DefaultInstance;
            Ready = true;
            onDone?.Invoke(true, null);
        });
    }
}

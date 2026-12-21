using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

public enum OpeningAccountResult
{
    Ready,
    NameNotFound,
    NameTaken,
    ProviderUnavailable
}

// Ad Matai uses a shared demo password so the course build only asks for a username.
public static class OpeningAccountService
{
    private const string DemoPassword = "AdMatai-Playtest8!";

    [Serializable]
    private class ServerError
    {
        public string title;
    }

    public static async Task<OpeningAccountResult> ConnectAsync(string username, bool register)
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();

        await CloudProgress.UnbindAsync();
        var auth = AuthenticationService.Instance;
        if (auth.IsSignedIn) auth.SignOut();

        try
        {
            if (register) await auth.SignUpWithUsernamePasswordAsync(username, DemoPassword);
            else await auth.SignInWithUsernamePasswordAsync(username, DemoPassword);
        }
        catch (RequestFailedException error)
        {
            string title = ReadErrorTitle(error);
            // Unity can return the same credentials error for an absent demo account
            // and for an existing name registered with different credentials.
            if (!register && (title == "WRONG_USERNAME_PASSWORD" || title == "USER_NOT_FOUND"))
                return OpeningAccountResult.NameNotFound;
            if (register && (title == "USERNAME_ALREADY_EXISTS" || title == "USERNAME_TAKEN" ||
                title == "ENTITY_EXISTS" || error.ErrorCode == CommonErrorCodes.Conflict))
                return OpeningAccountResult.NameTaken;
            if (error.Message.IndexOf("provider is not available", StringComparison.OrdinalIgnoreCase) >= 0)
                return OpeningAccountResult.ProviderUnavailable;
            throw;
        }

        await CloudProgress.LoadAsync(username);
        await UpdateDisplayNameAsync(auth, username);
        return OpeningAccountResult.Ready;
    }

    private static async Task UpdateDisplayNameAsync(IAuthenticationService auth, string username)
    {
        try
        {
            string name = await auth.GetPlayerNameAsync(autoGenerate: false);
            if (name != username && !(name?.StartsWith(username + "#", StringComparison.Ordinal) ?? false))
                await auth.UpdatePlayerNameAsync(username);
        }
        catch (RequestFailedException error)
        {
            Debug.LogWarning($"Player Name could not sync: {error.Message}");
        }
    }

    private static string ReadErrorTitle(RequestFailedException error)
    {
        string response = error.InnerException?.Message;
        if (string.IsNullOrEmpty(response) || response[0] != '{') return null;
        try { return JsonUtility.FromJson<ServerError>(response)?.title; }
        catch (ArgumentException) { return null; }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

public class PlayFabAuthService : IAuthService
{
    private const string SavedDeviceIdKey = "auth.device_id";

    private readonly IPlayerDataService playerData;

    public PlayFabAuthService(IPlayerDataService playerData)
    {
        this.playerData = playerData;
    }

    public bool IsLoggedIn => PlayFabClientAPI.IsClientLoggedIn();
    public bool HasSavedSession => !string.IsNullOrEmpty(LoadDeviceId());
    public string PlayFabId { get; private set; }

    public async Task<AuthResult> RegisterAsync(string username, string email, string password)
    {
        var request = new RegisterPlayFabUserRequest
        {
            Username = username,
            DisplayName = username,
            Email = email,
            Password = password,
            RequireBothUsernameAndEmail = true
        };

        var response = await Send<RegisterPlayFabUserRequest, RegisterPlayFabUserResult>(
            (r, ok, fail) => PlayFabClientAPI.RegisterPlayFabUser(r, ok, fail), request);

        if (!response.Succeeded) return AuthResult.Fail(AuthErrorMapper.Map(response.Error));

        PlayFabId = response.Result.PlayFabId;

        await SetPlayFabDisplayNameAsync(username);
        playerData.SetProfile(username, 0);

        await InitializeTrophiesAsync();
        await LinkDeviceAsync();

        return AuthResult.Ok();
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        var request = new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = password,
            InfoRequestParameters = CreateInfoParameters()
        };

        var response = await Send<LoginWithEmailAddressRequest, LoginResult>(
            (r, ok, fail) => PlayFabClientAPI.LoginWithEmailAddress(r, ok, fail), request);

        if (!response.Succeeded) return AuthResult.Fail(AuthErrorMapper.Map(response.Error));

        await ApplyLoginAsync(response.Result);
        await LinkDeviceAsync(response.Result.InfoResultPayload?.AccountInfo?.CustomIdInfo?.CustomId);

        return AuthResult.Ok();
    }

    public async Task<AuthResult> TryAutoLoginAsync()
    {
        if (IsLoggedIn) return AuthResult.Ok();

        string deviceId = LoadDeviceId();
        if (string.IsNullOrEmpty(deviceId)) return AuthResult.Fail(string.Empty);

        var request = new LoginWithCustomIDRequest
        {
            CustomId = deviceId,
            CreateAccount = false,
            InfoRequestParameters = CreateInfoParameters()
        };

        var response = await Send<LoginWithCustomIDRequest, LoginResult>(
            (r, ok, fail) => PlayFabClientAPI.LoginWithCustomID(r, ok, fail), request);

        if (response.Succeeded)
        {
            await ApplyLoginAsync(response.Result);
            return AuthResult.Ok();
        }

        if (response.Error?.Error == PlayFabErrorCode.AccountNotFound) ClearDeviceId();

        return AuthResult.Fail(AuthErrorMapper.Map(response.Error));
    }

    public async Task<AuthResult> SendRecoveryEmailAsync(string email)
    {
        var request = new SendAccountRecoveryEmailRequest
        {
            Email = email,
            TitleId = PlayFabSettings.TitleId
        };

        var response = await Send<SendAccountRecoveryEmailRequest, SendAccountRecoveryEmailResult>(
            (r, ok, fail) => PlayFabClientAPI.SendAccountRecoveryEmail(r, ok, fail), request);

        return response.Succeeded
            ? AuthResult.Ok()
            : AuthResult.Fail(AuthErrorMapper.Map(response.Error));
    }

    public void SignOut()
    {
        ClearDeviceId();
        PlayFabClientAPI.ForgetAllCredentials();
        PlayFabId = null;
        playerData.Reset();
    }

    private async Task ApplyLoginAsync(LoginResult result)
    {
        PlayFabId = result.PlayFabId;
        string nick = ReadNickname(result);

        if (string.IsNullOrEmpty(nick))
        {
            nick = "Player_" + PlayFabId.Substring(0, Math.Min(5, PlayFabId.Length));
            await SetPlayFabDisplayNameAsync(nick);
        }

        playerData.SetProfile(nick, ReadTrophies(result));
    }

    private static async Task SetPlayFabDisplayNameAsync(string displayName)
    {
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = displayName
        };

        await Send<UpdateUserTitleDisplayNameRequest, UpdateUserTitleDisplayNameResult>(
            (r, ok, fail) => PlayFabClientAPI.UpdateUserTitleDisplayName(r, ok, fail), request);
    }

    private async Task LinkDeviceAsync(string existingCustomId = null)
    {
        if (!string.IsNullOrEmpty(existingCustomId))
        {
            SaveDeviceId(existingCustomId);
            return;
        }

        string deviceId = Guid.NewGuid().ToString("N");

        var request = new LinkCustomIDRequest
        {
            CustomId = deviceId,
            ForceLink = false
        };

        var response = await Send<LinkCustomIDRequest, LinkCustomIDResult>(
            (r, ok, fail) => PlayFabClientAPI.LinkCustomID(r, ok, fail), request);

        if (response.Succeeded) SaveDeviceId(deviceId);
        else ClearDeviceId();
    }


    private static Task<Response<UpdatePlayerStatisticsResult>> InitializeTrophiesAsync()
    {
        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
            {
                new StatisticUpdate { StatisticName = PlayerStats.Trophies, Value = 0 }
            }
        };

        return Send<UpdatePlayerStatisticsRequest, UpdatePlayerStatisticsResult>(
            (r, ok, fail) => PlayFabClientAPI.UpdatePlayerStatistics(r, ok, fail), request);
    }

    private static GetPlayerCombinedInfoRequestParams CreateInfoParameters()
        => new GetPlayerCombinedInfoRequestParams
        {
            GetUserAccountInfo = true,
            GetPlayerStatistics = true,
            PlayerStatisticNames = new List<string> { PlayerStats.Trophies }
        };

    private static string ReadNickname(LoginResult result)
    {
        UserAccountInfo account = result.InfoResultPayload?.AccountInfo;
        if (account == null) return null;

        string displayName = account.TitleInfo?.DisplayName;
        if (!string.IsNullOrEmpty(displayName)) return displayName;

        if (!string.IsNullOrEmpty(account.Username)) return account.Username;

        return null;
    }

    private static int ReadTrophies(LoginResult result)
    {
        List<StatisticValue> statistics = result.InfoResultPayload?.PlayerStatistics;
        if (statistics == null) return 0;

        foreach (var statistic in statistics)
            if (statistic.StatisticName == PlayerStats.Trophies) return statistic.Value;

        return 0;
    }

    private static string StorageKey()
    {
#if UNITY_EDITOR
        return SavedDeviceIdKey + "|" + Application.dataPath;
#else
        return SavedDeviceIdKey;
#endif
    }

    private static string LoadDeviceId() => PlayerPrefs.GetString(StorageKey(), string.Empty);

    private static void SaveDeviceId(string deviceId)
    {
        PlayerPrefs.SetString(StorageKey(), deviceId);
        PlayerPrefs.Save();
    }

    private static void ClearDeviceId()
    {
        PlayerPrefs.DeleteKey(StorageKey());
        PlayerPrefs.Save();
    }

    private static Task<Response<TResult>> Send<TRequest, TResult>(
    Action<TRequest, Action<TResult>, Action<PlayFabError>> call, TRequest request)
    {
        var tcs = new TaskCompletionSource<Response<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            call(
                request,
                result => tcs.TrySetResult(Response<TResult>.Success(result)),
                error =>
                {
                    Debug.LogWarning(error.GenerateErrorReport());
                    tcs.TrySetResult(Response<TResult>.Failure(error));
                });
        }
        catch (Exception e)
        {
            tcs.TrySetException(e);
        }

        return tcs.Task;
    }

    private readonly struct Response<T>
    {
        private Response(T result, PlayFabError error)
        {
            Result = result;
            Error = error;
        }

        public T Result { get; }
        public PlayFabError Error { get; }
        public bool Succeeded => Error == null;

        public static Response<T> Success(T result) => new Response<T>(result, null);
        public static Response<T> Failure(PlayFabError error) => new Response<T>(default, error);
    }
}
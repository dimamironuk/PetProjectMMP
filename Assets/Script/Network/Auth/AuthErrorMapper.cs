using System;
using PlayFab;
using UnityEngine;
using UnityEngine.Localization.Settings;

public static class AuthErrorMapper
{
    private const string TableName = "MainTable";

    public static string Map(PlayFabError error)
    {
        if (error == null) return string.Empty;

        string key = GetKey(error.Error);
        string text = key != null ? Localize(key) : null;

        if (!string.IsNullOrEmpty(text)) return text;

        return !string.IsNullOrEmpty(error.ErrorMessage) ? error.ErrorMessage : error.Error.ToString();
    }

    public static string Unknown() => Localize("err_unknown") ?? "Error";

    private static string Localize(string key)
    {
        try
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return null;
        }
    }

    private static string GetKey(PlayFabErrorCode code)
    {
        switch (code)
        {
            case PlayFabErrorCode.EmailAddressNotAvailable:
                return "err_email_taken";
            case PlayFabErrorCode.UsernameNotAvailable:
                return "err_username_taken";
            case PlayFabErrorCode.InvalidEmailOrPassword:
            case PlayFabErrorCode.AccountNotFound:
                return "err_invalid_credentials";
            case PlayFabErrorCode.InvalidEmailAddress:
                return "err_invalid_email";
            case PlayFabErrorCode.InvalidPassword:
                return "err_invalid_password";
            case PlayFabErrorCode.InvalidUsername:
                return "err_invalid_username";
            case PlayFabErrorCode.ConnectionError:
            case PlayFabErrorCode.ServiceUnavailable:
                return "err_no_connection";
            default:
                return null;
        }
    }
}

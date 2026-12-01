using System.Text.RegularExpressions;
using UnityEngine.Localization.Settings;

public static class AuthValidator
{
    private const string TableName = "MainTable";
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 20;
    private const int MinPasswordLength = 6;

    private static readonly Regex EmailRegex = new Regex(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public static bool TryValidateEmail(string email, out string error)
    {
        error = EmailRegex.IsMatch(email ?? string.Empty) ? null : Localize("err_invalid_email");
        return error == null;
    }

    public static bool TryValidateSignIn(string email, string password, out string error)
    {
        if (!TryValidateEmail(email, out error)) return false;

        error = string.IsNullOrEmpty(password) ? Localize("err_empty_password") : null;
        return error == null;
    }

    public static bool TryValidateSignUp(string username, string email, string password, out string error)
    {
        if (string.IsNullOrWhiteSpace(username) ||
            username.Length < MinUsernameLength ||
            username.Length > MaxUsernameLength)
        {
            error = Localize("err_username_length");
            return false;
        }

        if (!TryValidateEmail(email, out error)) return false;

        error = string.IsNullOrEmpty(password) || password.Length < MinPasswordLength
            ? Localize("err_password_length")
            : null;
        return error == null;
    }

    private static string Localize(string key)
        => LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key);
}

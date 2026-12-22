using System;
using UnityEngine;

public static class PlayerProfileStore
{
    public const int AvatarCount = 3;
    public const int NoAvatar = -1;

    private const string AvatarKey = "profile.avatar";
    public const int DefaultAvatar = 0;
    private const string WinsKey = "profile.wins";
    private const string AvatarsFolder = "Avatars/";

    private static readonly Sprite[] cachedAvatars = new Sprite[AvatarCount];
    private static Sprite cachedPlaceholder;

    public static event Action Changed;

    public static int AvatarIndex
    {
        get
        {
            int index = PlayerPrefs.GetInt(AvatarKey, DefaultAvatar);
            return index >= 0 && index < AvatarCount ? index : DefaultAvatar;
        }
        set
        {
            int clamped = value >= 0 && value < AvatarCount ? value : NoAvatar;
            if (clamped == AvatarIndex) return;
            PlayerPrefs.SetInt(AvatarKey, clamped);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static int Wins => Mathf.Max(0, PlayerPrefs.GetInt(WinsKey, 0));

    public static void AddWin()
    {
        PlayerPrefs.SetInt(WinsKey, Wins + 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static Sprite GetAvatarSprite(int index)
    {
        if (index < 0 || index >= AvatarCount)
        {
            if (cachedPlaceholder == null)
                cachedPlaceholder = Resources.Load<Sprite>(AvatarsFolder + "Placeholder");
            return cachedPlaceholder;
        }

        if (cachedAvatars[index] == null)
            cachedAvatars[index] = Resources.Load<Sprite>(AvatarsFolder + "PFP" + (index + 1));

        return cachedAvatars[index];
    }
}

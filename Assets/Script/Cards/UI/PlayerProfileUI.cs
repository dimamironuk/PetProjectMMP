using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerProfileUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nicknameText;
    [SerializeField] private TextMeshProUGUI trophiesText;
    [SerializeField] private Image avatarImage;

    public void SetAvatar(int avatarIndex)
    {
        if (avatarImage == null)
        {
            Transform avatar = transform.Find("Avatar");
            if (avatar != null) avatarImage = avatar.GetComponent<Image>();
        }

        Sprite sprite = PlayerProfileStore.GetAvatarSprite(avatarIndex);
        if (avatarImage != null && sprite != null)
        {
            avatarImage.sprite = sprite;
            avatarImage.preserveAspect = true;
        }
    }

    public void UpdateProfile(string nickname, int trophies)
    {
        if (nicknameText != null) nicknameText.text = nickname;
        if (trophiesText != null) trophiesText.text = trophies.ToString();
    }
}

using TMPro;
using UnityEngine;

public class PlayerProfileUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nicknameText;
    [SerializeField] private TextMeshProUGUI trophiesText;

    public void UpdateProfile(string nickname, int trophies)
    {
        if (nicknameText != null) nicknameText.text = nickname;
        if (trophiesText != null) trophiesText.text = trophies.ToString();
    }
}

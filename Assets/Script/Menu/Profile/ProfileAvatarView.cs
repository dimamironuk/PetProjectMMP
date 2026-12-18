using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ProfileAvatarView : MonoBehaviour
{
    private Image image;

    private void OnEnable()
    {
        PlayerProfileStore.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        PlayerProfileStore.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (image == null) image = GetComponent<Image>();

        Sprite sprite = PlayerProfileStore.GetAvatarSprite(PlayerProfileStore.AvatarIndex);
        if (sprite != null)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
        }
    }
}

using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public abstract class AuthPanelBase : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField, Min(0f)] private float fadeDuration = 0.25f;

    private CanvasGroup canvasGroup;

    private CanvasGroup Group
    {
        get
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            return canvasGroup;
        }
    }

    public abstract void ClearPassword();

    public void Show()
    {
        gameObject.SetActive(true);
        SetMessage(string.Empty);

        Group.DOKill();
        Group.alpha = 0f;
        Group.interactable = true;
        Group.DOFade(1f, fadeDuration).SetLink(gameObject);
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        Group.DOKill();
        Group.interactable = false;
        Group.DOFade(0f, fadeDuration)
             .SetLink(gameObject)
             .OnComplete(() => gameObject.SetActive(false));
    }

    public void SetBusy(bool isBusy)
    {
        Group.interactable = !isBusy;
    }

    public void SetMessage(string message)
    {
        if (messageText == null) return;

        messageText.transform.DOKill(true);
        messageText.text = message ?? string.Empty;

        if (!string.IsNullOrEmpty(message))
            messageText.transform.DOPunchScale(Vector3.one * 0.1f, 0.3f, 8).SetLink(messageText.gameObject);
    }

    protected static void Subscribe(Button button, UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    protected static void Unsubscribe(Button button, UnityAction action)
    {
        if (button != null) button.onClick.RemoveListener(action);
    }

    protected static string ReadTrimmed(TMP_InputField field)
        => field != null ? field.text.Trim() : string.Empty;

    protected static string ReadRaw(TMP_InputField field)
        => field != null ? field.text : string.Empty;

    protected static void Clear(TMP_InputField field)
    {
        if (field != null) field.text = string.Empty;
    }
}

using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum FortuneWheelRewardType
{
    Coins,
    Tickets
}

[Serializable]
public class FortuneWheelReward
{
    public FortuneWheelRewardType rewardType;
    [Min(1)] public int amount = 5;
    public Sprite icon;
    public string displayName;

    public string GetDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(displayName))
            return displayName;

        return rewardType == FortuneWheelRewardType.Tickets ? "Tickets" : "Coins";
    }
}

public class WheelRewardPopupUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup popupCanvasGroup;
    [SerializeField] private RectTransform popupContent;
    [SerializeField] private Image rewardIcon;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text rewardNameText;
    [SerializeField] private TMP_Text rewardAmountText;
    [SerializeField] private Button closeButton;

    [Header("Animation")]
    [SerializeField] private float animationDuration = 0.35f;
    [SerializeField] private float hiddenScale = 0.65f;

    private Tween fadeTween;
    private Tween scaleTween;

    private void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Hide);

        SetHiddenState();
    }

    public void Show(FortuneWheelReward reward)
    {
        if (reward == null)
            return;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (titleText != null)
            titleText.text = "YOU WON!";

        if (rewardNameText != null)
            rewardNameText.text = reward.GetDisplayName();

        if (rewardAmountText != null)
            rewardAmountText.text = $"+{Mathf.Max(0, reward.amount):N0}";

        if (rewardIcon != null)
        {
            rewardIcon.sprite = reward.icon;
            rewardIcon.gameObject.SetActive(reward.icon != null);
        }

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.DOKill(false);
            popupCanvasGroup.alpha = 0f;
            popupCanvasGroup.interactable = true;
            popupCanvasGroup.blocksRaycasts = true;
            fadeTween = popupCanvasGroup.DOFade(1f, animationDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }

        if (popupContent != null)
        {
            popupContent.DOKill(false);
            popupContent.localScale = Vector3.one * hiddenScale;
            scaleTween = popupContent.DOScale(1f, animationDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }

    public void Hide()
    {
        if (!gameObject.activeSelf)
            return;

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.DOKill(false);
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
            fadeTween = popupCanvasGroup.DOFade(0f, animationDuration).SetEase(Ease.InCubic).SetUpdate(true).SetLink(gameObject);
        }

        if (popupContent != null)
        {
            popupContent.DOKill(false);
            scaleTween = popupContent.DOScale(hiddenScale, animationDuration).SetEase(Ease.InBack).SetUpdate(true).SetLink(gameObject);
        }

    }

    public void HideImmediate()
    {
        fadeTween?.Kill(false);
        scaleTween?.Kill(false);

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.alpha = 0f;
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
        }

        if (popupContent != null)
            popupContent.localScale = Vector3.one * hiddenScale;

        gameObject.SetActive(false);
    }

    private void SetHiddenState()
    {
        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.alpha = 0f;
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
        }

        if (popupContent != null)
            popupContent.localScale = Vector3.one * hiddenScale;

    }

    private void OnDisable()
    {
        fadeTween?.Kill(false);
        scaleTween?.Kill(false);

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.DOKill(false);
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
        }

        if (popupContent != null)
            popupContent.DOKill(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Hide);

        fadeTween?.Kill(false);
        scaleTween?.Kill(false);
    }
}

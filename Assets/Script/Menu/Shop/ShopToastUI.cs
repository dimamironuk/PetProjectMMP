using DG.Tweening;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class ShopToastUI : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float fadeInDuration = 0.15f;
    [SerializeField] private float visibleDuration = 1.6f;
    [SerializeField] private float fadeOutDuration = 0.35f;

    private CanvasGroup canvasGroup;
    private Sequence sequence;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        HideInstant();
    }

    private void OnDisable()
    {
        HideInstant();
    }

    private void OnDestroy()
    {
        sequence?.Kill();
    }

    public void Show(string message)
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (messageText != null)
            messageText.text = message;

        sequence?.Kill();
        transform.localScale = Vector3.one * 0.92f;

        sequence = DOTween.Sequence()
            .Append(canvasGroup.DOFade(1f, fadeInDuration))
            .Join(transform.DOScale(1f, fadeInDuration).SetEase(Ease.OutBack))
            .AppendInterval(visibleDuration)
            .Append(canvasGroup.DOFade(0f, fadeOutDuration))
            .SetLink(gameObject);
    }

    private void HideInstant()
    {
        sequence?.Kill();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        transform.localScale = Vector3.one;
    }
}

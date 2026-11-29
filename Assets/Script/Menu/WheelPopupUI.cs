using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class WheelPopupUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup popupCanvasGroup;
    [SerializeField] private RectTransform popupContent;
    [SerializeField] private Button spinButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button openWheelButton;

    [Header("Animation Setup")]
    [SerializeField] private float fadeDuration = 0.25f;

    [Header("Components")]
    [SerializeField] private FortuneWheelSpinner spinner;

    private void Awake()
    {
        if (spinButton != null) spinButton.onClick.AddListener(OnSpinClicked);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePopup);
        if (openWheelButton != null) openWheelButton.onClick.AddListener(OpenPopup);

        InitHiddenState();
    }

    private void InitHiddenState()
    {
        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.alpha = 0f;
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        }
    }

    public void OpenPopup()
    {
        gameObject.SetActive(true);
        popupCanvasGroup.DOKill();
        popupCanvasGroup.blocksRaycasts = true;
        popupCanvasGroup.interactable = true;

        if (popupContent != null)
        {
            popupContent.localScale = Vector3.one * 0.7f;
            popupContent.DOScale(1f, fadeDuration).SetEase(Ease.OutBack);
        }

        popupCanvasGroup.DOFade(1f, fadeDuration);
    }

    public void ClosePopup()
    {
        if (spinner != null && spinner.IsSpinning) return; 

        popupCanvasGroup.DOKill();
        popupCanvasGroup.interactable = false;
        popupCanvasGroup.blocksRaycasts = false;

        if (popupContent != null)
        {
            popupContent.DOScale(0.7f, fadeDuration).SetEase(Ease.InBack);
        }

        popupCanvasGroup.DOFade(0f, fadeDuration).OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }

    private void OnSpinClicked()
    {
        if (spinner == null || spinner.IsSpinning) return;

        if (spinButton != null) spinButton.interactable = false;
        if (closeButton != null) closeButton.interactable = false;

        int targetSector = Random.Range(0, 8);

        spinner.SpinToSector(targetSector, () =>
        {
            Debug.Log($"[FortuneWheel] Випав сектор: {targetSector}");

            if (spinButton != null) spinButton.interactable = true;
            if (closeButton != null) closeButton.interactable = true;
        });
    }
}
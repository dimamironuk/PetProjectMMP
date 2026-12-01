using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class TokenRollPopupUI : MonoBehaviour
{
    [Header("UI & Layout")]
    [SerializeField] private CanvasGroup popupCanvasGroup;
    [SerializeField] private Transform rollContainer;
    [SerializeField] private TokenRollItemUI rollItemPrefab;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text timerText;

    [Header("Timer Setup")]
    [SerializeField] private float rollTimeoutSeconds = 12f;

    [Header("Target Destination")]
    [SerializeField] private RectTransform targetTokensContainer;

    public event Action OnRollFinished;

    [InjectOptional] private TokenPool tokenPool;
    [InjectOptional] private MatchNetworkController matchController;

    private readonly List<TokenRollItemUI> spawnedItems = new();
    private bool hasRerolled = false;
    private float currentTimer;
    private bool isTimerRunning;
    private bool phaseStarted;
    private bool finishing;

    private void Update()
    {
        if (matchController != null && matchController.Runner != null)
        {
            if (matchController.CurrentState == MatchState.EnergyRoll)
            {
                if (!phaseStarted)
                {
                    phaseStarted = true;
                    StartRollPhase();
                }
            }
            else
            {
                phaseStarted = false;
            }
        }

        if (!isTimerRunning) return;

        currentTimer -= Time.deltaTime;
        if (timerText != null)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(currentTimer));
            timerText.text = $"{seconds} SEC";
        }

        if (currentTimer <= 0f)
        {
            isTimerRunning = false;
            OnActionButtonClick();
        }
    }

    public void StartRollPhase()
    {
        finishing = false;

        if (tokenPool == null)
        {
            NotifyNetworkEnergyConfirmed();
            OnRollFinished?.Invoke();
            return;
        }

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.alpha = 1f;
            popupCanvasGroup.blocksRaycasts = true;
        }

        hasRerolled = false;
        currentTimer = rollTimeoutSeconds;
        isTimerRunning = true;

        UpdateButtonState();

        var initialTokens = tokenPool.GenerateInitialRoll();
        BuildGrid(initialTokens);
    }

    private void BuildGrid(IReadOnlyList<ElementData> elements)
    {
        if (rollContainer == null || rollItemPrefab == null) return;

        foreach (Transform child in rollContainer) Destroy(child.gameObject);
        spawnedItems.Clear();

        for (int i = 0; i < elements.Count; i++)
        {
            var item = Instantiate(rollItemPrefab, rollContainer);
            item.Setup(i, elements[i], OnTokenSelectionChanged);
            item.AnimateSpawn(i * 0.05f);
            spawnedItems.Add(item);
        }
    }

    private void OnTokenSelectionChanged(TokenRollItemUI item)
    {
        UpdateButtonState();
    }

    private void UpdateButtonState()
    {
        if (buttonText == null) return;

        int selectedCount = GetSelectedIndices().Count;

        if (selectedCount > 0 && !hasRerolled)
        {
            buttonText.text = $"REROLL ({selectedCount})";
        }
        else
        {
            buttonText.text = "CONFIRM";
        }
    }

    public void OnActionButtonClick()
    {
        if (popupCanvasGroup != null && popupCanvasGroup.alpha <= 0f) return;
        if (finishing || tokenPool == null) return;

        isTimerRunning = false;
        List<int> selectedIndices = GetSelectedIndices();

        if (selectedIndices.Count > 0 && !hasRerolled)
        {
            hasRerolled = true;
            if (actionButton != null) actionButton.interactable = false;

            var updatedTokens = tokenPool.RerollSelected(selectedIndices);

            for (int i = 0; i < selectedIndices.Count; i++)
            {
                int index = selectedIndices[i];
                if (index >= 0 && index < spawnedItems.Count)
                {
                    spawnedItems[index].AnimateReroll(updatedTokens[index], i * 0.04f);
                }
            }

            DOVirtual.DelayedCall(0.6f, FinishAndFlyToBar);
        }
        else
        {
            FinishAndFlyToBar();
        }
    }

    private List<int> GetSelectedIndices()
    {
        List<int> list = new();
        foreach (var item in spawnedItems)
            if (item != null && item.IsSelected) list.Add(item.Index);
        return list;
    }

    private void FinishAndFlyToBar()
    {
        if (finishing) return;
        finishing = true;
        isTimerRunning = false;
        if (actionButton != null) actionButton.interactable = false;

        for (int i = 0; i < spawnedItems.Count; i++)
        {
            var item = spawnedItems[i];
            if (item == null) continue;

            Sequence flySeq = DOTween.Sequence();
            flySeq.AppendInterval(i * 0.04f);

            if (targetTokensContainer != null)
            {
                flySeq.Append(item.transform.DOMove(targetTokensContainer.position, 0.35f).SetEase(Ease.InBack));
            }

            flySeq.Join(item.transform.DOScale(Vector3.one * 0.25f, 0.35f));
            flySeq.OnComplete(() => item.gameObject.SetActive(false));
        }

        DOVirtual.DelayedCall(0.45f, () =>
        {
            if (tokenPool != null) tokenPool.ConfirmRoll();

            if (popupCanvasGroup != null)
            {
                popupCanvasGroup.DOFade(0f, 0.2f).OnComplete(() =>
                {
                    popupCanvasGroup.blocksRaycasts = false;
                    if (actionButton != null) actionButton.interactable = true;

                    NotifyNetworkEnergyConfirmed();
                    OnRollFinished?.Invoke();
                });
            }
            else
            {
                if (actionButton != null) actionButton.interactable = true;
                NotifyNetworkEnergyConfirmed();
                OnRollFinished?.Invoke();
            }
        });
    }

    private void NotifyNetworkEnergyConfirmed()
    {
        bool confirmed = false;
        foreach (var state in FindObjectsOfType<NetworkPlayerState>())
        {
            if (state.Object != null && state.Object.HasInputAuthority)
            {
                                state.SetEnergyConfirmed(true);
                confirmed = true;
                break;
            }
        }

        if (!confirmed)
        {
            Debug.LogError("[TokenRollPopupUI] No NetworkPlayerState with input authority found.");
        }
    }
}

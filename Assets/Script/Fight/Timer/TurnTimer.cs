using System;
using TMPro;
using UnityEngine;
using Zenject;

public class TurnTimer : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI minText;
    [SerializeField] private TextMeshProUGUI secText;

    [Inject(Optional = true)] private MatchNetworkController matchController;

    public event Action OnTimerExpired;

    public bool IsRunning { get; private set; }
    public float RemainingTime { get; private set; }

    private Action onComplete;
    private int lastDisplayedSecond = -1;

    private void Update()
    {
        if (matchController != null && matchController.Runner != null)
        {
            if (matchController.CurrentState == MatchState.PlayerTurn)
            {
                float? remaining = matchController.NetworkTurnTimer.RemainingTime(matchController.Runner);
                if (remaining.HasValue)
                {
                    UpdateDisplay(remaining.Value);
                    return;
                }
            }
            ResetDisplay();
            return;
        }

        if (!IsRunning) return;

        RemainingTime -= Time.deltaTime;

        if (RemainingTime <= 0f)
        {
            Expire();
            return;
        }

        UpdateDisplay(RemainingTime);
    }

    public void StartTimer(float durationInSeconds, Action onCompleteCallback = null)
    {
        onComplete = onCompleteCallback;
        RemainingTime = Mathf.Max(0f, durationInSeconds);
        lastDisplayedSecond = -1;

        if (RemainingTime <= 0f)
        {
            Expire();
            return;
        }

        IsRunning = true;
        UpdateDisplay(RemainingTime);
    }

    public void StopTimer()
    {
        IsRunning = false;
        onComplete = null;
    }

    private void Expire()
    {
        RemainingTime = 0f;
        IsRunning = false;
        ResetDisplay();

        Action callback = onComplete;
        onComplete = null;

        OnTimerExpired?.Invoke();
        callback?.Invoke();
    }

    private void UpdateDisplay(float timeToDisplay)
    {
        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(timeToDisplay));
        if (totalSeconds == lastDisplayedSecond) return;
        lastDisplayedSecond = totalSeconds;

        if (minText != null) minText.text = (totalSeconds / 60).ToString("00");
        if (secText != null) secText.text = (totalSeconds % 60).ToString("00");
    }

    private void ResetDisplay()
    {
        if (lastDisplayedSecond == 0) return;
        lastDisplayedSecond = 0;

        if (minText != null) minText.text = "00";
        if (secText != null) secText.text = "00";
    }
}

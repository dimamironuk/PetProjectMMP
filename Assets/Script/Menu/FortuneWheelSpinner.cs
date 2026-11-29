using System;
using DG.Tweening;
using UnityEngine;

public class FortuneWheelSpinner : MonoBehaviour
{
    [Header("Wheel Setup")]
    [SerializeField] private RectTransform wheelTransform;
    [SerializeField] private int totalSectors = 8;
    [SerializeField] private float spinDuration = 6f;
    [SerializeField] private int fullRotations = 8;
    [SerializeField] private Ease spinEase = Ease.OutQuart;
    [SerializeField] private float pointerAngle = 90f;
    [SerializeField] private float sectorZeroCenterAngle = 90f;
    [SerializeField] private float landingRandomOffset = 7f;

    [Header("Pointer Feedback")]
    [SerializeField] private RectTransform pointerTransform;
    [SerializeField] private float pointerPunchAngle = 12f;
    [SerializeField] private float pointerPunchDuration = 0.12f;

    private bool isSpinning;
    private Tween spinTween;
    private Tween pointerTween;
    private float lastWheelAngle;
    private float tickAngleAccumulator;

    public bool IsSpinning => isSpinning;
    public int TotalSectors => Mathf.Max(1, totalSectors);

    public bool SpinToSector(int sectorIndex, Action onComplete = null)
    {
        if (isSpinning || wheelTransform == null || totalSectors <= 0)
            return false;

        sectorIndex = Mathf.Clamp(sectorIndex, 0, totalSectors - 1);
        isSpinning = true;
        tickAngleAccumulator = 0f;
        lastWheelAngle = wheelTransform.localEulerAngles.z;

        spinTween?.Kill(false);
        pointerTween?.Kill(false);

        float sectorAngle = 360f / totalSectors;
        float sectorCenterAngle = sectorZeroCenterAngle - sectorIndex * sectorAngle;
        float randomOffset = UnityEngine.Random.Range(-landingRandomOffset, landingRandomOffset);
        float requiredWheelAngle = Mathf.Repeat(pointerAngle - sectorCenterAngle + randomOffset, 360f);
        float currentWheelAngle = wheelTransform.localEulerAngles.z;
        float clockwiseDelta = Mathf.Repeat(currentWheelAngle - requiredWheelAngle, 360f);
        float totalClockwiseRotation = fullRotations * 360f + clockwiseDelta;
        float targetAngle = currentWheelAngle - totalClockwiseRotation;
        bool completed = false;

        spinTween = wheelTransform
            .DORotate(new Vector3(0f, 0f, targetAngle), spinDuration, RotateMode.FastBeyond360)
            .SetEase(spinEase)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnUpdate(UpdatePointerFeedback)
            .OnComplete(() =>
            {
                completed = true;
                wheelTransform.localRotation = Quaternion.Euler(0f, 0f, requiredWheelAngle);
                isSpinning = false;
                onComplete?.Invoke();
            })
            .OnKill(() =>
            {
                if (!completed)
                    isSpinning = false;
            });

        return true;
    }

    private void UpdatePointerFeedback()
    {
        if (wheelTransform == null || pointerTransform == null)
            return;

        float currentAngle = wheelTransform.localEulerAngles.z;
        tickAngleAccumulator += Mathf.Abs(Mathf.DeltaAngle(lastWheelAngle, currentAngle));
        lastWheelAngle = currentAngle;

        float sectorAngle = 360f / Mathf.Max(1, totalSectors);
        while (tickAngleAccumulator >= sectorAngle)
        {
            tickAngleAccumulator -= sectorAngle;
            pointerTween?.Kill(false);
            pointerTransform.localRotation = Quaternion.identity;
            pointerTween = pointerTransform
                .DOPunchRotation(new Vector3(0f, 0f, -pointerPunchAngle), pointerPunchDuration, 7, 0.65f)
                .SetUpdate(true)
                .SetLink(pointerTransform.gameObject);
        }
    }

    private void OnDisable()
    {
        spinTween?.Kill(false);
        pointerTween?.Kill(false);
        isSpinning = false;
    }

    private void OnDestroy()
    {
        spinTween?.Kill(false);
        pointerTween?.Kill(false);
    }
}

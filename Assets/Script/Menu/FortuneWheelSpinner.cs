using System;
using DG.Tweening;
using UnityEngine;

public class FortuneWheelSpinner : MonoBehaviour
{
    [Header("Wheel Setup")]
    [SerializeField] private RectTransform wheelTransform;
    [SerializeField] private int totalSectors = 8;
    [SerializeField] private float spinDuration = 4.5f;
    [SerializeField] private int fullRotations = 6;
    [SerializeField] private Ease spinEase = Ease.OutQuart; 

    private bool isSpinning;
    private Tween spinTween;

    public bool IsSpinning => isSpinning;

    public void SpinToSector(int sectorIndex, Action onComplete = null)
    {
        if (isSpinning || wheelTransform == null) return;

        isSpinning = true;
        sectorIndex = Mathf.Clamp(sectorIndex, 0, totalSectors - 1);

        float sectorAngle = 360f / totalSectors; 

        float targetAngle = sectorIndex * sectorAngle;
        float randomOffset = UnityEngine.Random.Range(-sectorAngle * 0.3f, sectorAngle * 0.3f);

        float totalRotation = (fullRotations * 360f) + targetAngle + randomOffset;

        wheelTransform.localRotation = Quaternion.identity;

        spinTween?.Kill();
        spinTween = wheelTransform.DORotate(new Vector3(0, 0, -totalRotation), spinDuration, RotateMode.FastBeyond360)
            .SetEase(spinEase)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                isSpinning = false;
                onComplete?.Invoke();
            });
    }

    private void OnDestroy()
    {
        spinTween?.Kill();
    }
}
using DG.Tweening;
using UnityEngine;

public class SearchIconAnimator : MonoBehaviour
{
    [SerializeField] private RectTransform searchIcon;
    [SerializeField] private float figureWidth = 70f;
    [SerializeField] private float figureHeight = 35f;
    [SerializeField] private float loopDuration = 2.5f;
    [SerializeField] private float tilt = 8f;

    private Vector2 iconBasePosition;
    private Tween animationTween;

    private void Awake()
    {
        if (searchIcon != null) iconBasePosition = searchIcon.anchoredPosition;
    }

    public void SetActive(bool visible)
    {
        if (searchIcon == null) return;

        animationTween?.Kill();
        searchIcon.localRotation = Quaternion.identity;
        searchIcon.anchoredPosition = iconBasePosition;
        searchIcon.gameObject.SetActive(visible);

        if (!visible) return;

        animationTween = DOVirtual.Float(0f, Mathf.PI * 2f, loopDuration, MoveAlongFigureEight)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Restart)
            .SetLink(gameObject);
    }

    private void MoveAlongFigureEight(float t)
    {
        float x = Mathf.Sin(t) * figureWidth;
        float y = Mathf.Sin(2f * t) * figureHeight;
        searchIcon.anchoredPosition = iconBasePosition + new Vector2(x, y);
        searchIcon.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(t) * tilt);
    }

    private void OnDestroy()
    {
        animationTween?.Kill();
    }
}

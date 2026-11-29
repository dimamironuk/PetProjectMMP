using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterUnitView : MonoBehaviour
{
    [SerializeField] private CharacterUnit unit;
    [SerializeField] private RectTransform visualContainer;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Image portrait;

    [Header("Element & Cost UI")]
    [SerializeField] private Image elementIcon;
    [SerializeField] private TMP_Text costText;

    [Header("Genshin Active Elevation")]
    [SerializeField] private float activeOffsetY = 35f;
    [SerializeField] private float activeScale = 1.06f;
    [SerializeField] private float activeAnimDuration = 0.25f;

    private float lastHp = -1f;
    private Vector2 baseAnchoredPosition;
    private bool isCurrentActive;
    private bool isDead;

    private void Awake()
    {
        if (visualContainer != null)
            baseAnchoredPosition = visualContainer.anchoredPosition;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (unit != null)
        {
            BindUnit(unit);
        }
    }

    private void OnDisable()
    {
        UnbindUnit();

        if (visualContainer != null) visualContainer.DOKill();
        if (canvasGroup != null) canvasGroup.DOKill();
    }

    public void BindUnit(CharacterUnit targetUnit)
    {
        UnbindUnit();

        unit = targetUnit;
        if (unit == null) return;

        unit.Initialized += OnInitialized;
        unit.HpChanged += OnHpChanged;

        if (unit.Data != null)
        {
            OnInitialized(unit.Data);
        }
    }

    private void UnbindUnit()
    {
        if (unit != null)
        {
            unit.Initialized -= OnInitialized;
            unit.HpChanged -= OnHpChanged;
        }
    }

    private void OnInitialized(CharacterCardData data)
    {
        if (data == null) return;

        isDead = false;
        lastHp = unit != null ? unit.CurrentHp : data.MaxHp;

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
            canvasGroup.gameObject.SetActive(true);
        }

        if (visualContainer != null)
        {
            visualContainer.DOKill();
            visualContainer.localScale = Vector3.one;
            visualContainer.anchoredPosition = baseAnchoredPosition;
            visualContainer.gameObject.SetActive(true);
        }

        if (nameText != null) nameText.text = data.CardName;
        if (portrait != null)
        {
            portrait.sprite = data.Icon;
            portrait.color = Color.white;
        }

        if (elementIcon != null)
        {
            if (data.Element != null && data.Element.elementIcon != null)
            {
                elementIcon.sprite = data.Element.elementIcon;
                elementIcon.gameObject.SetActive(true);
            }
            else
            {
                elementIcon.gameObject.SetActive(false);
            }
        }

        if (costText != null)
        {
            int costValue = (data.Abilities != null && data.Abilities.Count > 0)
                ? data.Abilities[0].Cost.Total
                : data.Cost.Total;
            costText.text = costValue.ToString();
        }

        if (hpText != null && unit != null)
            hpText.text = Mathf.CeilToInt(unit.CurrentHp).ToString();
    }

    private void OnHpChanged(float current, float max)
    {
        if (hpText != null) hpText.text = Mathf.Max(0, Mathf.CeilToInt(current)).ToString();

        if (lastHp > current && current > 0)
        {
            PlayHitAnimation();
        }

        if (current <= 0 && !isDead)
        {
            PlayDeathAnimation();
        }

        lastHp = current;
    }

    public void PlayAttackAnimation()
    {
        if (visualContainer == null || isDead) return;

        visualContainer.DOComplete();
        Sequence seq = DOTween.Sequence();
        seq.Append(visualContainer.DOAnchorPosY(baseAnchoredPosition.y + (isCurrentActive ? activeOffsetY : 0f) + 45f, 0.12f).SetEase(Ease.OutCubic));
        seq.Append(visualContainer.DOAnchorPosY(baseAnchoredPosition.y + (isCurrentActive ? activeOffsetY : 0f), 0.15f).SetEase(Ease.InCubic));
    }

    public void PlayHitAnimation()
    {
        if (visualContainer == null || isDead) return;

        visualContainer.DOComplete();
        visualContainer.DOShakeAnchorPos(0.35f, 16f, 22);

        if (portrait != null)
        {
            portrait.DOKill();
            portrait.DOColor(Color.red, 0.12f).OnComplete(() => portrait.DOColor(Color.white, 0.2f));
        }
    }

    public void PlayDeathAnimation()
    {
        if (isDead) return;
        isDead = true;

        if (visualContainer != null)
        {
            visualContainer.DOKill();
            visualContainer.DOScale(Vector3.zero, 0.45f).SetEase(Ease.InBack);
        }

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.DOFade(0f, 0.45f).OnComplete(() =>
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
                gameObject.SetActive(false);
            });
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public void SetActiveState(bool isActive, float direction = 1f, bool animate = true)
    {
        if (isCurrentActive == isActive || visualContainer == null || isDead) return;
        isCurrentActive = isActive;

        Vector2 targetPosition = baseAnchoredPosition;
        if (isActive) targetPosition.y += activeOffsetY * Mathf.Sign(direction);

        float targetScale = isActive ? activeScale : 1f;

        visualContainer.DOKill();

        if (!animate)
        {
            visualContainer.anchoredPosition = targetPosition;
            visualContainer.localScale = Vector3.one * targetScale;
            return;
        }

        visualContainer.DOAnchorPos(targetPosition, activeAnimDuration).SetEase(Ease.OutBack);
        visualContainer.DOScale(targetScale, activeAnimDuration).SetEase(Ease.OutBack);
    }
}
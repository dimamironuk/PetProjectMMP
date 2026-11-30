using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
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

    [Header("Combat Feedback Sprites")]
    [SerializeField] private Sprite damagePopupSprite;
    [SerializeField] private Sprite shieldPopupSprite;
    [SerializeField, FormerlySerializedAs("shieldBadgeSprite")] private Sprite shieldedPortraitSprite;

    [Header("Damage Feedback")]
    [SerializeField] private Vector2 damagePopupSize = new Vector2(88f, 88f);
    [SerializeField, Min(0.1f)] private float damagePopupDuration = 0.85f;

    [Header("Shield Feedback")]
    [SerializeField] private Vector2 shieldPopupSize = new Vector2(88f, 88f);
    [SerializeField, Min(0.1f)] private float shieldPopupDuration = 0.85f;
    [SerializeField, Range(0f, 1f)] private float fallbackShieldOverlayAlpha = 0.36f;
    [SerializeField, Range(0f, 1f)] private float shieldGlowMinFactor = 0.5f;
    [SerializeField, Min(0.1f)] private float shieldGlowPeriod = 0.9f;
    [SerializeField, Min(0.05f)] private float shieldFadeDuration = 0.22f;

    [Header("Healing Feedback")]
    [SerializeField, FormerlySerializedAs("healingParticlePrefab")] private ParticleSystem healParticles;

    [Header("Death")]
    [SerializeField, Min(0f)] private float deathDelay = 0.5f;

    [Header("Active Character Elevation")]
    [SerializeField] private float activeOffsetY = 35f;
    [SerializeField] private float activeScale = 1.06f;
    [SerializeField] private float activeAnimDuration = 0.25f;

    private Vector2 baseAnchoredPosition;
    private Sequence motionSequence;
    private bool isCurrentActive;
    private bool isDead;
    private bool visualInitialized;
    private float lastHp;
    private float lastShield;
    private Sprite basePortraitSprite;
    private Color hpTextBaseColor = Color.white;
    private Vector3 hpTextBaseScale = Vector3.one;
    private Image shieldOverlay;
    private static Sprite generatedDamageSprite;
    private static Sprite generatedShieldOverlaySprite;
    private static Sprite generatedShieldIconSprite;

    private void Awake()
    {
        if (visualContainer != null)
            baseAnchoredPosition = visualContainer.anchoredPosition;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        EnsureHpText();

        if (hpText != null)
        {
            hpTextBaseColor = hpText.color;
            hpTextBaseScale = hpText.rectTransform.localScale;
        }

        if (portrait != null)
            portrait.raycastTarget = true;

        EnsureFeedbackVisuals();
    }

    private void EnsureHpText()
    {
        if (hpText != null)
        {
            if (!hpText.gameObject.activeSelf)
                hpText.gameObject.SetActive(true);

            hpText.raycastTarget = false;
            hpText.transform.SetAsLastSibling();
            return;
        }

        RectTransform parent = visualContainer != null
            ? visualContainer
            : portrait != null ? portrait.rectTransform : transform as RectTransform;
        if (parent == null)
            return;

        Transform existing = parent.Find("RuntimeHpText");
        if (existing != null)
            hpText = existing.GetComponent<TMP_Text>();

        if (hpText == null)
            hpText = CreateText("RuntimeHpText", parent);

        RectTransform rect = hpText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(96f, 44f);
        rect.anchoredPosition = new Vector2(0f, 6f);
        hpText.alignment = TextAlignmentOptions.Center;
        hpText.fontSize = 30f;
        hpText.fontStyle = FontStyles.Bold;
        hpText.color = new Color(1f, 0.93f, 0.72f, 1f);
        hpText.outlineWidth = 0.3f;
        hpText.outlineColor = new Color(0.24f, 0.015f, 0.025f, 1f);
        hpText.raycastTarget = false;
        hpText.transform.SetAsLastSibling();
    }

    private void OnEnable()
    {
        if (unit != null)
            BindUnit(unit);
    }

    private void OnDisable()
    {
        UnbindUnit();
        KillViewTweens();
    }

    public void BindUnit(CharacterUnit targetUnit)
    {
        UnbindUnit();
        unit = targetUnit;
        if (unit == null)
            return;

        unit.Initialized += OnInitialized;
        unit.HpChanged += OnHpChanged;
        unit.ShieldChanged += OnShieldChanged;
        unit.DamageReceived += OnDamageReceived;

        if (unit.Data == null)
            return;

        if (!visualInitialized || basePortraitSprite != unit.Data.Icon)
        {
            OnInitialized(unit.Data);
            OnHpChanged(unit.CurrentHp, unit.MaxHp);
            OnShieldChanged(unit.CurrentShield);
            return;
        }

        RestoreVisualState();
    }

    private void RestoreVisualState()
    {
        lastHp = unit.CurrentHp;
        UpdateHpText(unit.CurrentHp, unit.MaxHp);
        RefreshShieldVisual(unit.CurrentShield, false);

        if (!unit.IsAlive)
        {
            SnapDead();
            return;
        }

        if (visualContainer != null)
        {
            KillMotion();
            visualContainer.anchoredPosition = GetRestingPosition();
            visualContainer.localScale = Vector3.one * (isCurrentActive ? activeScale : 1f);
        }
    }

    private void SnapDead()
    {
        isDead = true;

        if (shieldOverlay != null)
        {
            shieldOverlay.DOKill();
            shieldOverlay.color = new Color(1f, 1f, 1f, 0f);
            shieldOverlay.gameObject.SetActive(false);
        }

        if (visualContainer != null)
        {
            KillMotion();
            visualContainer.localScale = Vector3.zero;
        }

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }

    private void UnbindUnit()
    {
        if (unit == null)
            return;

        unit.Initialized -= OnInitialized;
        unit.HpChanged -= OnHpChanged;
        unit.ShieldChanged -= OnShieldChanged;
        unit.DamageReceived -= OnDamageReceived;
    }

    private void OnInitialized(CharacterCardData data)
    {
        if (data == null)
            return;

        isDead = false;
        isCurrentActive = false;
        visualInitialized = true;
        lastHp = unit != null ? unit.CurrentHp : data.MaxHp;
        lastShield = 0f;
        basePortraitSprite = data.Icon;
        EnsureFeedbackVisuals();
        StopHealParticles();

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
            if (!canvasGroup.gameObject.activeSelf)
                canvasGroup.gameObject.SetActive(true);
        }

        if (visualContainer != null)
        {
            KillMotion();
            visualContainer.localScale = Vector3.one;
            visualContainer.anchoredPosition = baseAnchoredPosition;
            if (!visualContainer.gameObject.activeSelf)
                visualContainer.gameObject.SetActive(true);
        }

        if (nameText != null)
            nameText.text = data.CardName;

        if (hpText != null)
        {
            hpText.DOKill(false);
            hpText.rectTransform.DOKill(false);
            hpText.color = hpTextBaseColor;
            hpText.rectTransform.localScale = hpTextBaseScale;
        }

        if (portrait != null)
        {
            portrait.sprite = basePortraitSprite;
            portrait.color = Color.white;
            portrait.raycastTarget = true;
        }

        ApplyCostUi(data.Ability != null ? data.Ability.Cost : data.Cost);

        UpdateHpText(unit != null ? unit.CurrentHp : data.MaxHp, unit != null ? unit.MaxHp : data.MaxHp);
        RefreshShieldVisual(unit != null ? unit.CurrentShield : 0f, false);
    }

    private void ApplyCostUi(CardCost cost)
    {
        bool hasElementCost = cost.elementAmount > 0;
        bool hasGenericCost = cost.genericAmount > 0;
        Sprite costSprite = hasElementCost && cost.element != null ? cost.element.elementIcon : null;

        if (elementIcon != null)
        {
            elementIcon.sprite = costSprite;
            elementIcon.gameObject.SetActive(costSprite != null);
        }

        if (costText == null)
            return;

        if (hasElementCost && hasGenericCost)
            costText.text = cost.elementAmount.ToString(CultureInfo.InvariantCulture) + "+" + cost.genericAmount.ToString(CultureInfo.InvariantCulture);
        else
            costText.text = (hasElementCost ? cost.elementAmount : cost.genericAmount).ToString(CultureInfo.InvariantCulture);
    }

    private void OnHpChanged(float current, float max)
    {
        bool healed = current > lastHp + 0.001f && !isDead;
        lastHp = current;

        UpdateHpText(current, max);

        if (healed)
        {
            PlayHealParticles();
            FlashHpText(new Color(0.62f, 1f, 0.72f, 1f), 0.55f, 0.12f, 0.28f);
        }

        if (current <= 0f && !isDead)
            PlayDeathAnimation();
    }

    private void UpdateHpText(float current, float max)
    {
        if (hpText != null)
            hpText.text = FormatValue(current);
    }

    private void FlashHpText(Color flashColor, float colorDuration, float punch, float punchDuration)
    {
        if (hpText == null)
            return;

        hpText.DOKill(false);
        hpText.rectTransform.DOKill(false);
        hpText.color = flashColor;
        hpText.rectTransform.localScale = hpTextBaseScale;
        hpText.DOColor(hpTextBaseColor, colorDuration).SetEase(Ease.OutCubic).SetUpdate(true);
        hpText.rectTransform.DOPunchScale(Vector3.one * punch, punchDuration, 5, 0.65f).SetUpdate(true).OnComplete(() =>
        {
            if (hpText != null)
                hpText.rectTransform.localScale = hpTextBaseScale;
        });
    }

    private void OnShieldChanged(float currentShield)
    {
        RefreshShieldVisual(currentShield, true);
    }

    private void RefreshShieldVisual(float currentShield, bool animate)
    {
        EnsureFeedbackVisuals();
        if (shieldOverlay == null)
            return;

        float gained = currentShield - lastShield;
        lastShield = currentShield;

        if (animate && gained > 0.001f && !isDead)
            ShowShieldPopup(gained);

        shieldOverlay.DOKill();

        if (currentShield > 0.01f)
            ShowShieldGlow(animate);
        else
            HideShieldGlow(animate);
    }

    private void ShowShieldGlow(bool animate)
    {
        float peak = shieldedPortraitSprite != null ? 1f : fallbackShieldOverlayAlpha;
        float low = peak * shieldGlowMinFactor;

        shieldOverlay.sprite = shieldedPortraitSprite != null ? shieldedPortraitSprite : GetGeneratedShieldOverlaySprite();
        shieldOverlay.gameObject.SetActive(true);

        if (!animate)
        {
            shieldOverlay.color = new Color(1f, 1f, 1f, peak);
            StartShieldPulse(low);
            return;
        }

        shieldOverlay.DOFade(peak, shieldFadeDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .SetLink(shieldOverlay.gameObject)
            .OnComplete(() => StartShieldPulse(low));
    }

    private void StartShieldPulse(float lowAlpha)
    {
        if (shieldOverlay == null || isDead || !shieldOverlay.gameObject.activeInHierarchy)
            return;

        shieldOverlay.DOFade(lowAlpha, shieldGlowPeriod * 0.5f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(shieldOverlay.gameObject);
    }

    private void HideShieldGlow(bool animate)
    {
        if (!shieldOverlay.gameObject.activeSelf)
            return;

        if (!animate)
        {
            shieldOverlay.color = new Color(1f, 1f, 1f, 0f);
            shieldOverlay.gameObject.SetActive(false);
            return;
        }

        shieldOverlay.DOFade(0f, shieldFadeDuration)
            .SetEase(Ease.InCubic)
            .SetUpdate(true)
            .SetLink(shieldOverlay.gameObject)
            .OnComplete(() =>
            {
                if (shieldOverlay != null && (unit == null || unit.CurrentShield <= 0.01f))
                    shieldOverlay.gameObject.SetActive(false);
            });
    }

    private void OnDamageReceived(float totalDamage, float shieldAbsorbed, float healthDamage)
    {
        if (totalDamage <= 0.001f)
            return;

        if (!isDead)
            PlayHitAnimation();

        ShowDamagePopup(totalDamage);

        if (healthDamage > 0.001f)
            FlashHpText(new Color(1f, 0.36f, 0.32f, 1f), 0.48f, 0.14f, 0.24f);
    }

    public void PlayAttackAnimation(System.Action onImpact = null)
    {
        onImpact?.Invoke();

        if (visualContainer == null || isDead || !gameObject.activeInHierarchy)
            return;

        KillMotion();
        Vector2 resting = GetRestingPosition();
        float restingScale = isCurrentActive ? activeScale : 1f;
        visualContainer.anchoredPosition = resting;

        motionSequence = DOTween.Sequence().SetUpdate(true).SetLink(visualContainer.gameObject);
        motionSequence.Append(visualContainer.DOAnchorPosY(resting.y + 34f, 0.09f).SetEase(Ease.OutCubic));
        motionSequence.Join(visualContainer.DOScale(restingScale * 1.05f, 0.09f).SetEase(Ease.OutCubic));
        motionSequence.Append(visualContainer.DOAnchorPosY(resting.y, 0.16f).SetEase(Ease.InCubic));
        motionSequence.Join(visualContainer.DOScale(restingScale, 0.16f).SetEase(Ease.OutCubic));
        motionSequence.OnComplete(() =>
        {
            motionSequence = null;
            if (visualContainer != null)
            {
                visualContainer.anchoredPosition = GetRestingPosition();
                visualContainer.localScale = Vector3.one * (isCurrentActive ? activeScale : 1f);
            }
        });
    }

    private void KillMotion()
    {
        if (motionSequence != null && motionSequence.IsActive())
            motionSequence.Kill(false);

        motionSequence = null;

        if (visualContainer != null)
            visualContainer.DOKill(false);
    }

    public void PlayHitAnimation()
    {
        if (visualContainer == null || isDead)
            return;

        KillMotion();
        visualContainer.anchoredPosition = GetRestingPosition();
        visualContainer.localScale = Vector3.one * (isCurrentActive ? activeScale : 1f);
        visualContainer.DOShakeAnchorPos(0.3f, new Vector2(12f, 8f), 20, 90f, false, true)
            .SetUpdate(true)
            .SetLink(visualContainer.gameObject)
            .OnComplete(() =>
            {
                if (visualContainer != null && !isDead)
                    visualContainer.anchoredPosition = GetRestingPosition();
            });

        if (portrait != null)
        {
            portrait.DOKill();
            portrait.DOColor(new Color(1f, 0.48f, 0.42f, 1f), 0.1f)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (portrait != null)
                        portrait.DOColor(Color.white, 0.22f).SetUpdate(true);
                });
        }
    }

    public void PlayDeathAnimation()
    {
        if (isDead)
            return;

        isDead = true;

        if (shieldOverlay != null)
        {
            shieldOverlay.DOKill();
            shieldOverlay.DOFade(0f, 0.16f).SetUpdate(true);
        }

        if (visualContainer != null)
        {
            KillMotion();
            visualContainer.DOScale(Vector3.zero, 0.48f).SetDelay(deathDelay).SetEase(Ease.InBack).SetUpdate(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            canvasGroup.DOFade(0f, 0.48f).SetDelay(deathDelay).SetEase(Ease.InCubic).SetUpdate(true).OnComplete(() =>
            {
                if (gameObject != null)
                    gameObject.SetActive(false);
            });
        }
        else
        {
            DOVirtual.DelayedCall(0.48f + deathDelay, () =>
            {
                if (gameObject != null)
                    gameObject.SetActive(false);
            }).SetUpdate(true).SetLink(gameObject);
        }
    }

    public void SetActiveState(bool isActive, float direction = 1f, bool animate = true)
    {
        if (isCurrentActive == isActive || visualContainer == null || isDead)
            return;

        isCurrentActive = isActive;
        Vector2 targetPosition = GetRestingPosition();
        if (isActive)
            targetPosition.y += activeOffsetY * Mathf.Sign(direction == 0f ? 1f : direction);

        float targetScale = isActive ? activeScale : 1f;
        KillMotion();

        if (!animate)
        {
            visualContainer.anchoredPosition = targetPosition;
            visualContainer.localScale = Vector3.one * targetScale;
            return;
        }

        visualContainer.DOAnchorPos(targetPosition, activeAnimDuration).SetEase(Ease.OutBack).SetUpdate(true);
        visualContainer.DOScale(targetScale, activeAnimDuration).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private Vector2 GetRestingPosition()
    {
        Vector2 position = baseAnchoredPosition;
        if (isCurrentActive)
            position.y += activeOffsetY;
        return position;
    }

    private RectTransform GetFeedbackParent()
    {
        return portrait != null ? portrait.rectTransform : visualContainer;
    }

    private void EnsureFeedbackVisuals()
    {
        if (portrait == null)
            return;

        RectTransform parent = portrait.rectTransform;

        if (shieldOverlay == null)
        {
            Transform existing = parent.Find("RuntimeShieldOverlay");
            if (existing != null)
                shieldOverlay = existing.GetComponent<Image>();

            if (shieldOverlay == null)
                shieldOverlay = CreateImage("RuntimeShieldOverlay", parent, shieldedPortraitSprite != null ? shieldedPortraitSprite : GetGeneratedShieldOverlaySprite());

            RectTransform overlayRect = shieldOverlay.rectTransform;
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.pivot = new Vector2(0.5f, 0.5f);
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlayRect.localScale = Vector3.one;
            shieldOverlay.preserveAspect = false;
            shieldOverlay.raycastTarget = false;
            shieldOverlay.color = new Color(1f, 1f, 1f, 0f);
            shieldOverlay.gameObject.SetActive(false);
        }

        if (shieldedPortraitSprite != null)
            shieldOverlay.sprite = shieldedPortraitSprite;
        else if (shieldOverlay.sprite == null)
            shieldOverlay.sprite = GetGeneratedShieldOverlaySprite();
    }

    private void ShowDamagePopup(float amount)
    {
        ShowCenterPopup(
            "DamagePopup",
            damagePopupSprite != null ? damagePopupSprite : GetGeneratedDamageSprite(),
            damagePopupSize,
            "-" + FormatValue(amount),
            Color.white,
            new Color(1f, 0.88f, 0.82f, 1f),
            new Color(0.28f, 0.015f, 0.025f, 1f),
            34f,
            damagePopupDuration);
    }

    private void ShowShieldPopup(float amount)
    {
        ShowCenterPopup(
            "ShieldPopup",
            shieldPopupSprite != null ? shieldPopupSprite : GetGeneratedShieldIconSprite(),
            shieldPopupSize,
            "+" + FormatValue(amount),
            Color.white,
            new Color(0.88f, 0.96f, 1f, 1f),
            new Color(0.02f, 0.08f, 0.22f, 1f),
            30f,
            shieldPopupDuration);
    }

    private void ShowCenterPopup(
        string objectName,
        Sprite sprite,
        Vector2 size,
        string value,
        Color iconColor,
        Color textColor,
        Color outlineColor,
        float fontSize,
        float duration)
    {
        RectTransform parent = GetFeedbackParent();
        if (parent == null)
            return;

        GameObject popup = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        popup.transform.SetParent(parent, false);
        popup.transform.SetAsLastSibling();

        Image icon = popup.GetComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.color = iconColor;

        CanvasGroup group = popup.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        RectTransform rect = popup.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * 0.6f;

        TMP_Text label = CreateText("Value", rect);
        StretchToParent(label.rectTransform);
        label.text = value;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = textColor;
        label.outlineWidth = 0.3f;
        label.outlineColor = outlineColor;
        label.raycastTarget = false;

        float fadeIn = duration * 0.24f;
        float fadeOut = duration * 0.3f;
        float hold = Mathf.Max(0f, duration - fadeIn - fadeOut);

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(popup);
        sequence.Append(group.DOFade(1f, fadeIn).SetEase(Ease.OutCubic));
        sequence.Join(rect.DOScale(1f, fadeIn).SetEase(Ease.OutBack));
        sequence.AppendInterval(hold);
        sequence.Append(group.DOFade(0f, fadeOut).SetEase(Ease.InCubic));
        sequence.OnComplete(() =>
        {
            if (popup != null)
                Destroy(popup);
        });
    }

    private ParticleSystem ResolveHealParticles()
    {
        if (healParticles == null)
            return null;

        if (!healParticles.gameObject.scene.IsValid())
        {
            RectTransform parent = GetFeedbackParent();
            healParticles = Instantiate(healParticles, parent != null ? parent : transform);
        }

        return healParticles;
    }

    private void PlayHealParticles()
    {
        ParticleSystem particles = ResolveHealParticles();
        if (particles == null)
            return;

        if (!particles.gameObject.activeSelf)
            particles.gameObject.SetActive(true);

        particles.Clear(true);
        particles.Play(true);
    }

    private void StopHealParticles()
    {
        ParticleSystem particles = ResolveHealParticles();
        if (particles != null)
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Image CreateImage(string objectName, RectTransform parent, Sprite sprite)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(string objectName, RectTransform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;
        text.raycastTarget = false;
        return text;
    }

    private static Sprite GetGeneratedDamageSprite()
    {
        if (generatedDamageSprite == null)
            generatedDamageSprite = CreateProceduralSprite(false);
        return generatedDamageSprite;
    }

    private static Sprite GetGeneratedShieldOverlaySprite()
    {
        if (generatedShieldOverlaySprite == null)
            generatedShieldOverlaySprite = CreateProceduralSprite(true);
        return generatedShieldOverlaySprite;
    }

    private static Sprite GetGeneratedShieldIconSprite()
    {
        if (generatedShieldIconSprite == null)
            generatedShieldIconSprite = CreateShieldIconSprite();
        return generatedShieldIconSprite;
    }

    private static Sprite CreateProceduralSprite(bool shield)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = shield ? "RuntimeShieldOverlay" : "RuntimeDamageMedallion";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        Color32 transparent = new Color32(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float distance = Mathf.Sqrt(nx * nx + ny * ny);
                Color32 color = transparent;

                if (shield)
                {
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float alpha = Mathf.Clamp01(0.04f + Mathf.SmoothStep(0.68f, 0.99f, edge) * 0.38f);
                    color = new Color32(255, 209, 113, (byte)Mathf.RoundToInt(alpha * 255f));
                }
                else
                {
                    if (distance <= 0.43f) color = new Color32(101, 5, 15, 255);
                    else if (distance <= 0.48f) color = new Color32(255, 224, 154, 255);
                    else if (distance <= 0.54f) color = new Color32(220, 158, 67, 255);
                }

                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite result = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        result.name = texture.name + "Sprite";
        return result;
    }

    private static Sprite CreateShieldIconSprite()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "RuntimeShieldIcon";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        Color32 transparent = new Color32(0, 0, 0, 0);
        Color32 rim = new Color32(255, 224, 154, 255);
        Color32 fill = new Color32(28, 64, 120, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                Color32 color = transparent;

                if (IsInsideShield(nx, ny, 0.95f))
                    color = IsInsideShield(nx, ny, 0.8f) ? fill : rim;

                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite result = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        result.name = "RuntimeShieldIconSprite";
        return result;
    }

    private static bool IsInsideShield(float nx, float ny, float scale)
    {
        float x = Mathf.Abs(nx) / scale;
        float u = (ny / scale + 1f) * 0.5f;
        if (u < 0f || u > 1f)
            return false;

        float halfWidth = u >= 0.38f ? 0.72f : 0.72f * Mathf.Pow(u / 0.38f, 0.65f);
        return x <= halfWidth;
    }

    private static string FormatValue(float value)
    {
        if (Mathf.Abs(value - Mathf.Round(value)) < 0.05f)
            return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);

        return value.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private void KillViewTweens()
    {
        if (motionSequence != null && motionSequence.IsActive())
            motionSequence.Kill(false);

        motionSequence = null;

        if (visualContainer != null)
            visualContainer.DOKill(false);
        if (canvasGroup != null)
            canvasGroup.DOKill(false);
        if (portrait != null)
            portrait.DOKill(false);
        if (shieldOverlay != null)
            shieldOverlay.DOKill(false);
    }

    private void OnDestroy()
    {
        KillViewTweens();
    }
}

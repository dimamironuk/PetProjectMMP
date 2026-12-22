using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResourceItemUI : MonoBehaviour
{
    [SerializeField] private Image tokenImage;
    [SerializeField] private TMP_Text countText;

    private Sprite resourceSprite;
    private ElementData element;
    private IPlayerDataService playerDataService;
    private ResourceInfoPopupUI infoPopup;
    private Button button;

    private void Awake()
    {
        ResolveReferences();
    }

    public void Setup(ElementData resource, Sprite sprite, IPlayerDataService service, ResourceInfoPopupUI popup)
    {
        infoPopup = popup;
        Setup(resource, sprite, service);

        if (button == null) button = GetComponent<Button>();
        if (button == null)
        {
            button = gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = tokenImage;
        }

        button.onClick.RemoveListener(OpenInfo);
        button.onClick.AddListener(OpenInfo);
    }

    private void OpenInfo()
    {
        if (infoPopup == null || element == null) return;

        int maximumAmount = playerDataService != null
            ? playerDataService.GetElementResourceMax(element)
            : Mathf.Max(1, element.maxInventoryAmount);
        int currentAmount = playerDataService != null ? playerDataService.GetElementResource(element) : 0;

        infoPopup.Show(element, resourceSprite, currentAmount, maximumAmount);
    }

    public void Setup(ElementData resource, Sprite sprite, IPlayerDataService service)
    {
        element = resource;
        resourceSprite = sprite;
        playerDataService = service;

        ResolveReferences();
        Refresh();
    }

    public void Refresh()
    {
        ResolveReferences();

        if (tokenImage != null && resourceSprite != null)
            tokenImage.sprite = resourceSprite;

        if (element == null)
        {
            if (countText != null)
                countText.text = "0/0";

            return;
        }

        int maximumAmount = playerDataService != null
            ? playerDataService.GetElementResourceMax(element)
            : Mathf.Max(1, element.maxInventoryAmount);

        int currentAmount = playerDataService != null
            ? playerDataService.GetElementResource(element)
            : 0;

        if (countText != null)
            countText.text = $"{currentAmount}/{maximumAmount}";
    }

    private void ResolveReferences()
    {
        if (tokenImage == null)
            tokenImage = GetComponent<Image>();

        if (countText == null)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == transform || children[i].name != "CountRes")
                    continue;

                countText = children[i].GetComponent<TMP_Text>();

                if (countText != null)
                    break;
            }
        }

        if (countText == null)
            countText = GetComponentInChildren<TMP_Text>(true);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ResourceInventoryUI : MonoBehaviour
{
    [Serializable]
    private class ResourceEntry
    {
        public ElementData element;
        public Sprite sprite;
    }

    [SerializeField] private ResourceEntry[] resources;
    [SerializeField] private ResourceItemUI resourcePrefab;
    [SerializeField] private Transform resourcesParent;
    [SerializeField] private ResourceInfoPopupUI infoPopup;

    private readonly List<ResourceItemUI> spawnedItems = new List<ResourceItemUI>();
    private IPlayerDataService playerDataService;
    private bool isSubscribed;

    [Inject]
    public void Construct(IPlayerDataService service)
    {
        playerDataService = service;
        Subscribe();

        if (isActiveAndEnabled)
            Rebuild();
    }

    private void OnEnable()
    {
        Subscribe();

        if (spawnedItems.Count == 0)
            Rebuild();
        else
            Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    public void Rebuild()
    {
        if (resourcePrefab == null || resourcesParent == null)
            return;

        ClearSpawnedItems();

        HashSet<ElementData> uniqueResources = new HashSet<ElementData>();

        if (resources == null)
            return;

        for (int i = 0; i < resources.Length; i++)
        {
            ResourceEntry entry = resources[i];

            if (entry == null || entry.element == null || !uniqueResources.Add(entry.element))
                continue;

            ResourceItemUI item = Instantiate(resourcePrefab, resourcesParent);

            item.gameObject.SetActive(true);
            item.Setup(entry.element, entry.sprite, playerDataService, infoPopup);

            spawnedItems.Add(item);
        }

        Refresh();
    }

    public void Refresh()
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            if (spawnedItems[i] != null)
                spawnedItems[i].Refresh();
        }
    }

    private void Subscribe()
    {
        if (playerDataService == null || isSubscribed)
            return;

        playerDataService.DataChanged += HandleDataChanged;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (playerDataService == null || !isSubscribed)
            return;

        playerDataService.DataChanged -= HandleDataChanged;
        isSubscribed = false;
    }

    private void HandleDataChanged()
    {
        Refresh();
    }

    private void ClearSpawnedItems()
    {
        for (int i = spawnedItems.Count - 1; i >= 0; i--)
        {
            if (spawnedItems[i] != null)
                Destroy(spawnedItems[i].gameObject);
        }

        spawnedItems.Clear();
    }
}

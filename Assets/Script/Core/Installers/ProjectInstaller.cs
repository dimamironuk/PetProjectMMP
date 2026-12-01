using UnityEngine;
using UnityEngine.Audio;
using Zenject;

public class ProjectInstaller : MonoInstaller
{
    [SerializeField] private CardCatalog cardCatalog;
    [SerializeField] private AudioMixer audioMixer;

    public CardCatalog CardCatalogAsset => cardCatalog;

    public override void InstallBindings()
    {
        CardCatalog resolvedCatalog = ResolveCardCatalog();

        if (audioMixer != null)
        {
            Container.Bind<AudioMixer>()
                .FromInstance(audioMixer)
                .AsSingle();
        }

        Container.Bind<IPlayerDataService>().To<PlayerDataService>().AsSingle().NonLazy();
        Container.Bind<IAuthService>().To<PlayFabAuthService>().AsSingle();
        Container.BindInterfacesAndSelfTo<SettingsService>().AsSingle().NonLazy();
        Container.Bind<CardCatalog>().FromInstance(resolvedCatalog).AsSingle();
        Container.Bind<CardInventoryService>().AsSingle().NonLazy();
        Container.Bind<DeckBuildingService>().AsSingle();
    }

    private CardCatalog ResolveCardCatalog()
    {
        if (cardCatalog != null)
        {
            cardCatalog.EnsureLoaded();
            return cardCatalog;
        }

        ProjectInstaller[] sceneInstallers = FindObjectsOfType<ProjectInstaller>(true);

        for (int i = 0; i < sceneInstallers.Length; i++)
        {
            ProjectInstaller installer = sceneInstallers[i];

            if (installer != null && installer != this && installer.cardCatalog != null)
            {
                Debug.LogWarning("[ProjectInstaller] cardCatalog was unassigned on ProjectContext. Recovered CardCatalog from scene ProjectInstaller.");

                cardCatalog = installer.cardCatalog;
                cardCatalog.EnsureLoaded();

                return cardCatalog;
            }
        }

        cardCatalog = CardCatalog.ResolveOrFallback(null, nameof(ProjectInstaller));
        return cardCatalog;
    }
}

using UnityEngine;
using Zenject;

public static class BoardIds
{
    public const string Local = "LocalBoard";
    public const string Opponent = "OpponentBoard";
}

public class GameInstaller : MonoInstaller
{
    [SerializeField] private MatchNetworkController matchNetworkController;
    [SerializeField] private ReactionDatabase reactionDatabase;
    [SerializeField] private TokenSettings tokenSettings;
    [SerializeField] private CardCatalog cardCatalog;
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private HandManager handManager;
    [SerializeField] private PlayerBoard playerBoard;
    [SerializeField] private ActiveCharacterController activeCharacterController;
    [SerializeField] private PlayerBoard opponentBoard;

    public override void InstallBindings()
    {
        CardCatalog resolvedCatalog = ResolveCardCatalog();

        Container.Bind<MatchNetworkController>().FromInstance(matchNetworkController).AsSingle();
        Container.Bind<ReactionDatabase>().FromInstance(reactionDatabase);
        Container.Bind<TokenSettings>().FromInstance(tokenSettings);
        Container.Bind<CardCatalog>().FromInstance(resolvedCatalog);

        Container.BindInterfacesAndSelfTo<DeckManager>().FromInstance(deckManager);
        Container.BindInterfacesAndSelfTo<HandManager>().FromInstance(handManager);
        Container.BindInterfacesAndSelfTo<PlayerBoard>().FromInstance(playerBoard);
        Container.Bind<PlayerBoard>().WithId(BoardIds.Local).FromInstance(playerBoard);
        if (opponentBoard != null)
            Container.Bind<PlayerBoard>().WithId(BoardIds.Opponent).FromInstance(opponentBoard);

        Container.BindInterfacesAndSelfTo<TokenPool>().AsSingle();
        Container.Bind<ActiveCharacterController>().FromInstance(activeCharacterController);

        Container.Bind<ICardPlayHandler>().To<CharacterCardHandler>().AsSingle();
        Container.Bind<ICardPlayHandler>().To<ActionCardHandler>().AsSingle();
        Container.Bind<ICardPlayHandler>().To<PassiveCardHandler>().AsSingle();

        Container.Bind<CardPlayService>().AsSingle();
        Container.Bind<AbilityService>().AsSingle();
    }

    private CardCatalog ResolveCardCatalog()
    {
        if (cardCatalog != null)
        {
            cardCatalog.EnsureLoaded();
            return cardCatalog;
        }

        ProjectInstaller[] projectInstallers = FindObjectsOfType<ProjectInstaller>(true);
        for (int i = 0; i < projectInstallers.Length; i++)
        {
            if (projectInstallers[i] != null && projectInstallers[i].CardCatalogAsset != null)
            {
                Debug.LogWarning("[GameInstaller] cardCatalog was unassigned in Inspector. Recovered CardCatalog from ProjectInstaller.");
                cardCatalog = projectInstallers[i].CardCatalogAsset;
                cardCatalog.EnsureLoaded();
                return cardCatalog;
            }
        }

        cardCatalog = CardCatalog.ResolveOrFallback(null, nameof(GameInstaller));
        return cardCatalog;
    }
}

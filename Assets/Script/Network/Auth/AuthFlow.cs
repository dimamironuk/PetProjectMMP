using System;
using UnityEngine;
using Zenject;

public class AuthFlow : MonoBehaviour
{
    [SerializeField] private AuthPopupController popup;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject loadingIndicator;

    private IAuthService authService;

    [Inject]
    private void Construct(IAuthService authService)
    {
        this.authService = authService;
    }

    private void Awake()
    {
        ResolveService();
        if (authService != null && (authService.IsLoggedIn || authService.HasSavedSession))
            ShowLoading();
    }

    private void OnEnable() => popup.Authenticated += ShowMenu;
    private void OnDisable() => popup.Authenticated -= ShowMenu;

    private async void Start()
    {
        if (authService == null || authService.IsLoggedIn == false && !authService.HasSavedSession)
        {
            ShowPopup();
            return;
        }

        if (authService.IsLoggedIn)
        {
            ShowMenu();
            return;
        }

        AuthResult result;
        try
        {
            result = await authService.TryAutoLoginAsync();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            result = AuthResult.Fail(string.Empty);
        }

        if (this == null) return;

        if (result.Success) ShowMenu();
        else ShowPopup();
    }

    public void SignOut()
    {
        authService?.SignOut();
        ShowPopup();
    }

    private void ResolveService()
    {
        if (authService != null) return;
        if (ProjectContext.HasInstance) authService = ProjectContext.Instance.Container.TryResolve<IAuthService>();
    }

    private void ShowLoading() => SetState(false, false, true);
    private void ShowMenu() => SetState(false, true, false);
    private void ShowPopup() => SetState(true, false, false);

    private void SetState(bool popupVisible, bool menuVisible, bool loadingVisible)
    {
        if (popup != null) popup.gameObject.SetActive(popupVisible);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(menuVisible);
        if (loadingIndicator != null) loadingIndicator.SetActive(loadingVisible);
    }
}

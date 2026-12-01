using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization.Settings;
using Zenject;

public class AuthPopupController : MonoBehaviour
{
    private const string TableName = "MainTable";

    [SerializeField] private SignInPanel signInPanel;
    [SerializeField] private SignUpPanel signUpPanel;

    private IAuthService authService;

    public event Action Authenticated;

    [Inject]
    private void Construct(IAuthService authService)
    {
        this.authService = authService;
    }

    private void OnEnable()
    {
        signInPanel.SignInClicked += HandleSignIn;
        signInPanel.ForgotPasswordClicked += HandleForgotPassword;
        signInPanel.ToSignUpClicked += ShowSignUp;

        signUpPanel.SignUpClicked += HandleSignUp;
        signUpPanel.ToSignInClicked += ShowSignIn;
    }

    private void OnDisable()
    {
        signInPanel.SignInClicked -= HandleSignIn;
        signInPanel.ForgotPasswordClicked -= HandleForgotPassword;
        signInPanel.ToSignUpClicked -= ShowSignUp;

        signUpPanel.SignUpClicked -= HandleSignUp;
        signUpPanel.ToSignInClicked -= ShowSignIn;
    }

    private void Start()
    {
        if (signUpPanel != null) signUpPanel.gameObject.SetActive(false);
        if (signInPanel != null)
        {
            signInPanel.SetBusy(false);
            signInPanel.Show();
        }
    }

    private IAuthService ResolveService()
    {
        if (authService != null) return authService;

        SceneContext sceneContext = FindObjectOfType<SceneContext>();
        DiContainer container = sceneContext != null && sceneContext.Container != null
            ? sceneContext.Container
            : ProjectContext.HasInstance ? ProjectContext.Instance.Container : null;

        authService = container?.TryResolve<IAuthService>();
        return authService;
    }

    private void ShowSignIn()
    {
        signUpPanel.Hide();
        signInPanel.Show();
    }

    private void ShowSignUp()
    {
        signInPanel.Hide();
        signUpPanel.Show();
    }

    private async void HandleSignIn(string email, string password)
    {
        if (!AuthValidator.TryValidateSignIn(email, password, out string error))
        {
            signInPanel.SetMessage(error);
            return;
        }

        AuthResult result = await Execute(signInPanel, s => s.LoginAsync(email, password));
        if (this == null) return;

        if (!result.Success)
        {
            signInPanel.SetMessage(result.Error);
            return;
        }

        Authenticated?.Invoke();
    }

    private async void HandleSignUp(string username, string email, string password)
    {
        if (!AuthValidator.TryValidateSignUp(username, email, password, out string error))
        {
            signUpPanel.SetMessage(error);
            return;
        }

        AuthResult result = await Execute(signUpPanel, s => s.RegisterAsync(username, email, password));
        if (this == null) return;

        if (!result.Success)
        {
            signUpPanel.SetMessage(result.Error);
            return;
        }

        Authenticated?.Invoke();
    }

    private async void HandleForgotPassword(string email)
    {
        if (!AuthValidator.TryValidateEmail(email, out string error))
        {
            signInPanel.SetMessage(error);
            return;
        }

        AuthResult result = await Execute(signInPanel, s => s.SendRecoveryEmailAsync(email));
        if (this == null) return;

        signInPanel.SetMessage(result.Success
            ? LocalizationSettings.StringDatabase.GetLocalizedString(TableName, "msg_recovery_sent")
            : result.Error);
    }

    private async Task<AuthResult> Execute(AuthPanelBase panel, Func<IAuthService, Task<AuthResult>> call)
    {
        IAuthService service = ResolveService();
        if (service == null)
        {
            Debug.LogError("[AuthPopupController] IAuthService is not available");
            return AuthResult.Fail(AuthErrorMapper.Unknown());
        }

        panel.SetBusy(true);

        AuthResult result;
        try
        {
            result = await call(service);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            result = AuthResult.Fail(AuthErrorMapper.Unknown());
        }

        if (panel != null) panel.SetBusy(false);
        return result;
    }
}

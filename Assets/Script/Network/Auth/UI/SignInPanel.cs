using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SignInPanel : AuthPanelBase
{
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button signInButton;
    [SerializeField] private Button toSignUpButton;
    [SerializeField] private Button forgotPasswordButton;

    public event Action<string, string> SignInClicked;
    public event Action<string> ForgotPasswordClicked;
    public event Action ToSignUpClicked;

    private void OnEnable()
    {
        Subscribe(signInButton, OnSignInClicked);
        Subscribe(forgotPasswordButton, OnForgotPasswordClicked);
        Subscribe(toSignUpButton, OnToSignUpClicked);
    }

    private void OnDisable()
    {
        Unsubscribe(signInButton, OnSignInClicked);
        Unsubscribe(forgotPasswordButton, OnForgotPasswordClicked);
        Unsubscribe(toSignUpButton, OnToSignUpClicked);
    }

    public override void ClearPassword() => Clear(passwordInput);

    private void OnSignInClicked()
        => SignInClicked?.Invoke(ReadTrimmed(emailInput), ReadRaw(passwordInput));

    private void OnForgotPasswordClicked()
        => ForgotPasswordClicked?.Invoke(ReadTrimmed(emailInput));

    private void OnToSignUpClicked()
        => ToSignUpClicked?.Invoke();
}

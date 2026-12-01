using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SignUpPanel : AuthPanelBase
{
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button signUpButton;
    [SerializeField] private Button toSignInButton;

    public event Action<string, string, string> SignUpClicked;
    public event Action ToSignInClicked;

    private void OnEnable()
    {
        Subscribe(signUpButton, OnSignUpClicked);
        Subscribe(toSignInButton, OnToSignInClicked);
    }

    private void OnDisable()
    {
        Unsubscribe(signUpButton, OnSignUpClicked);
        Unsubscribe(toSignInButton, OnToSignInClicked);
    }

    public override void ClearPassword() => Clear(passwordInput);

    private void OnSignUpClicked()
        => SignUpClicked?.Invoke(ReadTrimmed(usernameInput), ReadTrimmed(emailInput), ReadRaw(passwordInput));

    private void OnToSignInClicked()
        => ToSignInClicked?.Invoke();
}

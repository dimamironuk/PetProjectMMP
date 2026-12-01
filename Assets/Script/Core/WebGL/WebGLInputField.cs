#if UNITY_WEBGL && !UNITY_EDITOR
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class WebGLInputField : MonoBehaviour
{
    private readonly Vector3[] corners = new Vector3[4];

    private TMP_InputField field;
    private RectTransform rectTransform;
    private Canvas rootCanvas;
    private int id = -1;
    private string lastText;
    private Vector4 lastRect;

    private void OnEnable()
    {
        field = GetComponent<TMP_InputField>();
        rectTransform = (RectTransform)transform;
        rootCanvas = null;
        lastText = null;
        lastRect = Vector4.zero;

        id = WebGLInputManager.Register(this);
        if (id < 0) return;

        bool password = field.inputType == TMP_InputField.InputType.Password
                        || field.contentType == TMP_InputField.ContentType.Password;

        bool email = field.contentType == TMP_InputField.ContentType.EmailAddress
                     || field.keyboardType == TouchScreenKeyboardType.EmailAddress
                     || gameObject.name.ToLowerInvariant().Contains("email");

        WebGLInputNative.WGI_Register(id, password ? 1 : 0, email ? 1 : 0, field.characterLimit);
    }

    private void OnDisable()
    {
        if (id < 0) return;

        WebGLInputManager.Unregister(id);
        id = -1;
    }

    private void LateUpdate()
    {
        if (id < 0 || field == null) return;

        if (rootCanvas == null)
        {
            Canvas canvas = field.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            rootCanvas = canvas.rootCanvas;
        }

        Vector4 rect = Vector4.zero;

        if (field.IsInteractable())
        {
            Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            rectTransform.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            float width = Screen.width;
            float height = Screen.height;

            if (width > 0f && height > 0f)
                rect = new Vector4(min.x / width, 1f - max.y / height, max.x / width, 1f - min.y / height);
        }

        string text = field.text;
        if (rect == lastRect && text == lastText) return;

        lastRect = rect;
        lastText = text;
        WebGLInputNative.WGI_Update(id, rect.x, rect.y, rect.z, rect.w, text);
    }

    public void ReceiveText(string value)
    {
        if (field == null) return;

        lastText = value;
        field.text = value;
    }

    public void ReceiveBlur()
    {
        if (field != null) field.DeactivateInputField();
    }
}
#endif

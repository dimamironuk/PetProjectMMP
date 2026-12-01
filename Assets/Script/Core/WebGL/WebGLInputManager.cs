#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WebGLInputNative
{
    [DllImport("__Internal")] public static extern int WGI_IsMobile();
    [DllImport("__Internal")] public static extern void WGI_Init(string target);
    [DllImport("__Internal")] public static extern void WGI_Register(int id, int password, int email, int maxLength);
    [DllImport("__Internal")] public static extern void WGI_Update(int id, float left, float top, float right, float bottom, string text);
    [DllImport("__Internal")] public static extern void WGI_Unregister(int id);
}

public class WebGLInputManager : MonoBehaviour
{
    private const string ObjectName = "WebGLInputManager";
    private const float RescanInterval = 2f;

    private static WebGLInputManager instance;

    private readonly Dictionary<int, WebGLInputField> fields = new Dictionary<int, WebGLInputField>();
    private int nextId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null || WebGLInputNative.WGI_IsMobile() == 0)
            return;

        var go = new GameObject(ObjectName);
        DontDestroyOnLoad(go);
        go.AddComponent<WebGLInputManager>();
    }

    private void Awake()
    {
        instance = this;
        WebGLInput.captureAllKeyboardInput = false;
        WebGLInputNative.WGI_Init(gameObject.name);
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachAll();
        InvokeRepeating(nameof(AttachAll), RescanInterval, RescanInterval);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachAll();
    }

    private void AttachAll()
    {
        TMP_InputField[] all = FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].GetComponent<WebGLInputField>() == null)
                all[i].gameObject.AddComponent<WebGLInputField>();
        }
    }

    public static int Register(WebGLInputField field)
    {
        if (instance == null) return -1;

        int id = ++instance.nextId;
        instance.fields[id] = field;
        return id;
    }

    public static void Unregister(int id)
    {
        if (instance == null) return;

        instance.fields.Remove(id);
        WebGLInputNative.WGI_Unregister(id);
    }

    public void OnWgiText(string payload)
    {
        int separator = payload.IndexOf('|');
        if (separator <= 0) return;

        if (!int.TryParse(payload.Substring(0, separator), out int id)) return;
        if (fields.TryGetValue(id, out WebGLInputField field))
            field.ReceiveText(payload.Substring(separator + 1));
    }

    public void OnWgiBlur(string payload)
    {
        if (!int.TryParse(payload, out int id)) return;
        if (fields.TryGetValue(id, out WebGLInputField field))
            field.ReceiveBlur();
    }
}
#endif

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Panel donde se ve la foto y el texto de cada objeto de una persona desaparecida.
/// Va en un objeto ACTIVO de la escena (por ejemplo GameManager).
/// El panel en si debe estar DESACTIVADO al inicio.
/// Mientras esta abierto el juego queda en pausa. Se cierra con E, Espacio o clic.
/// </summary>
public class EvidencePanel : MonoBehaviour
{
    public static EvidencePanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Panel (desactivado al inicio)")]
    public GameObject panel;
    public Image photoImage;
    public TMP_Text titleText;
    public TMP_Text bodyText;

    [Header("Aviso 'Presiona E' (desactivado al inicio)")]
    public GameObject promptObject;

    private int openedFrame;

    private void Awake()
    {
        Instance = this;
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
        if (promptObject != null) promptObject.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        bool e = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (e || space || click) Close();
    }

    public static void SetPrompt(bool visible)
    {
        if (Instance != null && Instance.promptObject != null && !IsOpen)
            Instance.promptObject.SetActive(visible);
    }

    public void Open(Sprite photo, string title, string body)
    {
        if (panel == null) return;

        if (photoImage != null)
        {
            photoImage.sprite = photo;
            photoImage.gameObject.SetActive(photo != null);
        }
        if (titleText != null) titleText.text = title;
        if (bodyText != null) bodyText.text = body;

        if (promptObject != null) promptObject.SetActive(false);

        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDestroy()
    {
        IsOpen = false;
        Time.timeScale = 1f;
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using Google.XR.Cardboard;

// A camera do jogador: segue a cabeca no celular e usa o mouse no editor.
public class Jogador : MonoBehaviour
{
    public Camera Cabeca { get; private set; }

    float giroX;
    float giroY;

    public static Jogador Criar()
    {
        GameObject corpo = new GameObject("Jogador");
        Jogador jogador = corpo.AddComponent<Jogador>();

        GameObject cabeca = new GameObject("Camera");
        cabeca.tag = "MainCamera";
        cabeca.transform.SetParent(corpo.transform, false);
        cabeca.transform.localPosition = new Vector3(0, 1.6f, 0);
        jogador.Cabeca = cabeca.AddComponent<Camera>();
        jogador.Cabeca.nearClipPlane = 0.05f;
        jogador.Cabeca.clearFlags = CameraClearFlags.SolidColor;
        jogador.Cabeca.backgroundColor = new Color(0.01f, 0.01f, 0.01f);
        cabeca.AddComponent<AudioListener>();

        if (!Application.isEditor)
        {
            InputAction rotacao = new InputAction("rotacao", binding: "<XRHMD>/centerEyeRotation");
            rotacao.Enable();
            TrackedPoseDriver rastreio = cabeca.AddComponent<TrackedPoseDriver>();
            rastreio.trackingType = TrackedPoseDriver.TrackingType.RotationOnly;
            rastreio.rotationInput = new InputActionProperty(rotacao);
        }
        return jogador;
    }

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    // Verdadeiro no quadro em que o botao do visor (ou o clique no PC) e apertado.
    public bool Gatilho()
    {
        if (Application.isEditor) return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool toque = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        return Api.IsTriggerPressed || toque;
    }

    void Update()
    {
        if (Application.isEditor)
        {
            // No PC: segure o botao direito e mexa o mouse para olhar.
            if (Mouse.current != null && Mouse.current.rightButton.isPressed)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                giroY += delta.x * 0.15f;
                giroX = Mathf.Clamp(giroX - delta.y * 0.15f, -80f, 80f);
                Cabeca.transform.localRotation = Quaternion.Euler(giroX, giroY, 0);
            }
            return;
        }

        if (Api.IsCloseButtonPressed) Application.Quit();
        if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
        if (Api.IsTriggerHeldPressed) Api.Recenter();
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
        Api.UpdateScreenParams();
    }
}

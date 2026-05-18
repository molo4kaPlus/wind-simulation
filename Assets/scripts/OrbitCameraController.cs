using UnityEngine;
using UnityEngine.InputSystem;

public class OrbitCameraController : MonoBehaviour
{
    public ParticleGenerator generator;

    public float orbitSpeed = 0.25f;
    public float zoomSpeed = 1.5f;
    public float panSpeed = 0.015f;

    float yaw = 35f;
    float pitch = 20f;

    float distance = 30f;
    float minDistance = 4f;
    float maxDistance = 100f;

    Vector3 targetOffset;

    Mouse mouse;

    void Start()
    {
        mouse = Mouse.current;

        if (generator == null)
            generator = FindObjectOfType<ParticleGenerator>();

        if (generator != null)
        {
            Vector3 size = generator.SimulationSize;
            float radius = size.magnitude * 0.5f;

            minDistance = Mathf.Max(radius * 1.2f, 2f);
            maxDistance = radius * 12f;
            distance = 30f;
        }

        UpdateCameraTransform();
    }

    void Update()
    {
        if (mouse == null || generator == null)
            return;

        HandleOrbit();
        HandleZoom();
        HandlePan();

        UpdateCameraTransform();
    }

    void HandleOrbit()
    {
        if (!mouse.rightButton.isPressed)
            return;

        Vector2 delta = mouse.delta.ReadValue();

        yaw += delta.x * orbitSpeed;
        pitch -= delta.y * orbitSpeed;

        pitch = Mathf.Clamp(pitch, -85f, 85f);
    }

    void HandleZoom()
    {
        float scroll = mouse.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) < 0.001f)
            return;

        distance = 30f;
    }

    void HandlePan()
    {
        if (!mouse.middleButton.isPressed)
            return;

        Vector2 delta = mouse.delta.ReadValue();

        Vector3 right = transform.right;
        Vector3 up = transform.up;

        targetOffset -= right * delta.x * panSpeed * distance;
        targetOffset -= up * delta.y * panSpeed * distance;
    }

    void UpdateCameraTransform()
    {
        if (generator == null)
            return;

        Vector3 target = generator.SimulationCenter + targetOffset;

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = rot * new Vector3(0f, 0f, -distance);

        transform.position = target + offset;
        transform.LookAt(target, Vector3.up);
    }

    public void FocusSimulation()
    {
        if (generator == null)
            return;

        targetOffset = Vector3.zero;

        Vector3 size = generator.SimulationSize;
        float radius = size.magnitude * 0.5f;

        minDistance = Mathf.Max(radius * 1.2f, 2f);
        maxDistance = radius * 12f;
        distance = 30f;

        UpdateCameraTransform();
    }

    public void ViewAxisX()
    {
        yaw = 90f;
        pitch = 0f;
        targetOffset = Vector3.zero;
        UpdateCameraTransform();
    }

    public void ViewAxisY()
    {
        yaw = 0f;
        pitch = 89.9f;
        targetOffset = Vector3.zero;
        UpdateCameraTransform();
    }

    public void ViewAxisZ()
    {
        yaw = 0f;
        pitch = 0f;
        targetOffset = Vector3.zero;
        UpdateCameraTransform();
    }
}
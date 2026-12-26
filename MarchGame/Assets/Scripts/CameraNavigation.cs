using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraNavigation : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float panSpeed = 20f;
    [SerializeField] private float rightClickPanSpeed = 25f;
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float minZoom = 2f;
    [SerializeField] private float maxZoom = 15f;
    [SerializeField] private float smoothing = 5f;

    // Keeps the map in view
    private static readonly Vector2 minPosition = new Vector2(-35f, -18f);
    private static readonly Vector2 maxPosition = new Vector2(38f, 22f);

    private Vector3 targetPosition;
    private float targetZoom;
    private Vector3 lastMousePosition;
    private CinemachineCamera mainCamera;
    private bool isRightClickHeld = false;
    public bool menuOpen = false;
    private Vector3 glide; // Units per second

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = GetComponent<CinemachineCamera>();
        targetPosition = transform.position;
        targetZoom = mainCamera.Lens.OrthographicSize;
        panSpeed = PlayerPrefs.GetFloat("PanSpeed", panSpeed);
    }
    public void UpdatePanSpeed()
    {
        panSpeed = PlayerPrefs.GetFloat("PanSpeed", panSpeed);
    }
    public void CenterCamera()
    {
        targetPosition = new Vector3(6, 6, -10);
    }

    // Update is called once per frame
    void Update()
    {
        if(menuOpen)
        {
            return;
        }
        HandleKeyboardInput();
        HandleMouseInput();
        HandleZoom();
        HandleTouch();
        targetPosition.x = Mathf.Clamp(targetPosition.x, minPosition.x, maxPosition.x);
        targetPosition.y = Mathf.Clamp(targetPosition.y, minPosition.y, maxPosition.y);
        SmoothCameraMovement();
    }

    private void HandleKeyboardInput()
    {
        Keyboard keyboard = Keyboard.current;
        if(keyboard == null)
        {
            return;
        }
        float horizontal = Axis(keyboard.dKey, keyboard.rightArrowKey) - Axis(keyboard.aKey, keyboard.leftArrowKey);
        float vertical = Axis(keyboard.wKey, keyboard.upArrowKey) - Axis(keyboard.sKey, keyboard.downArrowKey);

        // Calculate movement vector based on keyboard input
        Vector3 movement = new Vector3(horizontal, vertical, 0) * panSpeed * Time.unscaledDeltaTime;
        
        targetPosition += movement;
    }

    private static float Axis(UnityEngine.InputSystem.Controls.KeyControl key, UnityEngine.InputSystem.Controls.KeyControl alternative)
    {
        return key.isPressed || alternative.isPressed ? 1f : 0f;
    }

    // The map sticks to the finger and glides on a little when it is let go
    private void HandleTouch()
    {
        float unitsPerPixel = 2f * mainCamera.Lens.OrthographicSize / Screen.height;
        Vector3 shift = -GameInput.CameraPan * unitsPerPixel;
        float deltaTime = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
        if(GameInput.Pressed || GameInput.PinchZoom != 1f)
        {
            glide = Vector3.Lerp(glide, shift / deltaTime, 15f * deltaTime);
            // A quick swipe glides about a third of the screen height at most
            glide = Vector3.ClampMagnitude(glide, 4f * mainCamera.Lens.OrthographicSize);
        }
        else if(shift == Vector3.zero)
        {
            shift = glide * deltaTime;
            glide *= Mathf.Exp(-6f * deltaTime);
        }

        float zoom = Mathf.Clamp(targetZoom * GameInput.PinchZoom, minZoom, maxZoom);
        if(zoom != targetZoom)
        {
            Vector2 fromCenter = GameInput.TwoFingerCenter - new Vector2(Screen.width, Screen.height) / 2f;
            shift += (Vector3)(fromCenter * unitsPerPixel * (1f - zoom / targetZoom));
            targetZoom = zoom;
            mainCamera.Lens.OrthographicSize = zoom;
        }
        targetPosition += shift;
        transform.position += shift;
    }

    private void HandleMouseInput()
    {
        Mouse mouse = Mouse.current;
        if(mouse == null)
        {
            return;
        }
        if (mouse.middleButton.wasPressedThisFrame)
        {
            isRightClickHeld = true;
            lastMousePosition = mouse.position.ReadValue();
        }
        else if (mouse.middleButton.wasReleasedThisFrame)
        {
            isRightClickHeld = false;
        }

        if (isRightClickHeld)
        {
            Vector3 currentMousePosition = mouse.position.ReadValue();
            Vector3 mouseDelta = currentMousePosition - lastMousePosition;
            
            Vector3 movement = new Vector3(-mouseDelta.x, -mouseDelta.y, 0) * rightClickPanSpeed * Time.unscaledDeltaTime;
            targetPosition += movement;
            
            lastMousePosition = currentMousePosition;
        }
    }

    private void HandleZoom()
    {
        // One notch of the wheel is 1
        float scrollInput = Mouse.current != null ? Mouse.current.scroll.ReadValue().y * 0.1f : 0f;
        
        targetZoom -= scrollInput * zoomSpeed;
        
        targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
    }

    private void SmoothCameraMovement()
    {
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.unscaledDeltaTime * smoothing);
        
        mainCamera.Lens.OrthographicSize = Mathf.Lerp(mainCamera.Lens.OrthographicSize, targetZoom, Time.unscaledDeltaTime * smoothing);
    }
}
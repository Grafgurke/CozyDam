using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

// Mouse and touch in one place. With touch, a tap acts like a click, dragging moves the camera
// and two fingers also zoom.
public static class GameInput
{
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private static int lastFrame = -1;
    private static bool usingTouch;
    private static bool pressed;
    private static bool pressStarted;
    private static bool pressEnded;
    private static bool pressCancelled;
    private static bool isDrag;
    private static bool pressOnUI;
    private static Vector2 position;
    private static Vector2 startPosition;

    // Two fingers
    private static bool multiTouch; // Stays on until all fingers are lifted
    private static bool hasPinch;
    private static Vector2 pinchCenter;
    private static float pinchDistance;
    private static Vector2 cameraPan;
    private static float pinchZoom = 1f;

    // True on phones, and as soon as the screen is touched on other devices
    public static bool UsingTouch { get { Refresh(); return usingTouch; } }
    public static Vector2 Position { get { Refresh(); return position; } }
    // Dragging draws a selection box instead of moving the camera
    public static bool DragSelects { get; set; }
    // Left mouse button or a single finger
    public static bool Pressed { get { Refresh(); return pressed; } }
    public static bool PressStarted { get { Refresh(); return pressStarted; } }
    public static bool PressEnded { get { Refresh(); return pressEnded; } }
    // A second finger came down, so the first one was not meant as a press
    public static bool PressCancelled { get { Refresh(); return pressCancelled; } }
    public static bool IsDrag { get { Refresh(); return isDrag; } }
    public static bool PressOnUI { get { Refresh(); return pressOnUI; } }
    public static Vector2 CameraPan { get { Refresh(); return cameraPan; } }
    public static Vector2 TwoFingerCenter { get { Refresh(); return pinchCenter; } }
    // Below 1 when the fingers move apart
    public static float PinchZoom { get { Refresh(); return pinchZoom; } }

    // The mouse places on click, a finger with a tap because dragging moves the camera
    public static bool PlacePressed => (UsingTouch ? PressEnded && !isDrag : PressStarted) && !pressOnUI;
    public static bool RightPressed => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        EnhancedTouchSupport.Enable();
        usingTouch = UnityEngine.Device.Application.isMobilePlatform;
        lastFrame = -1;
        pressed = false;
        multiTouch = false;
        DragSelects = false;
    }

    // Only real controls count, not pictures or text on the screen
    public static bool IsOverUI(Vector2 screenPosition)
    {
        if(EventSystem.current == null)
        {
            return false;
        }
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, uiHits);
        return uiHits.Exists(hit => hit.gameObject.GetComponentInParent<Selectable>() != null);
    }

    private static void Refresh()
    {
        if(lastFrame == Time.frameCount)
        {
            return;
        }
        lastFrame = Time.frameCount;
        pressStarted = false;
        pressEnded = false;
        pressCancelled = false;
        cameraPan = Vector2.zero;
        pinchZoom = 1f;

        var touches = FingerTouch.activeTouches;
        Mouse mouse = Mouse.current;
        if(touches.Count > 0)
        {
            usingTouch = true;
        }
        else if(mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.isPressed || mouse.rightButton.isPressed))
        {
            usingTouch = false;
        }

        if(usingTouch)
        {
            ReadTouches(touches);
        }
        else if(mouse != null)
        {
            position = mouse.position.ReadValue();
            if(mouse.leftButton.wasPressedThisFrame)
            {
                StartPress();
            }
            if(mouse.leftButton.wasReleasedThisFrame)
            {
                pressEnded = pressed;
                pressed = false;
            }
            UpdateDrag();
        }
    }

    private static void ReadTouches(UnityEngine.InputSystem.Utilities.ReadOnlyArray<FingerTouch> touches)
    {
        if(touches.Count == 0)
        {
            pressed = false;
            multiTouch = false;
            hasPinch = false;
            return;
        }
        if(touches.Count > 1 || multiTouch)
        {
            pressCancelled = pressed;
            pressed = false;
            multiTouch = true;
            ReadPinch(touches);
            return;
        }

        FingerTouch touch = touches[0];
        Vector2 previousPosition = position;
        position = touch.screenPosition;
        if(touch.began)
        {
            StartPress();
        }
        else if(touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
        {
            pressCancelled = pressed;
            pressed = false;
        }
        else if(touch.ended)
        {
            pressEnded = pressed;
            pressed = false;
        }
        UpdateDrag();
        if(isDrag && !pressStarted && (pressed || pressEnded) && !pressOnUI && !DragSelects)
        {
            cameraPan = position - previousPosition;
        }
    }

    private static void ReadPinch(UnityEngine.InputSystem.Utilities.ReadOnlyArray<FingerTouch> touches)
    {
        if(touches.Count != 2 || touches[0].ended || touches[1].ended)
        {
            hasPinch = false; // Start over, so the camera doesn't jump when a finger is lifted
            return;
        }
        Vector2 center = (touches[0].screenPosition + touches[1].screenPosition) / 2f;
        float distance = Mathf.Max(1f, Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition));
        if(hasPinch)
        {
            cameraPan = center - pinchCenter;
            pinchZoom = pinchDistance / distance;
        }
        hasPinch = true;
        pinchCenter = center;
        pinchDistance = distance;
    }

    private static void StartPress()
    {
        pressed = true;
        pressStarted = true;
        isDrag = false;
        startPosition = position;
        pressOnUI = IsOverUI(position);
    }

    private static void UpdateDrag()
    {
        // About 2 mm, a finger never stays perfectly still
        float threshold = Screen.dpi > 0 ? Screen.dpi * 0.08f : 15f;
        if((pressed || pressEnded) && Vector2.Distance(position, startPosition) > threshold)
        {
            isDrag = true;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;

#if UNITY_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TapInput : MonoBehaviour
{
    public event Action OnTap;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    private void Update()
    {
        bool tapped = false;
        int pointerId = -1;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0))
        {
            tapped = true;
            pointerId = -1;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.phase == TouchPhase.Began)
            {
                tapped = true;
                pointerId = touch.fingerId;
                break;
            }
        }
#elif UNITY_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            tapped = true;
            pointerId = -1;
        }

        if (Touchscreen.current != null)
        {
            var primaryTouch = Touchscreen.current.primaryTouch;

            if (primaryTouch != null && primaryTouch.press.wasPressedThisFrame)
            {
                tapped = true;
                pointerId = 0;
            }
        }
#endif

        if (!tapped)
            return;

        if (IsPointerOverUI(pointerId))
        {
            if (debugLogs)
                Debug.Log("TapInput: tap ignored because pointer is over UI.");

            return;
        }

        if (debugLogs)
            Debug.Log("TapInput: tap received.");

        OnTap?.Invoke();
    }

    private bool IsPointerOverUI(int pointerId)
    {
        if (EventSystem.current == null)
            return false;

        return EventSystem.current.IsPointerOverGameObject(pointerId);
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DesignLens.Utilities
{
    /// <summary>
    /// Reliable UI raycast check that works correctly for both multi-touch mobile input
    /// and mouse input in the Unity Editor (replaces unreliable currentSelectedGameObject checks).
    /// </summary>
    public static class TouchInputHelper
    {
        private static readonly List<RaycastResult> RaycastBuffer = new List<RaycastResult>(16);

        public static bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null) return false;

            PointerEventData eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            RaycastBuffer.Clear();
            EventSystem.current.RaycastAll(eventData, RaycastBuffer);
            return RaycastBuffer.Count > 0;
        }

        public static bool IsTouchOverUI(Touch touch)
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject(touch.fingerId)) return true;
            return IsPointerOverUI(touch.position);
        }

        public static bool IsMouseOverUI()
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;
            return IsPointerOverUI(Input.mousePosition);
        }
    }
}

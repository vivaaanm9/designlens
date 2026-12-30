using System;
using UnityEngine;

namespace DesignLens.Utilities
{
    /// <summary>
    /// Centralized diagnostic logger that forwards user-facing status/error notifications
    /// to the active UI toast banner without coupling backend managers to UI classes.
    /// </summary>
    public static class AppLogger
    {
        public static event Action<string, LogType> OnUserNotification;

        public static void Info(string message, bool showToast = false)
        {
            Debug.Log("[DesignLens] " + message);
            if (showToast) OnUserNotification?.Invoke(message, LogType.Log);
        }

        public static void Warn(string message, bool showToast = true)
        {
            Debug.LogWarning("[DesignLens] " + message);
            if (showToast) OnUserNotification?.Invoke(message, LogType.Warning);
        }

        public static void Error(string message, bool showToast = true)
        {
            Debug.LogError("[DesignLens] " + message);
            if (showToast) OnUserNotification?.Invoke(message, LogType.Error);
        }
    }
}

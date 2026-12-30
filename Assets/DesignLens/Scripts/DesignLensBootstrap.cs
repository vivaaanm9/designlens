using UnityEngine;
using DesignLens.UI;

namespace DesignLens
{
    /// <summary>
    /// Ensures DesignLens initializes automatically even if launched from the original
    /// Assets/project.unity scene before running the Editor Setup Wizard scene generator.
    /// </summary>
    public static class DesignLensBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureDesignLensRunning()
        {
            if (Object.FindObjectOfType<DesignLensAppController>() != null)
            {
                return;
            }

            GameObject root = new GameObject("DesignLens_App");
            root.AddComponent<DesignLensAppController>();
        }
    }
}

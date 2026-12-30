using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace DesignLens.AR
{
    /// <summary>
    /// Connects AR Foundation camera light estimation to the scene directional light
    /// and flags low-light conditions to assist room scanning quality.
    /// </summary>
    public class AREnvironmentLighting : MonoBehaviour
    {
        [SerializeField] private ARCameraManager cameraManager;
        [SerializeField] private Light directionalLight;
        [SerializeField] private ARSessionController sessionController;
        [SerializeField] private float lowLightBrightnessThreshold = 0.22f;

        private void Awake()
        {
            if (cameraManager == null) cameraManager = FindObjectOfType<ARCameraManager>(true);
            if (directionalLight == null) directionalLight = FindObjectOfType<Light>(true);
            if (sessionController == null) sessionController = FindObjectOfType<ARSessionController>(true);
        }

        private void OnEnable()
        {
            if (cameraManager != null)
            {
                cameraManager.requestedLightEstimation =
                    LightEstimation.AmbientIntensity |
                    LightEstimation.AmbientColor |
                    LightEstimation.MainLightDirection |
                    LightEstimation.MainLightIntensity;
                cameraManager.frameReceived += HandleCameraFrameReceived;
            }
        }

        private void OnDisable()
        {
            if (cameraManager != null)
            {
                cameraManager.frameReceived -= HandleCameraFrameReceived;
            }
        }

        public void BindReferences(ARCameraManager camMgr, Light mainLight, ARSessionController session)
        {
            if (cameraManager != null) cameraManager.frameReceived -= HandleCameraFrameReceived;
            cameraManager = camMgr;
            directionalLight = mainLight;
            sessionController = session;
            if (isActiveAndEnabled && cameraManager != null)
            {
                cameraManager.frameReceived += HandleCameraFrameReceived;
            }
        }

        private void HandleCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            if (directionalLight == null) return;

            ARLightEstimationData le = args.lightEstimation;

            if (le.averageBrightness.HasValue)
            {
                float brightness = le.averageBrightness.Value;
                directionalLight.intensity = Mathf.Clamp(brightness * 1.4f, 0.35f, 1.8f);
                sessionController?.SetLowLightFlag(brightness < lowLightBrightnessThreshold);
            }

            if (le.averageColorTemperature.HasValue)
            {
                directionalLight.colorTemperature = le.averageColorTemperature.Value;
                directionalLight.useColorTemperature = true;
            }

            if (le.colorCorrection.HasValue)
            {
                directionalLight.color = le.colorCorrection.Value;
            }

            if (le.mainLightDirection.HasValue)
            {
                directionalLight.transform.rotation = Quaternion.LookRotation(le.mainLightDirection.Value);
            }

            if (le.mainLightIntensityLumens.HasValue)
            {
                directionalLight.intensity = Mathf.Clamp(le.mainLightIntensityLumens.Value / 1000f, 0.35f, 2.0f);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace DesignLens.AR
{
    /// <summary>
    /// Attaches AR Foundation spatial anchors to placed furniture so objects remain
    /// locked to the physical room as the user walks around.
    /// Uses AttachAnchor / AddComponent&lt;ARAnchor&gt; for AR Foundation 4.2.10 compatibility.
    /// </summary>
    public static class ARAnchorHelper
    {
        public static ARAnchor AttachToPlaneOrWorld(
            GameObject target,
            Pose worldPose,
            ARPlane hitPlane,
            ARAnchorManager anchorManager)
        {
            if (target == null) return null;

            target.transform.SetPositionAndRotation(worldPose.position, worldPose.rotation);

            // Remove stale anchor before re-anchoring after a move
            ARAnchor existing = target.GetComponent<ARAnchor>();
            if (existing != null)
            {
                Object.Destroy(existing);
            }

            if (anchorManager != null && anchorManager.enabled && hitPlane != null)
            {
                ARAnchor planeAnchor = anchorManager.AttachAnchor(hitPlane, worldPose);
                if (planeAnchor != null)
                {
                    target.transform.SetParent(planeAnchor.transform, true);
                    target.transform.SetPositionAndRotation(worldPose.position, worldPose.rotation);
                    return planeAnchor;
                }
            }

            // World-space ARAnchor fallback (safe on AR Foundation 4.2.x without deprecation warnings)
            if (anchorManager != null && anchorManager.enabled)
            {
                return target.AddComponent<ARAnchor>();
            }

            return null;
        }

        public static void DetachAnchor(GameObject target)
        {
            if (target == null) return;

            Transform parent = target.transform.parent;
            if (parent != null && parent.GetComponent<ARAnchor>() != null)
            {
                target.transform.SetParent(null, true);
                Object.Destroy(parent.gameObject);
            }

            ARAnchor direct = target.GetComponent<ARAnchor>();
            if (direct != null)
            {
                Object.Destroy(direct);
            }
        }
    }
}

using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Keeps a glare card on the camera, or spins a plume card about its own axis to face it.</summary>
    public sealed class FaceCamera : MonoBehaviour
    {
        public bool KeepForwardAxis;
        Camera cam;

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            Face(cam.transform);
        }

        public void Face(Transform view)
        {
            var away = transform.position - view.position;
            if (!KeepForwardAxis) { transform.rotation = Quaternion.LookRotation(away, view.up); return; }
            var axis = transform.parent.forward;
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(away, axis), axis);
        }
    }
}

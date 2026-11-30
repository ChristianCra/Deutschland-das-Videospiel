using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>Schräge Top-down-Kamera im Stil der frühen GTA-Teile, folgt dem Spieler weich.</summary>
    public class TopDownCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 16f, -11f);
        public float smoothTime = 0.15f;
        [Tooltip("Faktor auf den Abstand. Beim schnellen Fahren zoomt die Kamera raus.")]
        public float zoom = 1f;

        Vector3 _velocity;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.position + offset * (zoom * Core.GameSettings.CameraDistance01);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
            transform.LookAt(target.position + Vector3.up);
        }
    }
}

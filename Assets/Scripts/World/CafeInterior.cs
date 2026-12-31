using Deutschland.Core;
using UnityEngine;

namespace Deutschland.World
{
    internal sealed class CafeInterior : MonoBehaviour
    {
        Renderer _roof;
        Vector3 _size;
        WorldInteractable _counter;

        internal void Configure(Renderer roof, Vector3 size, WorldInteractable counter)
        {
            _roof = roof;
            _size = size;
            _counter = counter;
            if (_counter != null) _counter.enabled = false;
        }

        void Update()
        {
            var player = GameManager.Instance?.player;
            if (player == null) return;
            Vector3 local = transform.InverseTransformPoint(player.transform.position);
            bool inside = Mathf.Abs(local.x) < _size.x * .5f && Mathf.Abs(local.z) < _size.z * .5f &&
                local.y >= 0f && local.y < _size.y;
            _roof.enabled = !inside;
            if (_counter != null) _counter.enabled = inside;
        }
    }
}

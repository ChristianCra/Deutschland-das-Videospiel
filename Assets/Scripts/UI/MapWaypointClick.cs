using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Deutschland.UI
{
    // Attach to quest buttons as well so their labels do not hide part of the map.
    public sealed class MapWaypointClick : MonoBehaviour, IPointerClickHandler
    {
        internal Action<PointerEventData> place;
        internal bool allowLeft;

        public void OnPointerClick(PointerEventData pointer)
        {
            if (pointer.dragging || !pointer.eligibleForClick) return;
            if (pointer.button == PointerEventData.InputButton.Right ||
                (allowLeft && pointer.button == PointerEventData.InputButton.Left))
                place?.Invoke(pointer);
        }
    }
}

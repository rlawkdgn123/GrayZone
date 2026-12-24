using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StatusEffectVisualPlacementOverride : MonoBehaviour
{
    [Serializable]
    private sealed class Entry
    {
        [SerializeField] private StatusEffectVisualSO m_visual;
        [SerializeField] private Vector3 m_localPositionOffset;
        [SerializeField] private Vector3 m_localScaleMultiplier = Vector3.one;

        public StatusEffectVisualSO Visual => m_visual;
        public Vector3 LocalPositionOffset => m_localPositionOffset;
        public Vector3 LocalScaleMultiplier => m_localScaleMultiplier;
    }

    [SerializeField] private List<Entry> m_entries = new List<Entry>();

    public bool TryGetPlacement(
        StatusEffectVisualSO visual,
        out Vector3 positionOffset,
        out Vector3 scaleMultiplier)
    {
        for (int i = 0; i < m_entries.Count; i++)
        {
            Entry entry = m_entries[i];
            if (entry != null && entry.Visual == visual)
            {
                positionOffset = entry.LocalPositionOffset;
                scaleMultiplier = entry.LocalScaleMultiplier;
                return true;
            }
        }

        positionOffset = Vector3.zero;
        scaleMultiplier = Vector3.one;
        return false;
    }
}

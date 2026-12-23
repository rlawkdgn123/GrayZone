using UnityEngine;

/// <summary>Forwards reload animation events from the marksman's model Animator to its controller.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class DefenseMarksmanReloadEvents : MonoBehaviour
{
    private DefenseMarksmanController m_owner;

    internal void Initialize(DefenseMarksmanController owner)
    {
        m_owner = owner;
    }

    public void ReloadWeaponClip()
    {
        m_owner?.ReloadWeaponClip();
    }

    public void ReloadInsertClip()
    {
        m_owner?.ReloadInsertClip();
    }

    public void Reload()
    {
        m_owner?.Reload();
    }
}

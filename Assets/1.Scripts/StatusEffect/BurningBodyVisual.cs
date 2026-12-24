using System;
using UnityEngine;

// Spawned and pooled by StatusEffectContainer. Keep the emitters under the pooled
// root, not the bones, so removing the status also stops every flame immediately.
[DisallowMultipleComponent]
public sealed class BurningBodyVisual : MonoBehaviour
{
    [Serializable]
    private struct Mount
    {
        public HumanBodyBones bone;
        public Vector3 offset;
        public Quaternion rotation;
        public float size;
    }

    [Serializable]
    private struct Rig
    {
        public Avatar avatar;
        public Mount[] mounts;
    }

    [SerializeField] private GameObject m_flame;
    [SerializeField] private Rig[] m_rigs;

    private Mount[] m_mounts;
    private Transform[] m_bones;
    private Transform[] m_flames;

    private void OnEnable()
    {
        if (m_mounts == null)
        {
            var owner = GetComponentInParent<StatusEffectContainer>();
            if (owner == null || m_flame == null)
                return;

            foreach (var animator in owner.GetComponentsInChildren<Animator>(true))
            {
                if (Bind(animator))
                    break;
            }

            if (m_mounts == null)
                Bind(owner.GetComponentInParent<Animator>());
        }

        UpdatePose();
    }

    private bool Bind(Animator animator)
    {
        if (animator == null || !animator.isHuman)
            return false;

        foreach (var rig in m_rigs)
        {
            if (rig.avatar != animator.avatar)
                continue;

            m_mounts = rig.mounts;
            m_bones = new Transform[m_mounts.Length];
            m_flames = new Transform[m_mounts.Length];
            for (int i = 0; i < m_mounts.Length; i++)
            {
                var mount = m_mounts[i];
                var bone = animator.GetBoneTransform(mount.bone);
                if (!bone)
                    continue;

                m_bones[i] = bone;
                var flame = Instantiate(m_flame, bone.TransformPoint(mount.offset), bone.rotation * mount.rotation);
                flame.transform.localScale = Vector3.one * mount.size;
                flame.transform.SetParent(transform, true);
                foreach (var system in flame.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = system.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }

                m_flames[i] = flame.transform;
            }
            return true;
        }
        return false;
    }

    private void LateUpdate()
    {
        UpdatePose();
    }

    private void UpdatePose()
    {
        if (m_mounts == null)
            return;

        for (int i = 0; i < m_mounts.Length; i++)
        {
            var bone = m_bones[i];
            if (bone && m_flames[i])
                m_flames[i].SetPositionAndRotation(bone.TransformPoint(m_mounts[i].offset), bone.rotation * m_mounts[i].rotation);
        }
    }
}

using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class ShelterDohyeonIdlePosture : MonoBehaviour
{
    private static readonly int Idle = Animator.StringToHash("Base Layer.Dialogue_31_Idle_2");
    [SerializeField, Range(0f, 15f)] private float forwardDegrees = 8f;
    [SerializeField, Range(0f, .10f)] private float hipsForwardMeters = .07f;
    private Animator animator;
    private Transform spine, hips;
    private Leg left, right;
    private Vector3 animatedHipsPosition;
    private Quaternion animatedLocalRotation;
    private bool applied;
    private bool hipsApplied;

    private sealed class Leg
    {
        private readonly Transform thigh, shin, foot;
        private Quaternion thighLocal, shinLocal, footLocal, footWorld;
        private Vector3 footPosition, kneeForward;

        public Leg(Animator a, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones ankle)
        {
            thigh = a.GetBoneTransform(upper);
            shin = a.GetBoneTransform(lower);
            foot = a.GetBoneTransform(ankle);
        }

        public bool Valid => thigh && shin && foot;

        public void Capture(Vector3 forward)
        {
            thighLocal = thigh.localRotation;
            shinLocal = shin.localRotation;
            footLocal = foot.localRotation;
            footWorld = foot.rotation;
            footPosition = foot.position;
            // The animated legs are nearly straight; derive a stable bend direction
            // from the character rather than amplifying tiny knee-plane changes.
            kneeForward = forward;
        }

        public void Plant()
        {
            Vector3 start = thigh.position, delta = footPosition - start;
            float upper = Vector3.Distance(start, shin.position);
            float lower = Vector3.Distance(shin.position, foot.position);
            if (delta.sqrMagnitude < 1e-8f || upper < .0001f || lower < .0001f) return;
            Vector3 axis = delta.normalized;
            float length = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .00001f, upper + lower);
            float along = (upper * upper - lower * lower + length * length) / (2f * length);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 knee = start + axis * along + Vector3.ProjectOnPlane(kneeForward, axis).normalized * bend;
            thigh.rotation = Quaternion.FromToRotation(shin.position - start, knee - start) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, footPosition - shin.position) * shin.rotation;
            foot.rotation = footWorld;
        }

        public void Restore()
        {
            thigh.localRotation = thighLocal;
            shin.localRotation = shinLocal;
            foot.localRotation = footLocal;
        }
    }

    private void Awake() => animator = GetComponent<Animator>();

    // Remove last frame's offset before the Animator samples again (also works when culled).
    private void Update() => Restore();
    private void OnDisable() => Restore();

    private void Restore()
    {
        if (applied && spine != null)
            spine.localRotation = animatedLocalRotation;
        if (hipsApplied && hips)
        {
            hips.localPosition = animatedHipsPosition;
            left.Restore();
            right.Restore();
        }
        hipsApplied = false;
        applied = false;
    }

    private void LateUpdate()
    {
        if (!animator.isActiveAndEnabled || !animator.isInitialized || !animator.isHuman ||
            animator.GetCurrentAnimatorStateInfo(0).fullPathHash != Idle || animator.IsInTransition(0))
            return;

        if (spine == null)
        {
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            left = new Leg(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            right = new Leg(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        }
        if (spine == null) return;

        if (hipsForwardMeters > 0 && hips && left.Valid && right.Valid)
        {
            Vector3 forward = transform.forward;
            animatedHipsPosition = hips.localPosition;
            left.Capture(forward);
            right.Capture(forward);
            hips.position += forward * hipsForwardMeters;
            left.Plant();
            right.Plant();
            hipsApplied = true;
        }
        animatedLocalRotation = spine.localRotation;
        spine.rotation = Quaternion.AngleAxis(forwardDegrees, transform.right) * spine.rotation;
        applied = true;
    }
}

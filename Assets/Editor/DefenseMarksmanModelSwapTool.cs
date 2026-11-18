using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;

public static class DefenseMarksmanModelSwapTool
{
    private const string MenuRoot = "GrayZone/Defense/";
    private const string BodyObjectName = "Marksman_Model_Body";
    private const string HeadObjectName = "Marksman_Model_Head";
    private const string PreservedRigObjectName = "Marksman_Model_Rig";

    private readonly struct SwapEntry
    {
        public SwapEntry(string prefabPath, string modelPath, bool preserveSourceRig = false)
        {
            PrefabPath = prefabPath;
            ModelPath = modelPath;
            PreserveSourceRig = preserveSourceRig;
        }

        public string PrefabPath { get; }
        public string ModelPath { get; }
        public bool PreserveSourceRig { get; }
    }

    private static readonly SwapEntry[] Entries =
    {
        new(
            "Assets/2.Prefabs/Enemy/Defense/NPC/Defense_NPC_A_01.prefab",
            "Assets/3.Resources/Character/New_NPC/NPC_03/NPC_03_rig.Fbx"),
        new(
            "Assets/2.Prefabs/Enemy/Defense/NPC/Defense_NPC_A_02.prefab",
            "Assets/3.Resources/Character/New_NPC/NPC_02/NPC_02_polished_T_pose.fbx",
            preserveSourceRig: true),
        new(
            "Assets/2.Prefabs/Enemy/Defense/NPC/Defense_NPC_B_01.prefab",
            "Assets/3.Resources/Character/New_NPC/NPC_01/NPC_01_rig_fix.fbx"),
        new(
            "Assets/2.Prefabs/Enemy/Defense/NPC/Defense_NPC_B_02.prefab",
            "Assets/3.Resources/Character/New_NPC/NPC_04/NPC_04_rig.Fbx")
    };

    [MenuItem(MenuRoot + "Apply New Marksman Models")]
    public static void ApplyNewModels()
    {
        foreach (SwapEntry entry in Entries)
        {
            Apply(entry);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ValidateModels();
        Debug.Log("[DefenseMarksmanModelSwapTool] 지정사수 4명의 신규 NPC 모델 적용을 완료했습니다.");
    }

    [MenuItem(MenuRoot + "Repair NPC02 Marksman Rig")]
    public static void RepairNpc02Rig()
    {
        SwapEntry entry = Entries.Single(item => item.PreserveSourceRig);
        Apply(entry);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Validate(entry);
        Debug.Log("[DefenseMarksmanModelSwapTool] NPC02 원본 Armature 보존 방식으로 지정사수 모델을 복구했습니다.");
    }

    [MenuItem(MenuRoot + "Validate Marksman Models")]
    public static void ValidateModels()
    {
        foreach (SwapEntry entry in Entries)
        {
            Validate(entry);
        }

        Debug.Log("[DefenseMarksmanModelSwapTool] 지정사수 4명의 Avatar, 몸통/머리 메시, 본과 전투 참조 검증을 통과했습니다.");
    }

    private static void Apply(SwapEntry entry)
    {
        GameObject sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(entry.ModelPath);
        if (sourceModel == null)
        {
            throw new InvalidOperationException($"신규 NPC 모델을 찾지 못했습니다: {entry.ModelPath}");
        }

        Animator sourceAnimator = sourceModel.GetComponentInChildren<Animator>(true);
        SkinnedMeshRenderer[] sourceRenderers = sourceModel.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        SkinnedMeshRenderer sourceBody = FindRenderer(sourceRenderers, "body");
        SkinnedMeshRenderer sourceHead = FindRenderer(sourceRenderers, "head");
        if (sourceAnimator == null || sourceAnimator.avatar == null || sourceBody == null || sourceHead == null)
        {
            throw new InvalidOperationException($"신규 NPC 모델의 Avatar 또는 몸통/머리 메시 구성이 올바르지 않습니다: {entry.ModelPath}");
        }

        GameObject root = PrefabUtility.LoadPrefabContents(entry.PrefabPath);
        try
        {
            Animator targetAnimator = root.GetComponent<Animator>();
            DefenseMarksmanController controller = root.GetComponent<DefenseMarksmanController>();
            if (targetAnimator == null || controller == null)
            {
                throw new InvalidOperationException($"지정사수 루트의 Animator 또는 전투 컨트롤러가 없습니다: {entry.PrefabPath}");
            }

            if (entry.PreserveSourceRig)
            {
                ApplyPreservedSourceRig(root, sourceModel, sourceAnimator, targetAnimator, controller, entry.PrefabPath);
            }
            else
            {
                Dictionary<string, Transform> targetBones = BuildTransformMap(root.transform);
                SkinnedMeshRenderer targetBody = FindOrCreateBodyRenderer(root);
                SkinnedMeshRenderer targetHead = FindOrCreateRenderer(root, targetBody.transform.parent, HeadObjectName);

                CopyRenderer(sourceBody, targetBody, targetBones);
                CopyRenderer(sourceHead, targetHead, targetBones);
                targetAnimator.avatar = sourceAnimator.avatar;
            }

            if (!PrefabUtility.SaveAsPrefabAsset(root, entry.PrefabPath, out bool saved) || !saved)
            {
                throw new InvalidOperationException($"지정사수 프리팹 저장에 실패했습니다: {entry.PrefabPath}");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void Validate(SwapEntry entry)
    {
        GameObject sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(entry.ModelPath);
        GameObject targetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.PrefabPath);
        if (sourceModel == null || targetPrefab == null)
        {
            throw new InvalidOperationException($"검증할 에셋을 찾지 못했습니다: {entry.PrefabPath}");
        }

        if (entry.PreserveSourceRig)
        {
            ValidatePreservedSourceRig(sourceModel, targetPrefab, entry.PrefabPath);
            return;
        }

        Animator sourceAnimator = sourceModel.GetComponentInChildren<Animator>(true);
        Animator targetAnimator = targetPrefab.GetComponent<Animator>();
        DefenseMarksmanController controller = targetPrefab.GetComponent<DefenseMarksmanController>();
        SkinnedMeshRenderer sourceBody = FindRenderer(sourceModel.GetComponentsInChildren<SkinnedMeshRenderer>(true), "body");
        SkinnedMeshRenderer sourceHead = FindRenderer(sourceModel.GetComponentsInChildren<SkinnedMeshRenderer>(true), "head");
        SkinnedMeshRenderer targetBody = targetPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .FirstOrDefault(renderer => renderer.name == BodyObjectName);
        SkinnedMeshRenderer targetHead = targetPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .FirstOrDefault(renderer => renderer.name == HeadObjectName);

        Require(sourceAnimator != null && targetAnimator != null && targetAnimator.avatar == sourceAnimator.avatar,
            $"Avatar가 신규 모델과 다릅니다: {entry.PrefabPath}");
        Require(controller != null, $"전투 컨트롤러가 없습니다: {entry.PrefabPath}");
        ValidateControllerReferences(controller, entry.PrefabPath);
        ValidateRenderer(sourceBody, targetBody, entry.PrefabPath, "몸통");
        ValidateRenderer(sourceHead, targetHead, entry.PrefabPath, "머리");
    }

    private static void ApplyPreservedSourceRig(
        GameObject root,
        GameObject sourceModel,
        Animator sourceAnimatorAsset,
        Animator legacyAnimator,
        DefenseMarksmanController controller,
        string prefabPath)
    {
        SerializedObject serializedController = new(controller);
        Gun weapon = serializedController.FindProperty("m_weapon")?.objectReferenceValue as Gun;
        if (weapon == null)
        {
            throw new InvalidOperationException($"NPC02 지정사수의 무기 참조를 찾지 못했습니다: {prefabPath}");
        }

        Transform weaponTransform = weapon.transform;
        Vector3 weaponLocalPosition = weaponTransform.localPosition;
        Quaternion weaponLocalRotation = weaponTransform.localRotation;
        Vector3 weaponLocalScale = weaponTransform.localScale;

        Transform existingRig = root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == PreservedRigObjectName);
        if (existingRig != null)
        {
            UnityEngine.Object.DestroyImmediate(existingRig.gameObject);
        }

        DisableLegacyRenderers(root);

        GameObject rig = PrefabUtility.InstantiatePrefab(sourceModel, root.scene) as GameObject;
        if (rig == null)
        {
            throw new InvalidOperationException($"NPC02 원본 리그 인스턴스 생성에 실패했습니다: {prefabPath}");
        }

        if (PrefabUtility.IsPartOfPrefabInstance(rig))
        {
            PrefabUtility.UnpackPrefabInstance(
                rig,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);
        }

        rig.name = PreservedRigObjectName;
        rig.transform.SetParent(root.transform, false);
        rig.transform.localPosition = Vector3.zero;
        rig.transform.localRotation = Quaternion.identity;
        rig.transform.localScale = Vector3.one;

        Animator rigAnimator = rig.GetComponent<Animator>() ?? rig.GetComponentInChildren<Animator>(true);
        if (rigAnimator == null || rigAnimator.avatar == null || !rigAnimator.avatar.isHuman)
        {
            throw new InvalidOperationException($"NPC02 원본 리그의 Humanoid Animator를 찾지 못했습니다: {prefabPath}");
        }

        rigAnimator.runtimeAnimatorController = legacyAnimator.runtimeAnimatorController;
        rigAnimator.applyRootMotion = false;
        rigAnimator.cullingMode = legacyAnimator.cullingMode;
        rigAnimator.updateMode = legacyAnimator.updateMode;
        legacyAnimator.enabled = false;

        Transform rightHand = FindTransform(rig.transform, "CC_Base_R_Hand");
        Transform head = FindTransform(rig.transform, "CC_Base_Head");
        if (rightHand == null || head == null)
        {
            throw new InvalidOperationException($"NPC02 원본 리그에서 오른손 또는 머리 본을 찾지 못했습니다: {prefabPath}");
        }

        weaponTransform.localScale = weaponLocalScale;
        ConfigureWeaponConstraint(weaponTransform, rightHand, weaponLocalPosition, weaponLocalRotation);

        serializedController.FindProperty("m_animator").objectReferenceValue = rigAnimator;
        serializedController.FindProperty("m_eyePoint").objectReferenceValue = head;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        Require(rigAnimator.avatar == sourceAnimatorAsset.avatar,
            $"NPC02 원본 Avatar가 보존되지 않았습니다: {prefabPath}");
    }

    private static void ConfigureWeaponConstraint(
        Transform weaponTransform,
        Transform rightHand,
        Vector3 localPosition,
        Quaternion localRotation)
    {
        ParentConstraint constraint = weaponTransform.GetComponent<ParentConstraint>();
        if (constraint == null)
        {
            constraint = weaponTransform.gameObject.AddComponent<ParentConstraint>();
        }

        constraint.constraintActive = false;
        while (constraint.sourceCount > 0)
        {
            constraint.RemoveSource(0);
        }

        constraint.AddSource(new ConstraintSource
        {
            sourceTransform = rightHand,
            weight = 1f
        });
        constraint.SetTranslationOffset(0, localPosition);
        constraint.SetRotationOffset(0, localRotation.eulerAngles);
        constraint.weight = 1f;
        constraint.locked = true;
        constraint.constraintActive = true;
    }

    private static void DisableLegacyRenderers(GameObject root)
    {
        foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name == BodyObjectName || renderer.name == HeadObjectName)
            {
                renderer.enabled = false;
            }
        }
    }

    private static void ValidatePreservedSourceRig(
        GameObject sourceModel,
        GameObject targetPrefab,
        string prefabPath)
    {
        Transform rig = targetPrefab.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == PreservedRigObjectName);
        Require(rig != null, $"NPC02 원본 리그가 없습니다: {prefabPath}");

        Animator sourceAnimator = sourceModel.GetComponentInChildren<Animator>(true);
        Animator rigAnimator = rig.GetComponent<Animator>() ?? rig.GetComponentInChildren<Animator>(true);
        Animator legacyAnimator = targetPrefab.GetComponent<Animator>();
        DefenseMarksmanController controller = targetPrefab.GetComponent<DefenseMarksmanController>();
        Require(sourceAnimator != null && rigAnimator != null && rigAnimator.avatar == sourceAnimator.avatar,
            $"NPC02 원본 Avatar가 보존되지 않았습니다: {prefabPath}");
        Require(legacyAnimator != null && !legacyAnimator.enabled,
            $"NPC02의 기존 Animator가 비활성화되지 않았습니다: {prefabPath}");
        Require(controller != null, $"전투 컨트롤러가 없습니다: {prefabPath}");

        SkinnedMeshRenderer sourceBody = FindRenderer(sourceModel.GetComponentsInChildren<SkinnedMeshRenderer>(true), "body");
        SkinnedMeshRenderer sourceHead = FindRenderer(sourceModel.GetComponentsInChildren<SkinnedMeshRenderer>(true), "head");
        SkinnedMeshRenderer rigBody = FindRenderer(rig.GetComponentsInChildren<SkinnedMeshRenderer>(true), "body");
        SkinnedMeshRenderer rigHead = FindRenderer(rig.GetComponentsInChildren<SkinnedMeshRenderer>(true), "head");
        ValidatePreservedRenderer(sourceBody, rigBody, rig, prefabPath, "몸통");
        ValidatePreservedRenderer(sourceHead, rigHead, rig, prefabPath, "머리");

        SerializedObject serializedController = new(controller);
        Gun weapon = serializedController.FindProperty("m_weapon")?.objectReferenceValue as Gun;
        Transform eyePoint = serializedController.FindProperty("m_eyePoint")?.objectReferenceValue as Transform;
        Animator assignedAnimator = serializedController.FindProperty("m_animator")?.objectReferenceValue as Animator;
        Transform rightHand = FindTransform(rig, "CC_Base_R_Hand");
        ParentConstraint weaponConstraint = weapon != null ? weapon.GetComponent<ParentConstraint>() : null;
        Require(weapon != null && rightHand != null && weaponConstraint != null &&
                weaponConstraint.constraintActive && weaponConstraint.sourceCount == 1 &&
                weaponConstraint.GetSource(0).sourceTransform == rightHand,
            $"NPC02 총기가 원본 오른손 본을 추종하도록 연결되지 않았습니다: {prefabPath}");
        Require(eyePoint != null && eyePoint.IsChildOf(rig),
            $"NPC02 시야 기준점이 원본 리그에 연결되지 않았습니다: {prefabPath}");
        Require(assignedAnimator == rigAnimator,
            $"NPC02 전투 컨트롤러가 원본 Animator를 사용하지 않습니다: {prefabPath}");

        foreach (SkinnedMeshRenderer renderer in targetPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.transform.IsChildOf(rig))
            {
                continue;
            }

            Require(renderer.name != BodyObjectName && renderer.name != HeadObjectName || !renderer.enabled,
                $"NPC02의 잘못 바인딩된 기존 렌더러가 켜져 있습니다: {prefabPath}/{renderer.name}");
        }
    }

    private static void ValidatePreservedRenderer(
        SkinnedMeshRenderer source,
        SkinnedMeshRenderer target,
        Transform rigRoot,
        string prefabPath,
        string label)
    {
        Require(source != null && target != null, $"NPC02 {label} 렌더러가 없습니다: {prefabPath}");
        Require(target.enabled, $"NPC02 {label} 렌더러가 꺼져 있습니다: {prefabPath}");
        Require(target.sharedMesh == source.sharedMesh, $"NPC02 {label} 메시가 원본과 다릅니다: {prefabPath}");
        Require(target.bones.Length == source.bones.Length && target.bones.All(bone => bone != null && bone.IsChildOf(rigRoot)),
            $"NPC02 {label} 본이 원본 Armature 내부에 유지되지 않았습니다: {prefabPath}");
        Require(target.sharedMaterials.SequenceEqual(source.sharedMaterials),
            $"NPC02 {label} 재질이 원본과 다릅니다: {prefabPath}");
    }

    private static Transform FindTransform(Transform root, string objectName)
    {
        return root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == objectName);
    }

    private static SkinnedMeshRenderer FindOrCreateBodyRenderer(GameObject root)
    {
        SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        SkinnedMeshRenderer body = renderers.FirstOrDefault(renderer => renderer.name == BodyObjectName);
        if (body != null)
        {
            return body;
        }

        body = renderers.FirstOrDefault(renderer => renderer.name != HeadObjectName);
        if (body == null)
        {
            return FindOrCreateRenderer(root, root.transform, BodyObjectName);
        }

        body.gameObject.name = BodyObjectName;
        return body;
    }

    private static SkinnedMeshRenderer FindOrCreateRenderer(GameObject root, Transform parent, string objectName)
    {
        Transform existing = root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == objectName);
        if (existing != null)
        {
            SkinnedMeshRenderer existingRenderer = existing.GetComponent<SkinnedMeshRenderer>();
            if (existingRenderer != null)
            {
                return existingRenderer;
            }
        }

        GameObject rendererObject = new(objectName)
        {
            layer = root.layer
        };
        rendererObject.transform.SetParent(parent, false);
        return rendererObject.AddComponent<SkinnedMeshRenderer>();
    }

    private static void CopyRenderer(
        SkinnedMeshRenderer source,
        SkinnedMeshRenderer target,
        IReadOnlyDictionary<string, Transform> targetBones)
    {
        target.gameObject.name = source.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0
            ? HeadObjectName
            : BodyObjectName;
        target.transform.localPosition = source.transform.localPosition;
        target.transform.localRotation = source.transform.localRotation;
        target.transform.localScale = source.transform.localScale;
        target.sharedMesh = source.sharedMesh;
        target.sharedMaterials = source.sharedMaterials;
        target.bones = source.bones.Select(bone => ResolveTransform(targetBones, bone, source)).ToArray();
        target.rootBone = ResolveTransform(targetBones, source.rootBone, source);
        target.localBounds = source.localBounds;
        target.quality = source.quality;
        target.updateWhenOffscreen = source.updateWhenOffscreen;
        target.skinnedMotionVectors = source.skinnedMotionVectors;
        target.forceMatrixRecalculationPerRender = source.forceMatrixRecalculationPerRender;
        target.shadowCastingMode = source.shadowCastingMode;
        target.receiveShadows = source.receiveShadows;
        target.lightProbeUsage = source.lightProbeUsage;
        target.reflectionProbeUsage = source.reflectionProbeUsage;
        target.motionVectorGenerationMode = source.motionVectorGenerationMode;
        target.renderingLayerMask = source.renderingLayerMask;
        target.enabled = true;
    }

    private static Dictionary<string, Transform> BuildTransformMap(Transform root)
    {
        Dictionary<string, Transform> result = new(StringComparer.Ordinal);
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
        {
            if (!result.TryAdd(transform.name, transform)
                && transform.name.StartsWith("CC_Base_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"중복된 캐릭터 본 이름을 발견했습니다: {transform.name}");
            }
        }

        return result;
    }

    private static Transform ResolveTransform(
        IReadOnlyDictionary<string, Transform> targetBones,
        Transform sourceTransform,
        SkinnedMeshRenderer sourceRenderer)
    {
        if (sourceTransform != null && targetBones.TryGetValue(sourceTransform.name, out Transform target))
        {
            return target;
        }

        throw new InvalidOperationException(
            $"신규 모델의 본을 지정사수 리그에서 찾지 못했습니다: {sourceRenderer.name}/{sourceTransform?.name ?? "<null>"}");
    }

    private static SkinnedMeshRenderer FindRenderer(IEnumerable<SkinnedMeshRenderer> renderers, string namePart)
    {
        return renderers.FirstOrDefault(renderer =>
            renderer.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static void ValidateRenderer(
        SkinnedMeshRenderer source,
        SkinnedMeshRenderer target,
        string prefabPath,
        string label)
    {
        Require(source != null && target != null, $"{label} 렌더러가 없습니다: {prefabPath}");
        Require(target.enabled, $"{label} 렌더러가 꺼져 있습니다: {prefabPath}");
        Require(target.sharedMesh == source.sharedMesh, $"{label} 메시가 신규 모델과 다릅니다: {prefabPath}");
        Require(target.bones.Length == source.bones.Length && target.bones.All(bone => bone != null),
            $"{label} 본 연결이 올바르지 않습니다: {prefabPath}");
        Require(target.sharedMaterials.SequenceEqual(source.sharedMaterials),
            $"{label} 재질이 신규 모델과 다릅니다: {prefabPath}");
    }

    private static void ValidateControllerReferences(DefenseMarksmanController controller, string prefabPath)
    {
        SerializedObject serializedController = new(controller);
        Require(serializedController.FindProperty("m_weapon")?.objectReferenceValue != null,
            $"무기 참조가 끊겼습니다: {prefabPath}");
        Require(serializedController.FindProperty("m_eyePoint")?.objectReferenceValue != null,
            $"시야 기준점 참조가 끊겼습니다: {prefabPath}");
        Require(serializedController.FindProperty("m_animator")?.objectReferenceValue != null,
            $"Animator 참조가 끊겼습니다: {prefabPath}");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

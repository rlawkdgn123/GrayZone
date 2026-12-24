using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using Object = UnityEngine.Object;

public static class ShelterArmedIdlePrefabBuilder
{
    private const string OutputFolder = "Assets/2.Prefabs/Shelter/Characters";
    private const string ControllerPath = OutputFolder + "/Shelter_ArmedIdle.controller";
    private const string IdleClipPath = "Assets/3.Resources/Animation/Playerble/Idle/Narin_R_Idle.anim";

    private static readonly CharacterBuildDefinition[] Definitions =
    {
        new CharacterBuildDefinition(
            "Assets/2.Prefabs/Player/SeoHa.prefab",
            "SeoHa_Rig",
            OutputFolder + "/Shelter_Seoha_ArmedIdle.prefab",
            "Shelter_Seoha_ArmedIdle"),
        new CharacterBuildDefinition(
            "Assets/2.Prefabs/Player/ChungSol.prefab",
            "ChungSol_rig",
            OutputFolder + "/Shelter_ChungSol_ArmedIdle.prefab",
            "Shelter_ChungSol_ArmedIdle"),
    };

    [MenuItem("Tools/GrayZone/Shelter/Build Armed Idle Prefabs")]
    public static void BuildAllPrefabs()
    {
        EnsureOutputFolder();
        AnimatorController controller = GetOrCreateController();

        foreach (CharacterBuildDefinition definition in Definitions)
        {
            BuildPrefab(definition, controller);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ShelterArmedIdlePrefabBuilder] Shelter armed idle prefabs built successfully.");
    }

    private static AnimatorController GetOrCreateController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null)
        {
            return controller;
        }

        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        if (idleClip == null)
        {
            throw new InvalidOperationException($"Armed idle clip not found: {IdleClipPath}");
        }

        controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState state = stateMachine.AddState("Armed Idle");
        state.motion = idleClip;
        stateMachine.defaultState = state;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void BuildPrefab(CharacterBuildDefinition definition, RuntimeAnimatorController controller)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(definition.SourcePath);
        if (source == null)
        {
            throw new InvalidOperationException($"Source prefab not found: {definition.SourcePath}");
        }

        UnityEngine.SceneManagement.Scene previewScene =
            UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        GameObject instance = null;

        try
        {
            instance = PrefabUtility.InstantiatePrefab(source, previewScene) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException($"Could not instantiate source prefab: {definition.SourcePath}");
            }

            PrefabUtility.UnpackPrefabInstance(
                instance,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);

            instance.name = definition.OutputName;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;

            Transform modelRoot = FindDescendant(instance.transform, definition.ModelRootName);
            if (modelRoot == null)
            {
                throw new InvalidOperationException(
                    $"Model root '{definition.ModelRootName}' not found in {definition.SourcePath}");
            }

            RemoveUnneededRootChildren(instance.transform, modelRoot);
            RemoveRigLayer(modelRoot, "Rig Aim Layer");
            RemoveRigLayer(modelRoot, "Rig Grenade Layer");
            RemoveMuzzleEffects(modelRoot);
            RemoveGameplayComponents(instance);
            ConfigureAnimator(instance, controller);
            ConfigureHandRig(instance, modelRoot);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, definition.OutputPath);
            if (savedPrefab == null)
            {
                throw new InvalidOperationException($"Failed to save prefab: {definition.OutputPath}");
            }

            ValidatePrefab(definition.OutputPath, definition.ModelRootName);
        }
        finally
        {
            if (instance != null)
            {
                Object.DestroyImmediate(instance);
            }

            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }

    private static void RemoveUnneededRootChildren(Transform root, Transform modelRoot)
    {
        for (int index = root.childCount - 1; index >= 0; index--)
        {
            Transform child = root.GetChild(index);
            if (child != modelRoot)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }
    }

    private static void RemoveRigLayer(Transform modelRoot, string layerName)
    {
        Transform layer = FindDescendant(modelRoot, layerName);
        if (layer != null)
        {
            Object.DestroyImmediate(layer.gameObject);
        }
    }

    private static void RemoveMuzzleEffects(Transform modelRoot)
    {
        Transform[] muzzleObjects = modelRoot
            .GetComponentsInChildren<Transform>(true)
            .Where(transform => transform.name.StartsWith("MuzzleFlashPoint", StringComparison.Ordinal))
            .ToArray();

        foreach (Transform muzzleObject in muzzleObjects)
        {
            Object.DestroyImmediate(muzzleObject.gameObject);
        }
    }

    private static void RemoveGameplayComponents(GameObject root)
    {
        Transform[] transforms = root
            .GetComponentsInChildren<Transform>(true)
            .OrderByDescending(GetHierarchyDepth)
            .ToArray();

        // RequireComponent dependencies prevent prerequisites from being removed first.
        // Remove components in reverse order and repeat so dependent gameplay scripts go first.
        for (int pass = 0; pass < 3; pass++)
        {
            foreach (Transform target in transforms)
            {
                Component[] components = target.GetComponents<Component>();
                for (int index = components.Length - 1; index >= 0; index--)
                {
                    Component component = components[index];
                    if (component == null || IsRequiredDisplayComponent(component))
                    {
                        continue;
                    }

                    if (IsRemovableGameplayComponent(component))
                    {
                        Object.DestroyImmediate(component);
                    }
                }
            }
        }
    }

    private static bool IsRemovableGameplayComponent(Component component)
    {
        return component is Behaviour ||
               component is Collider ||
               component is Rigidbody ||
               component is ParticleSystem;
    }

    private static bool IsRequiredDisplayComponent(Component component)
    {
        if (component is Transform ||
            component is Animator ||
            component is Renderer ||
            component is MeshFilter ||
            component is LODGroup ||
            component is Cloth ||
            component is RigBuilder ||
            component is Rig ||
            component is TwoBoneIKConstraint)
        {
            return true;
        }

        Type type = component.GetType();
        string typeName = type.FullName ?? type.Name;
        return typeName.IndexOf("Spring", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void ConfigureAnimator(GameObject root, RuntimeAnimatorController controller)
    {
        Animator animator = root.GetComponent<Animator>();
        if (animator == null)
        {
            throw new InvalidOperationException($"Root Animator not found on {root.name}");
        }

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.updateMode = AnimatorUpdateMode.Normal;
    }

    private static void ConfigureHandRig(GameObject root, Transform modelRoot)
    {
        RigBuilder rigBuilder = root.GetComponent<RigBuilder>();
        Rig handRig = modelRoot
            .GetComponentsInChildren<Rig>(true)
            .FirstOrDefault(rig => rig.name == "Rig Hand Layer");

        if (rigBuilder == null || handRig == null)
        {
            throw new InvalidOperationException($"Hand Rig setup is incomplete on {root.name}");
        }

        handRig.weight = 1f;
        foreach (TwoBoneIKConstraint constraint in handRig.GetComponentsInChildren<TwoBoneIKConstraint>(true))
        {
            constraint.weight = 1f;
        }

        rigBuilder.layers = new List<RigLayer>
        {
            new RigLayer(handRig, true),
        };
    }

    private static void ValidatePrefab(string prefabPath, string modelRootName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Animator animator = prefab != null ? prefab.GetComponent<Animator>() : null;
        RigBuilder rigBuilder = prefab != null ? prefab.GetComponent<RigBuilder>() : null;
        Transform modelRoot = prefab != null ? FindDescendant(prefab.transform, modelRootName) : null;
        Rig handRig = modelRoot != null
            ? modelRoot.GetComponentsInChildren<Rig>(true).FirstOrDefault(rig => rig.name == "Rig Hand Layer")
            : null;

        if (prefab == null || animator == null || rigBuilder == null || handRig == null || rigBuilder.layers.Count != 1)
        {
            throw new InvalidOperationException($"Prefab validation failed: {prefabPath}");
        }

        int ikCount = handRig.GetComponentsInChildren<TwoBoneIKConstraint>(true).Length;
        if (ikCount != 2)
        {
            throw new InvalidOperationException(
                $"Expected two hand IK constraints but found {ikCount}: {prefabPath}");
        }

        Component[] unwantedComponents = prefab
            .GetComponentsInChildren<Component>(true)
            .Where(component =>
                component != null &&
                !IsRequiredDisplayComponent(component) &&
                IsRemovableGameplayComponent(component))
            .ToArray();

        if (unwantedComponents.Length > 0)
        {
            string componentNames = string.Join(", ", unwantedComponents.Select(component => component.GetType().Name));
            throw new InvalidOperationException(
                $"Unexpected gameplay components remain in {prefabPath}: {componentNames}");
        }
    }

    private static Transform FindDescendant(Transform root, string objectName)
    {
        return root
            .GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == objectName);
    }

    private static int GetHierarchyDepth(Transform transform)
    {
        int depth = 0;
        while (transform.parent != null)
        {
            depth++;
            transform = transform.parent;
        }

        return depth;
    }

    private static void EnsureOutputFolder()
    {
        string currentPath = "Assets";
        foreach (string folderName in OutputFolder.Split('/').Skip(1))
        {
            string nextPath = currentPath + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(currentPath, folderName);
            }

            currentPath = nextPath;
        }
    }

    private sealed class CharacterBuildDefinition
    {
        public CharacterBuildDefinition(
            string sourcePath,
            string modelRootName,
            string outputPath,
            string outputName)
        {
            SourcePath = sourcePath;
            ModelRootName = modelRootName;
            OutputPath = outputPath;
            OutputName = outputName;
        }

        public string SourcePath { get; }
        public string ModelRootName { get; }
        public string OutputPath { get; }
        public string OutputName { get; }
    }
}

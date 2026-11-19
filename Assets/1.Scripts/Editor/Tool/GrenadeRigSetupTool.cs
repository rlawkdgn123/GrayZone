#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityCliConnector;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.SceneManagement;

namespace GrayZone.EditorTools
{
    /// <summary>플레이어 3종의 수류탄 전용 오른팔 보정 리그를 생성하거나 복구합니다.</summary>
    [UnityCliTool(Name = "gz_setup_grenade_rigs", Group = "GrayZone",
        Description = "나린/청솔/서하 프리팹에 수류탄 전용 Rig, 오른팔 Two Bone IK, 제어 컴포넌트를 구성합니다.")]
    public static class GrenadeRigSetupTool
    {
        private const string ReferencePrefabPath = "Assets/2.Prefabs/Player/Narin.prefab";
        private const string ReferenceClipPath =
            "Assets/3.Resources/Animation/Playerble/Grenade/Idle/Grenade_Aim_Idle.anim";
        private const string RigObjectName = "Rig Grenade Layer";
        private const string ConstraintObjectName = "Grenade Right Hand IK";
        private const string TargetRootName = "Grenade IK Targets";
        private const string TargetName = "Grenade Right Hand Target";
        private const string HintName = "Grenade Right Elbow Hint";
        private const string FinalCombatScenePath =
            "Assets/0.Scenes/Final/Shelter_Defense_Integrated.unity";

        private static readonly string[] PlayerPrefabPaths =
        {
            "Assets/2.Prefabs/Player/Narin.prefab",
            "Assets/2.Prefabs/Player/ChungSol.prefab",
            "Assets/2.Prefabs/Player/SeoHa.prefab",
        };

        private readonly struct ReferencePose
        {
            public ReferencePose(Vector3 target, Vector3 hint, Quaternion rotation)
            {
                TargetPerArmLength = target;
                HintPerArmLength = hint;
                HandRotationInChestSpace = rotation;
            }

            public Vector3 TargetPerArmLength { get; }
            public Vector3 HintPerArmLength { get; }
            public Quaternion HandRotationInChestSpace { get; }
        }

        [MenuItem("Tools/GrayZone/Player/Setup Grenade Rigs")]
        public static void SetupFromMenu()
        {
            IReadOnlyList<string> results = SetupAll();
            Debug.Log("[GrenadeRigSetup] " + string.Join("\n", results));
        }

        public static object HandleCommand(JObject _)
        {
            try
            {
                IReadOnlyList<string> results = SetupAll();
                return new SuccessResponse("수류탄 전용 리그 구성을 완료했습니다.", results);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return new ErrorResponse($"수류탄 리그 구성 실패: {exception.Message}");
            }
        }

        private static IReadOnlyList<string> SetupAll()
        {
            ReferencePose referencePose = CaptureReferencePose();
            var results = new List<string>();

            foreach (string prefabPath in PlayerPrefabPaths)
            {
                results.Add(ConfigurePrefab(prefabPath, referencePose));
            }

            AssetDatabase.SaveAssets();
            results.Add(RepairFinalSceneSeoHaRig());
            return results;
        }

        /// <summary>
        /// Final 전투 씬의 서하는 프리팹 기본 모델 대신 새 <c>Seoha_rig</c>와 Avatar를 씁니다.
        /// 프리팹 리그는 비활성 구형 모델의 본을 계속 가리키므로, 현재 Animator 본으로 씬 전용 리그를 다시 만듭니다.
        /// </summary>
        private static string RepairFinalSceneSeoHaRig()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.OpenScene(FinalCombatScenePath, OpenSceneMode.Additive);
            try
            {
                GrenadePoseRigController controller = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GrenadePoseRigController>(true))
                    .FirstOrDefault(candidate => candidate.name == "SeoHa");
                if (controller == null)
                {
                    throw new InvalidOperationException("Final 전투 씬에서 SeoHa를 찾지 못했습니다.");
                }

                GameObject characterRoot = controller.gameObject;
                Animator animator = characterRoot.GetComponent<Animator>();
                ValidateHumanoid(animator, FinalCombatScenePath + "/SeoHa");

                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Transform activeModelRoot = ResolveModelRoot(hips, characterRoot.transform);
                Transform oldModelRoot = characterRoot.transform.Cast<Transform>()
                    .FirstOrDefault(child => child.name == "SeoHa_Rig");
                if (oldModelRoot == null || oldModelRoot == activeModelRoot)
                {
                    throw new InvalidOperationException("서하 구형 모델 또는 교체된 활성 모델을 구분하지 못했습니다.");
                }

                Transform activeChest = ResolveChest(animator);
                Transform activeRightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                Transform oldHeldSocket = oldModelRoot.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(candidate => candidate.name == "Grenade Held Socket");
                Transform activeHeldSocket = activeRightHand.Cast<Transform>()
                    .FirstOrDefault(candidate => candidate.name == "Grenade Held Socket");
                if (activeHeldSocket == null)
                {
                    activeHeldSocket = FindOrCreateDirectChild(activeRightHand, "Grenade Held Socket");
                    if (oldHeldSocket != null)
                    {
                        CopyLocalTransform(oldHeldSocket, activeHeldSocket);
                    }
                }

                Gun oldGun = oldModelRoot.GetComponentInChildren<Gun>(true);
                if (oldGun == null)
                {
                    throw new InvalidOperationException("서하 구형 모델에서 DMR Gun을 찾지 못했습니다.");
                }

                Gun activeGun = activeRightHand.GetComponentInChildren<Gun>(true);
                if (activeGun == null)
                {
                    GameObject gunObject = UnityEngine.Object.Instantiate(
                        oldGun.gameObject,
                        activeRightHand,
                        false);
                    gunObject.name = oldGun.gameObject.name;
                    gunObject.transform.localPosition = oldGun.transform.localPosition;
                    gunObject.transform.localRotation = oldGun.transform.localRotation;
                    gunObject.transform.localScale = oldGun.transform.localScale;
                    gunObject.SetActive(true);
                    activeGun = gunObject.GetComponent<Gun>();
                }

                Rig oldHandRig = oldModelRoot.GetComponentsInChildren<Rig>(true)
                    .FirstOrDefault(rig => rig.name == "Rig Hand Layer");
                Rig oldAimRig = oldModelRoot.GetComponentsInChildren<Rig>(true)
                    .FirstOrDefault(rig => rig.name == "Rig Aim Layer");
                Rig oldGrenadeRig = oldModelRoot.GetComponentsInChildren<Rig>(true)
                    .FirstOrDefault(rig => rig.name == RigObjectName);
                if (oldHandRig == null || oldAimRig == null || oldGrenadeRig == null)
                {
                    throw new InvalidOperationException("서하 구형 모델에서 복사할 Hand/Aim/Grenade Rig를 찾지 못했습니다.");
                }

                Rig handRig = ConfigureSceneHandRig(
                    activeModelRoot,
                    activeChest,
                    activeGun.transform,
                    animator,
                    oldHandRig);
                Rig aimRig = ConfigureSceneAimRig(activeModelRoot, animator, oldAimRig);
                Rig grenadeRig = ConfigureSceneGrenadeRig(
                    activeModelRoot,
                    activeChest,
                    animator,
                    oldGrenadeRig);

                RigBuilder builder = characterRoot.GetComponent<RigBuilder>();
                builder.layers = new List<RigLayer>
                {
                    new RigLayer(handRig, true),
                    new RigLayer(aimRig, true),
                    new RigLayer(grenadeRig, true),
                };

                AimController aimController = characterRoot.GetComponent<AimController>();
                SerializedObject aimObject = new SerializedObject(aimController);
                aimObject.FindProperty("m_handRig").objectReferenceValue = handRig;
                aimObject.FindProperty("m_aimRig").objectReferenceValue = aimRig;
                aimObject.ApplyModifiedPropertiesWithoutUndo();

                SerializedObject grenadeControllerObject = new SerializedObject(controller);
                grenadeControllerObject.FindProperty("m_grenadeRig").objectReferenceValue = grenadeRig;
                grenadeControllerObject.ApplyModifiedPropertiesWithoutUndo();

                ExplosiveProjectileShooter seoHaShooter = characterRoot.GetComponent<ExplosiveProjectileShooter>();
                ConfigureHeldSocket(seoHaShooter, activeHeldSocket);

                ExplosiveProjectileShooter chungSolShooter = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<ExplosiveProjectileShooter>(true))
                    .FirstOrDefault(candidate => candidate.name == "ChungSol");
                if (chungSolShooter == null)
                {
                    throw new InvalidOperationException("Final 전투 씬에서 ChungSol 투척 컴포넌트를 찾지 못했습니다.");
                }

                SerializedObject chungSolShooterObject = new SerializedObject(chungSolShooter);
                Transform chungSolHeldSocket =
                    chungSolShooterObject.FindProperty("m_heldGrenadeSocket").objectReferenceValue as Transform;
                if (chungSolHeldSocket == null || !chungSolHeldSocket.gameObject.activeInHierarchy)
                {
                    Animator chungSolAnimator = chungSolShooter.GetComponent<Animator>();
                    ValidateHumanoid(chungSolAnimator, FinalCombatScenePath + "/ChungSol");
                    Transform chungSolRightHand = chungSolAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                    chungSolHeldSocket = FindOrCreateDirectChild(chungSolRightHand, "Grenade Held Socket");
                }

                ConfigureHeldSocket(chungSolShooter, chungSolHeldSocket);

                EditorUtility.SetDirty(builder);
                EditorUtility.SetDirty(aimController);
                EditorUtility.SetDirty(controller);
                EditorUtility.SetDirty(seoHaShooter);
                EditorUtility.SetDirty(chungSolShooter);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new InvalidOperationException("Final 전투 씬 저장에 실패했습니다.");
                }

                return "Final/Shelter_Defense_Integrated: SeoHa 활성 모델 기준 Hand/Aim/Grenade Rig 재연결 완료";
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                {
                    SceneManager.SetActiveScene(previousActiveScene);
                }
            }
        }

        private static void ConfigureHeldSocket(
            ExplosiveProjectileShooter shooter,
            Transform heldSocket)
        {
            if (shooter == null || heldSocket == null)
            {
                throw new InvalidOperationException("투척 컴포넌트 또는 Grenade Held Socket을 찾지 못했습니다.");
            }

            SerializedObject shooterObject = new SerializedObject(shooter);
            shooterObject.FindProperty("m_heldGrenadeSocket").objectReferenceValue = heldSocket;
            shooterObject.FindProperty("m_snapHeldVisualPositionToSocket").boolValue = true;
            shooterObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Rig ConfigureSceneHandRig(
            Transform modelRoot,
            Transform chest,
            Transform gun,
            Animator animator,
            Rig sourceRig)
        {
            Transform rigTransform = FindOrCreateDirectChild(modelRoot, "Rig Hand Layer");
            rigTransform.gameObject.SetActive(true);
            Rig rig = GetOrAddComponent<Rig>(rigTransform.gameObject);
            rig.weight = sourceRig.weight;

            Transform hintRoot = FindOrCreateDirectChild(chest, "IK Hint Root");
            ConfigureSceneHandConstraint(
                rigTransform,
                hintRoot,
                gun,
                animator,
                sourceRig,
                "Left Hand IK",
                HumanBodyBones.LeftUpperArm,
                HumanBodyBones.LeftLowerArm,
                HumanBodyBones.LeftHand);
            ConfigureSceneHandConstraint(
                rigTransform,
                hintRoot,
                gun,
                animator,
                sourceRig,
                "Right Hand IK",
                HumanBodyBones.RightUpperArm,
                HumanBodyBones.RightLowerArm,
                HumanBodyBones.RightHand);
            return rig;
        }

        private static void ConfigureSceneHandConstraint(
            Transform rigTransform,
            Transform hintRoot,
            Transform gun,
            Animator animator,
            Rig sourceRig,
            string constraintName,
            HumanBodyBones rootBone,
            HumanBodyBones midBone,
            HumanBodyBones tipBone)
        {
            TwoBoneIKConstraint source = sourceRig.GetComponentsInChildren<TwoBoneIKConstraint>(true)
                .First(constraint => constraint.name == constraintName);
            Transform target = gun.Cast<Transform>().FirstOrDefault(child => child.name == constraintName);
            if (target == null)
            {
                throw new InvalidOperationException($"활성 DMR에서 {constraintName} Target을 찾지 못했습니다.");
            }

            Transform sourceHint = source.data.hint;
            Transform hint = FindOrCreateDirectChild(hintRoot, sourceHint.name);
            CopyLocalTransform(sourceHint, hint);

            Transform constraintTransform = FindOrCreateDirectChild(rigTransform, constraintName);
            TwoBoneIKConstraint constraint = GetOrAddComponent<TwoBoneIKConstraint>(constraintTransform.gameObject);
            TwoBoneIKConstraintData data = source.data;
            data.root = animator.GetBoneTransform(rootBone);
            data.mid = animator.GetBoneTransform(midBone);
            data.tip = animator.GetBoneTransform(tipBone);
            data.target = target;
            data.hint = hint;
            constraint.data = data;
            constraint.weight = source.weight;
        }

        private static Rig ConfigureSceneAimRig(Transform modelRoot, Animator animator, Rig sourceRig)
        {
            Transform rigTransform = FindOrCreateDirectChild(modelRoot, "Rig Aim Layer");
            rigTransform.gameObject.SetActive(true);
            Rig rig = GetOrAddComponent<Rig>(rigTransform.gameObject);
            rig.weight = sourceRig.weight;

            MultiAimConstraint source = sourceRig.GetComponentInChildren<MultiAimConstraint>(true);
            Transform constraintTransform = FindOrCreateDirectChild(rigTransform, "Spine IK");
            MultiAimConstraint constraint = GetOrAddComponent<MultiAimConstraint>(constraintTransform.gameObject);
            MultiAimConstraintData data = source.data;
            data.constrainedObject = ResolveChest(animator);
            constraint.data = data;
            constraint.weight = source.weight;
            return rig;
        }

        private static Rig ConfigureSceneGrenadeRig(
            Transform modelRoot,
            Transform chest,
            Animator animator,
            Rig sourceRig)
        {
            Transform rigTransform = FindOrCreateDirectChild(modelRoot, RigObjectName);
            rigTransform.gameObject.SetActive(true);
            Rig rig = GetOrAddComponent<Rig>(rigTransform.gameObject);
            rig.weight = 0.0f;

            TwoBoneIKConstraint source = sourceRig.GetComponentInChildren<TwoBoneIKConstraint>(true);
            Transform targetRoot = FindOrCreateDirectChild(chest, TargetRootName);
            Transform target = FindOrCreateDirectChild(targetRoot, TargetName);
            Transform hint = FindOrCreateDirectChild(targetRoot, HintName);
            CopyLocalTransform(source.data.target, target);
            CopyLocalTransform(source.data.hint, hint);

            Transform constraintTransform = FindOrCreateDirectChild(rigTransform, ConstraintObjectName);
            TwoBoneIKConstraint constraint = GetOrAddComponent<TwoBoneIKConstraint>(constraintTransform.gameObject);
            TwoBoneIKConstraintData data = source.data;
            data.root = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            data.mid = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            data.tip = animator.GetBoneTransform(HumanBodyBones.RightHand);
            data.target = target;
            data.hint = hint;
            constraint.data = data;
            constraint.weight = source.weight;
            return rig;
        }

        private static Transform ResolveModelRoot(Transform bone, Transform characterRoot)
        {
            Transform current = bone;
            while (current != null && current.parent != characterRoot)
            {
                current = current.parent;
            }

            if (current == null)
            {
                throw new InvalidOperationException("Animator 본이 캐릭터 루트 아래에 있지 않습니다.");
            }

            return current;
        }

        private static void CopyLocalTransform(Transform source, Transform destination)
        {
            destination.localPosition = source.localPosition;
            destination.localRotation = source.localRotation;
            destination.localScale = source.localScale;
        }

        /// <summary>
        /// 정상 기준인 나린의 수류탄 대기 자세를 팔 길이로 정규화합니다.
        /// 체형이 다른 프리팹에 절대 좌표를 복사하면 팔이 과도하게 펴지거나 접히므로 비율로 저장합니다.
        /// </summary>
        private static ReferencePose CaptureReferencePose()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReferencePrefabPath);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ReferenceClipPath);
            if (prefab == null || clip == null)
            {
                throw new InvalidOperationException("나린 프리팹 또는 Grenade_Aim_Idle 기준 클립을 찾지 못했습니다.");
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                ValidateHumanoid(animator, ReferencePrefabPath);

                Transform chest = ResolveChest(animator);
                Transform upperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                Transform lowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);

                clip.SampleAnimation(instance, Mathf.Min(0.5f, clip.length));
                float armLength = ResolveArmLength(upperArm, lowerArm, hand);
                Vector3 target = chest.InverseTransformPoint(hand.position) / armLength;
                Vector3 hint = chest.InverseTransformPoint(lowerArm.position) / armLength;
                Quaternion rotation = Quaternion.Inverse(chest.rotation) * hand.rotation;
                return new ReferencePose(target, hint, rotation);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static string ConfigurePrefab(string prefabPath, ReferencePose referencePose)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Animator animator = root.GetComponentInChildren<Animator>(true);
                ValidateHumanoid(animator, prefabPath);

                RigBuilder builder = root.GetComponent<RigBuilder>();
                if (builder == null || builder.layers.Count == 0 || builder.layers[0].rig == null)
                {
                    throw new InvalidOperationException($"RigBuilder 또는 기존 Hand Rig가 없습니다: {prefabPath}");
                }

                Transform chest = ResolveChest(animator);
                Transform upperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                Transform lowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                float armLength = ResolveArmLength(upperArm, lowerArm, hand);

                Transform targetRoot = FindOrCreateDirectChild(chest, TargetRootName);
                Transform target = FindOrCreateDirectChild(targetRoot, TargetName);
                Transform hint = FindOrCreateDirectChild(targetRoot, HintName);
                target.localPosition = referencePose.TargetPerArmLength * armLength;
                target.localRotation = referencePose.HandRotationInChestSpace;
                target.localScale = Vector3.one;
                hint.localPosition = referencePose.HintPerArmLength * armLength;
                hint.localRotation = Quaternion.identity;
                hint.localScale = Vector3.one;

                Transform rigParent = builder.layers[0].rig.transform.parent;
                Transform rigTransform = FindOrCreateDirectChild(rigParent, RigObjectName);
                Rig rig = GetOrAddComponent<Rig>(rigTransform.gameObject);
                rig.weight = 0.0f;

                Transform constraintTransform = FindOrCreateDirectChild(rigTransform, ConstraintObjectName);
                TwoBoneIKConstraint constraint = GetOrAddComponent<TwoBoneIKConstraint>(constraintTransform.gameObject);
                TwoBoneIKConstraintData data = constraint.data;
                data.root = upperArm;
                data.mid = lowerArm;
                data.tip = hand;
                data.target = target;
                data.hint = hint;
                data.targetPositionWeight = 1.0f;
                data.targetRotationWeight = 1.0f;
                data.hintWeight = 1.0f;
                data.maintainTargetPositionOffset = false;
                data.maintainTargetRotationOffset = false;
                constraint.data = data;
                constraint.weight = 1.0f;

                builder.layers.RemoveAll(layer => layer.rig == null || layer.rig == rig);
                builder.layers.Add(new RigLayer(rig, true));

                GrenadePoseRigController controller = GetOrAddComponent<GrenadePoseRigController>(root);
                SerializedObject controllerObject = new SerializedObject(controller);
                controllerObject.FindProperty("m_grenadeRig").objectReferenceValue = rig;
                controllerObject.FindProperty("m_blendInDuration").floatValue = 0.18f;
                controllerObject.FindProperty("m_blendOutDuration").floatValue = 0.05f;
                controllerObject.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(builder);
                EditorUtility.SetDirty(rig);
                EditorUtility.SetDirty(constraint);
                EditorUtility.SetDirty(controller);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                return $"{prefabPath}: {RigObjectName} 및 {ConstraintObjectName} 구성 완료";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ValidateHumanoid(Animator animator, string assetPath)
        {
            if (animator == null || !animator.isHuman)
            {
                throw new InvalidOperationException($"Humanoid Animator를 찾지 못했습니다: {assetPath}");
            }
        }

        private static Transform ResolveChest(Animator animator)
        {
            Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest)
                ?? animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null)
            {
                throw new InvalidOperationException($"상체 기준 본이 없습니다: {animator.name}");
            }

            return chest;
        }

        private static float ResolveArmLength(Transform upperArm, Transform lowerArm, Transform hand)
        {
            if (upperArm == null || lowerArm == null || hand == null)
            {
                throw new InvalidOperationException("오른팔 Humanoid 본 매핑이 완전하지 않습니다.");
            }

            return Mathf.Max(
                0.0001f,
                Vector3.Distance(upperArm.position, lowerArm.position)
                + Vector3.Distance(lowerArm.position, hand.position));
        }

        private static Transform FindOrCreateDirectChild(Transform parent, string name)
        {
            Transform child = parent.Cast<Transform>().FirstOrDefault(candidate => candidate.name == name);
            if (child != null)
            {
                return child;
            }

            var childObject = new GameObject(name);
            child = childObject.transform;
            child.SetParent(parent, false);
            return child;
        }

        private static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }
    }
}
#endif

using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

internal static class ScreenVignetteUtility
{
    private const float SourcePlaneDepth = 0.05f;
    private const float SourceScaleCompensation = 10.0f;
    private const float NearClipPadding = 0.05f;
    private const int OverlaySortingOrder = short.MaxValue - 1;

    private static readonly int ZTestProperty = Shader.PropertyToID("_ZTest");
    private static readonly int ZTest1Property = Shader.PropertyToID("_ZTest1");

    public static void Prepare(GameObject instance, Camera targetCamera, bool restartParticles)
    {
        if (instance == null || targetCamera == null)
        {
            return;
        }

        float cameraDepth = targetCamera.nearClipPlane + NearClipPadding;
        instance.transform.SetLocalPositionAndRotation(
            Vector3.forward * cameraDepth,
            Quaternion.identity);

        SC_Vefects_Vignette_Screen_Size_Auto_Scale[] autoScalers =
            instance.GetComponentsInChildren<SC_Vefects_Vignette_Screen_Size_Auto_Scale>(true);
        for (int i = 0; i < autoScalers.Length; i++)
        {
            SC_Vefects_Vignette_Screen_Size_Auto_Scale autoScaler = autoScalers[i];
            float distance = Vector3.Distance(autoScaler.transform.position, targetCamera.transform.position);
            if (distance <= Mathf.Epsilon)
            {
                continue;
            }

            // The source prefab is framed at 0.05 units from the camera with compensation 10.
            // Preserve that apparent size after moving it beyond this camera's near clip plane.
            autoScaler.scaleCompensation = SourceScaleCompensation * SourcePlaneDepth / distance;
        }

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer target = renderers[i];
            if (target == null)
            {
                continue;
            }

            target.sortingOrder = OverlaySortingOrder;
            Material[] materials = target.materials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                Material material = materials[materialIndex];
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(ZTestProperty))
                {
                    material.SetInt(ZTestProperty, (int)CompareFunction.Always);
                }

                if (material.HasProperty(ZTest1Property))
                {
                    material.SetInt(ZTest1Property, (int)CompareFunction.Always);
                }

                material.renderQueue = (int)RenderQueue.Overlay;
            }
        }

        ParticleSystem[] particles = instance.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            ParticleSystem particle = particles[i];
            ParticleSystem.MainModule main = particle.main;
            main.useUnscaledTime = true;

            if (!restartParticles)
            {
                continue;
            }

            particle.Clear(true);
            particle.Play(true);
        }
    }
}

/// <summary>카메라 앞의 속도선 파티클을 부드럽게 표시하고 제거합니다.</summary>
[DisallowMultipleComponent]
public sealed class ScreenSpeedVignetteController : MonoBehaviour
{
    private static readonly int OpacityMultiplyProperty = Shader.PropertyToID("_OpacityMultiply");

    private Renderer[] m_renderers;
    private MaterialPropertyBlock m_propertyBlock;
    private Coroutine m_fadeRoutine;
    private float m_currentOpacity;

    public void Prepare(Camera targetCamera)
    {
        ScreenVignetteUtility.Prepare(gameObject, targetCamera, true);
    }

    /// <summary>새로 생성한 화면 효과를 0에서 목표 투명도까지 표시합니다.</summary>
    public void Play(float targetOpacity, float fadeInDuration)
    {
        CacheRenderers();
        SetOpacity(0.0f);
        StartFade(Mathf.Clamp01(targetOpacity), fadeInDuration, false);
    }

    /// <summary>화면 효과를 페이드 아웃한 뒤 제거합니다.</summary>
    public void Stop(float fadeOutDuration)
    {
        StartFade(0.0f, fadeOutDuration, true);
    }

    /// <summary>씬 전환이나 소유자 비활성화 시 효과를 즉시 제거합니다.</summary>
    public void StopImmediate()
    {
        if (m_fadeRoutine != null)
        {
            StopCoroutine(m_fadeRoutine);
            m_fadeRoutine = null;
        }

        SetOpacity(0.0f);
        Destroy(gameObject);
    }

    private void CacheRenderers()
    {
        m_renderers = GetComponentsInChildren<Renderer>(true);
        m_propertyBlock ??= new MaterialPropertyBlock();
    }

    private void StartFade(float targetOpacity, float duration, bool destroyWhenComplete)
    {
        if (m_fadeRoutine != null)
        {
            StopCoroutine(m_fadeRoutine);
        }

        if (duration <= 0.0f)
        {
            SetOpacity(targetOpacity);
            m_fadeRoutine = null;
            if (destroyWhenComplete)
            {
                Destroy(gameObject);
            }

            return;
        }

        m_fadeRoutine = StartCoroutine(FadeTo(targetOpacity, duration, destroyWhenComplete));
    }

    private IEnumerator FadeTo(float targetOpacity, float duration, bool destroyWhenComplete)
    {
        float startOpacity = m_currentOpacity;
        float elapsed = 0.0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            SetOpacity(Mathf.Lerp(startOpacity, targetOpacity, progress));
            yield return null;
        }

        SetOpacity(targetOpacity);
        m_fadeRoutine = null;
        if (destroyWhenComplete)
        {
            Destroy(gameObject);
        }
    }

    private void SetOpacity(float opacity)
    {
        m_currentOpacity = Mathf.Clamp01(opacity);
        if (m_renderers == null)
        {
            CacheRenderers();
        }

        for (int i = 0; i < m_renderers.Length; i++)
        {
            Renderer target = m_renderers[i];
            if (target == null)
            {
                continue;
            }

            target.GetPropertyBlock(m_propertyBlock);
            m_propertyBlock.SetFloat(OpacityMultiplyProperty, m_currentOpacity);
            target.SetPropertyBlock(m_propertyBlock);
        }
    }
}

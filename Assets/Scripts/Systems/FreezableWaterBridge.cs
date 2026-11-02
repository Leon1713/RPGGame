using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Controls freezing water into a walkable ice bridge and melting it back into fluid water.
/// Drives the WaterIceTransition shader (_FreezeProgress) and toggles walkable solid collision.
/// </summary>
public class FreezableWaterBridge : MonoBehaviour
{
    [Header("Transition Settings")]
    [Tooltip("Duration in seconds to freeze or melt")]
    [SerializeField] private float transitionDuration = 2.0f;
    [Tooltip("The progress threshold (0-1) where the bridge becomes solid enough to walk on")]
    [SerializeField] private float solidThreshold = 0.65f;

    [Header("Collision")]
    [Tooltip("The box/mesh collider representing the walkable bridge surface")]
    [SerializeField] private Collider bridgeCollider;
    [Tooltip("Optional slippery physics material assigned when frozen")]
    [SerializeField] private PhysicsMaterial icePhysicMaterial;

    [Header("Events")]
    public UnityEvent onFrozenSolid;
    public UnityEvent onMeltedToWater;

    private Renderer meshRenderer;
    private MaterialPropertyBlock propBlock;
    private Coroutine transitionRoutine;
    public float currentProgress = 0.0f;

    private static readonly int FreezeProgressId = Shader.PropertyToID("_FreezeProgress");

    public bool IsFrozen => currentProgress >= solidThreshold;

    private void Awake()
    {
        meshRenderer = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();

        if (bridgeCollider == null)
        {
            bridgeCollider = GetComponent<Collider>();
        }
    }

    /// <summary>
    /// Freezes liquid water into a solid ice bridge.
    /// </summary>
    public void Freeze()
    {
        StartTransition(1f);
    }

    /// <summary>
    /// Melts the ice bridge back into liquid water.
    /// </summary>
    public void Melt()
    {
        StartTransition(0f);
    }

    /// <summary>
    /// Toggles between water and ice.
    /// </summary>
    public void ToggleFreeze()
    {
        if (currentProgress > 0.5f)
        {
            Melt();
        }
        else
        {
            Freeze();
        }
    }

    private void StartTransition(float target)
    {
        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
        }
        transitionRoutine = StartCoroutine(TransitionRoutine(target));
    }

    private IEnumerator TransitionRoutine(float target)
    {
        float start = currentProgress;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            currentProgress = Mathf.Lerp(start, target, t);

            UpdateState(currentProgress);
            yield return null;
        }

        currentProgress = target;
        UpdateState(currentProgress);
        transitionRoutine = null;

        if (currentProgress >= 1f)
        {
            onFrozenSolid?.Invoke();
        }
        else if (currentProgress <= 0f)
        {
            onMeltedToWater?.Invoke();
        }
    }

    private void UpdateState(float progress)
    {
        if (meshRenderer != null)
        {
            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetFloat(FreezeProgressId, progress);
            meshRenderer.SetPropertyBlock(propBlock);
        }

        if (bridgeCollider != null)
        {
            bool isSolid = progress >= solidThreshold;
            // When solid, the collider is active and blocks the player so they can walk across
            // When liquid, it is disabled (or turned into a trigger) so the player cannot stand on it
            bridgeCollider.isTrigger = !isSolid;

            if (isSolid && icePhysicMaterial != null)
            {
                bridgeCollider.material = icePhysicMaterial;
            }
        }
    }
}

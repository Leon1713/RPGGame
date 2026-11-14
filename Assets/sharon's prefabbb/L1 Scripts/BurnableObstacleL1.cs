using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Attach to burnable puzzle obstacles (vines, wooden barricades, cobwebs).
/// Transitions the BurnDissolve material from 0 to 1 and disables the collider.
/// </summary>
public class BurnableObstacleL1 : Puzzle
{
    [Header("Burn Timing")]
    [Tooltip("How long in seconds it takes to completely burn away")]
    [SerializeField] private float burnDuration = 2.0f;

    [Header("References")]
    [Tooltip("The obstacle collider to disable when burned")]
    [SerializeField] private Collider obstacleCollider;
    [SerializeField] private GameObject visualRoot;
    [Tooltip("Optional sound or particle effect spawned while burning")]
    [SerializeField] private ParticleSystem fireParticles;

    [SerializeField] private bool shrinkOtherParts = true;

    [Header("Events")]
    public UnityEvent onBurnStarted;
    public UnityEvent onBurnCompleted;

    private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");

    private readonly List<Material> dissolveMats = new List<Material>();
    private readonly List<Transform> shrinkTargets = new List<Transform>();
    private readonly List<Vector3> shrinkStartScales = new List<Vector3>();
    private bool isBurning = false;

    private void Awake()
    {
        if (visualRoot == null) visualRoot = gameObject;
        if (obstacleCollider == null) obstacleCollider = GetComponent<Collider>();

        foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;

            bool hasDissolve = false;
            foreach (Material m in r.materials)
            {
                if (m != null && m.HasProperty(DissolveAmountId))
                {
                    dissolveMats.Add(m);
                    hasDissolve = true;
                }
            }

            if (!hasDissolve && shrinkOtherParts && r.transform != visualRoot.transform)
            {
                shrinkTargets.Add(r.transform);
                shrinkStartScales.Add(r.transform.localScale);
            }
        }

        if (dissolveMats.Count == 0)
        {
            Debug.LogWarning($"[Burnable] No material with _DissolveAmount found under '{visualRoot.name}'. Is the BurnDissolve material assigned?", this);
        }
    }

    private void OnDestroy()
    {
        foreach (Material m in dissolveMats)
        {
            if (m != null) Destroy(m);
        }
    }

    public void Ignite()
    {
        Debug.Log($"[Burnable] Ignite called on {name}");
        
        if (isBurning) return;
        StartCoroutine(BurnRoutine());
    }

    private IEnumerator BurnRoutine()
    {
        isBurning = true;
        onBurnStarted?.Invoke();

        if (fireParticles != null)
        {
            fireParticles.Play();
        }

        float elapsed = 0f;
        while (elapsed < burnDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / burnDuration);

            foreach (Material m in dissolveMats)
            {
                m.SetFloat(DissolveAmountId, progress * 1.05f);
            }

            if (shrinkOtherParts)
            {
                float scale = 1f - Mathf.SmoothStep(0f, 1f, progress);
                for (int i = 0; i < shrinkTargets.Count; i++)
                {
                    if (shrinkTargets[i] != null)
                        shrinkTargets[i].localScale = shrinkStartScales[i] * scale;
                }
            }

            if (progress >= 0.5f && obstacleCollider != null && obstacleCollider.enabled)
            {
                obstacleCollider.enabled = false;
            }

            yield return null;
        }

        onBurnCompleted?.Invoke();

        if (fireParticles != null)
        {
            fireParticles.Stop();
        }

        if (visualRoot != gameObject) visualRoot.SetActive(false);
        gameObject.SetActive(false);
    }

    public override void OnDamaged(DamageData data)
    {
        if(data.element == GameplayTags.Element.fire)
        {
            Ignite();
        }
    }
}
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Attach to burnable puzzle obstacles (vines, wooden barricades, cobwebs).
/// Transitions the BurnDissolve material from 0 to 1 and disables the collider.
/// </summary>
public class BurnableObstacle : MonoBehaviour
{
    [Header("Burn Timing")]
    [Tooltip("How long in seconds it takes to completely burn away")]
    [SerializeField] private float burnDuration = 2.0f;

    [Header("References")]
    [Tooltip("The obstacle collider to disable when burned")]
    [SerializeField] private Collider obstacleCollider;
    [Tooltip("Optional sound or particle effect spawned while burning")]
    [SerializeField] private ParticleSystem fireParticles;

    [Header("Events")]
    public UnityEvent onBurnStarted;
    public UnityEvent onBurnCompleted;

    private Renderer meshRenderer;
    private MaterialPropertyBlock propBlock;
    private bool isBurning = false;
    private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");

    private void Awake()
    {
        meshRenderer = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();

        if (obstacleCollider == null)
        {
            obstacleCollider = GetComponent<Collider>();
        }
    }

    /// <summary>
    /// Triggered by fire attacks, torches, or external puzzle triggers
    /// </summary>
    public void Ignite()
    {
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

            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetFloat(DissolveAmountId, progress * 1.05f);
            meshRenderer.SetPropertyBlock(propBlock);

            // Disable physical collision half-way through the burn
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

        gameObject.SetActive(false);
    }
}

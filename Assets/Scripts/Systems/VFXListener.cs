using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(TagSystem))]
public class VFXListener : MonoBehaviour
{
    [Header("One-Shot VFX (Play on Trigger)")]
    [SerializeField] private ParticleSystem hitImpactVFX;
    [SerializeField] private ParticleSystem burnTickVFX;
    [SerializeField] private ParticleSystem shieldBreakVFX;

    [Header("Looping Status VFX (Active While Tag Exists)")]
    [SerializeField] private BurningVFX burningVFX;
    [SerializeField] private GameObject frozenIceVFX;
    [SerializeField] private GameObject stunnedStarsVFX;

    [Header("Shield Visuals")]
    [SerializeField] private GameObject fireShieldBubble;
    [SerializeField] private GameObject frostShieldBubble;
    [SerializeField] private GameObject thunderShieldBubble;

    [Header("Thunder Chain VFX")]
    [SerializeField] private float thunderChainDuration = 0.25f;
    [SerializeField] private float thunderChainWidth = 0.1f;
    [SerializeField] private float thunderChainVerticalOffset = 1.0f;
    [SerializeField] private int thunderChainSegments = 8;
    [SerializeField] private float thunderChainJitter = 0.2f;
    [SerializeField] private Color thunderChainColor = new Color(0.25f, 0.8f, 1f, 1f);
    [SerializeField] private Color thunderChainCoreColor = new Color(0.92f, 0.98f, 1f, 1f);
    [SerializeField] private Material thunderChainMaterial;

    private TagSystem tags;
    private StatusEffectListener statusListener;
    private Collider selfCollider;

    private LocomotionController motor;
    private readonly List<LineRenderer> activeChainLines = new List<LineRenderer>();
    private Material runtimeChainMaterial;

    private void Awake()
    {
        motor = GetComponent<LocomotionController>();
        tags = GetComponent<TagSystem>();
        statusListener = GetComponent<StatusEffectListener>();
        selfCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        tags.onTagAdded += OnTagAdded;
        tags.onTagIncrement += OnTagIncrement;
        tags.onTagRemoved += OnTagRemoved;

        if (statusListener != null)
        {
            statusListener.onStatusTick += OnStatusTick;
            statusListener.onThunderChained += OnThunderChained;
        }
    }

    private void OnDisable()
    {
        tags.onTagAdded -= OnTagAdded;
        tags.onTagIncrement -= OnTagIncrement;
        tags.onTagRemoved -= OnTagRemoved;

        if (statusListener != null)
        {
            statusListener.onStatusTick -= OnStatusTick;
            statusListener.onThunderChained -= OnThunderChained;
        }

        StopAllCoroutines();
        CleanupActiveChainLines();
    }

    private void OnDestroy()
    {
        CleanupActiveChainLines();
        if (runtimeChainMaterial != null)
        {
            Destroy(runtimeChainMaterial);
            runtimeChainMaterial = null;
        }
    }

    private void OnTagAdded(string tag)
    {
        switch (tag)
        {
            case GameplayTags.State.hit:
                if (hitImpactVFX != null) hitImpactVFX.Play();
                tags.removeStack(GameplayTags.State.hit);
                break;

            case GameplayTags.StatusEffect.burning:
                if (burnTickVFX != null) burnTickVFX.Play();
                if (burningVFX != null) burningVFX.StartBurning();
                break;

            case GameplayTags.StatusEffect.frozen:
                if (frozenIceVFX != null) frozenIceVFX.SetActive(true);
                break;

            case GameplayTags.StatusEffect.stunned:
                if (stunnedStarsVFX != null) stunnedStarsVFX.SetActive(true);
                break;

            case GameplayTags.State.shieldBroken:
                if (shieldBreakVFX != null) shieldBreakVFX.Play();
                break;

            case GameplayTags.Shield.fire:
                if (fireShieldBubble != null) fireShieldBubble.SetActive(true);
                break;

            case GameplayTags.Shield.frost:
                if (frostShieldBubble != null) frostShieldBubble.SetActive(true);
                break;

            case GameplayTags.Shield.thunder:
                if (thunderShieldBubble != null) thunderShieldBubble.SetActive(true);
                break;
        }
    }

    private void OnTagIncrement(string tag)
    {
        if (tag == GameplayTags.State.hit && hitImpactVFX != null)
        {
            hitImpactVFX.Play();
        }
    }

    private void OnStatusTick(string statusTag)
    {
        if (statusTag == GameplayTags.StatusEffect.burning)
        {
            if (burnTickVFX != null) burnTickVFX.Play();
            if (burningVFX != null) burningVFX.PlayTickFlare();
        }
    }

    private void OnTagRemoved(string tag)
    {
        switch (tag)
        {
            case GameplayTags.StatusEffect.burning:
                if (burningVFX != null) burningVFX.StopBurning();
                break;

            case GameplayTags.StatusEffect.frozen:
                if (frozenIceVFX != null) frozenIceVFX.SetActive(false);
                break;

            case GameplayTags.StatusEffect.stunned:
                if (stunnedStarsVFX != null) stunnedStarsVFX.SetActive(false);
                break;

            case GameplayTags.Shield.fire:
                if (fireShieldBubble != null) fireShieldBubble.SetActive(false);
                break;

            case GameplayTags.Shield.frost:
                if (frostShieldBubble != null) frostShieldBubble.SetActive(false);
                break;

            case GameplayTags.Shield.thunder:
                if (thunderShieldBubble != null) thunderShieldBubble.SetActive(false);
                break;
        }
    }

    private void OnThunderChained(IReadOnlyList<Transform> chainedTargets)
    {
        if (chainedTargets == null || !isActiveAndEnabled) return;

        for (int i = 0; i < chainedTargets.Count; i++)
        {
            Transform target = chainedTargets[i];
            if (target == null) continue;

            LineRenderer line = CreateThunderChainLine();
            activeChainLines.Add(line);
            StartCoroutine(DrawThunderChainRoutine(line, target));
        }
    }

    private LineRenderer CreateThunderChainLine()
    {
        GameObject lineObj = new GameObject("ThunderChainLine");
        lineObj.transform.SetParent(transform, false);

        LineRenderer line = lineObj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.numCapVertices = 2;
        line.numCornerVertices = 2;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.material = GetThunderChainMaterial();
        line.startWidth = thunderChainWidth;
        line.endWidth = thunderChainWidth * 0.7f;
        line.startColor = thunderChainCoreColor;
        line.endColor = thunderChainColor;

        return line;
    }

    private Material GetThunderChainMaterial()
    {
        if (thunderChainMaterial != null) return thunderChainMaterial;

        if (runtimeChainMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            runtimeChainMaterial = new Material(shader);
        }

        return runtimeChainMaterial;
    }

    private IEnumerator DrawThunderChainRoutine(LineRenderer line, Transform target)
    {
        float duration = Mathf.Max(0.01f, thunderChainDuration);
        float elapsed = 0f;
        int pointCount = Mathf.Max(2, thunderChainSegments + 1);
        line.positionCount = pointCount;

        Collider targetCollider = target != null ? target.GetComponent<Collider>() : null;
        Vector3 lastStart = GetChainAnchorPosition(transform, selfCollider);
        Vector3 lastEnd = target != null ? GetChainAnchorPosition(target, targetCollider) : lastStart;

        const float jitterInterval = 0.04f;
        float nextJitterTime = 0f;

        while (elapsed < duration)
        {
            if (line == null) yield break;

            lastStart = GetChainAnchorPosition(transform, selfCollider);
            if (target != null)
            {
                lastEnd = GetChainAnchorPosition(target, targetCollider);
            }

            if (elapsed >= nextJitterTime)
            {
                nextJitterTime = elapsed + jitterInterval;
                UpdateElectricityLinePoints(line, lastStart, lastEnd, pointCount);
            }
            else
            {
                line.SetPosition(0, lastStart);
                line.SetPosition(pointCount - 1, lastEnd);
            }

            float fade = 1f - (elapsed / duration);
            line.widthMultiplier = fade;

            Color startColor = thunderChainCoreColor;
            startColor.a *= fade;
            Color endColor = thunderChainColor;
            endColor.a *= fade;
            line.startColor = startColor;
            line.endColor = endColor;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (line != null)
        {
            activeChainLines.Remove(line);
            Destroy(line.gameObject);
        }
    }

    private Vector3 GetChainAnchorPosition(Transform anchorTransform, Collider anchorCollider)
    {
        if (anchorCollider != null && anchorCollider.enabled)
        {
            return anchorCollider.bounds.center;
        }

        return anchorTransform.position + Vector3.up * thunderChainVerticalOffset;
    }

    private void UpdateElectricityLinePoints(LineRenderer line, Vector3 start, Vector3 end, int pointCount)
    {
        line.SetPosition(0, start);
        line.SetPosition(pointCount - 1, end);

        if (pointCount <= 2) return;

        Vector3 delta = end - start;
        float distance = delta.magnitude;
        if (distance < 0.001f)
        {
            for (int i = 1; i < pointCount - 1; i++)
            {
                line.SetPosition(i, start);
            }
            return;
        }

        Vector3 forward = delta / distance;
        Vector3 right = Vector3.Cross(forward, Vector3.up);
        if (right.sqrMagnitude < 0.001f)
        {
            right = Vector3.Cross(forward, Vector3.right);
        }
        right.Normalize();
        Vector3 up = Vector3.Cross(right, forward).normalized;

        float maxOffset = Mathf.Min(thunderChainJitter, distance * 0.25f);

        for (int i = 1; i < pointCount - 1; i++)
        {
            float t = (float)i / (pointCount - 1);
            Vector3 basePos = Vector3.Lerp(start, end, t);
            float envelope = Mathf.Sin(t * Mathf.PI);
            Vector2 jitterOffset = Random.insideUnitCircle * (maxOffset * envelope);
            line.SetPosition(i, basePos + right * jitterOffset.x + up * jitterOffset.y);
        }
    }

    private void CleanupActiveChainLines()
    {
        for (int i = 0; i < activeChainLines.Count; i++)
        {
            if (activeChainLines[i] != null)
            {
                Destroy(activeChainLines[i].gameObject);
            }
        }
        activeChainLines.Clear();
    }
}

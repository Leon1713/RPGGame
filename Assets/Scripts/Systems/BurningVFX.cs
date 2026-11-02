using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BurningVFX : MonoBehaviour
{
    [Header("Looping VFX")]
    public GameObject burningVFX;

    [Header("Tick Flash Settings")]
    [SerializeField] private Color flashColor = new Color(1f, 0.35f, 0.05f, 1f); // Fiery orange flash
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private Renderer[] targetRenderers;

    private MaterialPropertyBlock propBlock;
    private Coroutine flashCoroutine;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            var renderers = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is MeshRenderer || r is SkinnedMeshRenderer)
                {
                    if (burningVFX != null && (r.transform == burningVFX.transform || r.transform.IsChildOf(burningVFX.transform)))
                        continue;

                    renderers.Add(r);
                }
            }
            targetRenderers = renderers.ToArray();
        }
    }

    public void StartBurning()
    {
        if (burningVFX != null)
        {
            burningVFX.SetActive(true);
            burningVFX.GetComponent<ParticleSystem>().Play();
        }
    }

    public void StopBurning()
    {
        if (burningVFX != null)
        {
            burningVFX.SetActive(false);
        }

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
            ResetRenderers();
        }
    }

    public void PlayTickFlare()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        propBlock.SetColor(BaseColorId, flashColor);
        propBlock.SetColor(ColorId, flashColor);
        propBlock.SetColor(EmissionColorId, flashColor);

        SetPropertyBlockOnRenderers(propBlock);

        yield return new WaitForSeconds(flashDuration);

        ResetRenderers();
        flashCoroutine = null;
    }

    private void ResetRenderers()
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();
        propBlock.Clear();
        SetPropertyBlockOnRenderers(propBlock);
    }

    private void SetPropertyBlockOnRenderers(MaterialPropertyBlock block)
    {
        if (targetRenderers == null) return;
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
            {
                targetRenderers[i].SetPropertyBlock(block);
            }
        }
    }

    private void OnDisable()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        ResetRenderers();
    }
}

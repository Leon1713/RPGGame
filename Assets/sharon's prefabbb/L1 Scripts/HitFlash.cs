using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
[RequireComponent(typeof(TagSystem))]
public class HitFlash : MonoBehaviour
{
    [Header("Default flash (any damage)")]
    [SerializeField] Color flashColor = Color.red;
    [SerializeField] float duration = 0.15f;

    [Header("Fire flash")]
    [SerializeField] Color fireFlashColor = new Color(1f, 0.4f, 0.1f);   // orange
    [SerializeField] float fireDuration = 0.25f;
    [SerializeField] bool fireOnly = false;   // if true, only flash on fire damage

    HealthComponent health;
    TagSystem tags;
    readonly List<Material> mats = new List<Material>();
    readonly List<Color> originals = new List<Color>();
    Coroutine routine;

    void Awake()
    {
        health = GetComponent<HealthComponent>();
        tags = GetComponent<TagSystem>();

        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            foreach (var m in r.materials)
            {
                if (m.HasProperty("_BaseColor") || m.HasProperty("_Color"))
                {
                    mats.Add(m);
                    originals.Add(m.color);
                }
            }
        }
    }

    void OnEnable() => health.onHealthChanged += OnHealthChanged;
    void OnDisable() => health.onHealthChanged -= OnHealthChanged;

    void OnHealthChanged(float oldVal, float newVal)
    {
        if (newVal >= oldVal) return;

        // Check if fire caused this damage (burning tag was just added)
        bool wasFire = tags != null && tags.has(GameplayTags.StatusEffect.burning);

        if (fireOnly && !wasFire) return;

        Color c = wasFire ? fireFlashColor : flashColor;
        float d = wasFire ? fireDuration : duration;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Flash(c, d));
    }

    IEnumerator Flash(Color color, float dur)
    {
        foreach (var m in mats) m.color = color;
        yield return new WaitForSeconds(dur);
        for (int i = 0; i < mats.Count; i++) mats[i].color = originals[i];
        routine = null;
    }
}
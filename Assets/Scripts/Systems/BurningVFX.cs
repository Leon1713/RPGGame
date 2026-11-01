using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Procedural burning VFX built entirely at runtime (no prefabs or generated assets).
/// - Looping flames + embers while the entity is burning (StartBurning / StopBurning)
/// - A short flare burst on every burn tick (PlayTickFlare)
/// Driven by VFXListener from status.burning and StatusEffectListener.onStatusTick.
/// </summary>
public class BurningVFX : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 0.1f, 0f);
    [Tooltip("Radius of the emission area around the body")]
    [SerializeField] private float bodyRadius = 0.4f;

    [Header("Looping Flames")]
    [SerializeField] private float flameRate = 25f;
    [SerializeField] private Vector2 flameLifetime = new Vector2(0.4f, 0.8f);
    [SerializeField] private Vector2 flameSpeed = new Vector2(0.8f, 1.6f);
    [SerializeField] private Vector2 flameSize = new Vector2(0.25f, 0.5f);

    [Header("Embers")]
    [SerializeField] private float emberRate = 6f;

    [Header("Tick Flare")]
    [SerializeField] private int flareCount = 14;
    [SerializeField] private Vector2 flareSpeed = new Vector2(2f, 3.5f);
    [SerializeField] private Vector2 flareSize = new Vector2(0.35f, 0.7f);

    [Header("Rendering")]
    [Tooltip("Optional. Leave empty to build an additive URP particle material at runtime.")]
    [SerializeField] private Material particleMaterial;

    private ParticleSystem loopFlames;
    private ParticleSystem embers;
    private ParticleSystem tickFlare;

    // Shared across all burning enemies so we don't allocate one material per mob
    private static Material runtimeMaterial;

    public bool IsBurning => loopFlames != null && loopFlames.isEmitting;

    private void Awake()
    {
        Material mat = particleMaterial != null ? particleMaterial : GetRuntimeMaterial();

        loopFlames = CreateSystem("Burning_Flames", mat);
        ConfigureLoopFlames(loopFlames);

        embers = CreateSystem("Burning_Embers", mat);
        ConfigureEmbers(embers);

        tickFlare = CreateSystem("Burning_TickFlare", mat);
        ConfigureTickFlare(tickFlare);
    }

    // ---------------------------------------------------------------- //
    // Public API (called by VFXListener)
    // ---------------------------------------------------------------- //

    public void StartBurning()
    {
        if (!loopFlames.isPlaying) loopFlames.Play();
        if (!embers.isPlaying) embers.Play();
    }

    public void StopBurning()
    {
        // StopEmitting lets existing flames fade out naturally instead of popping
        loopFlames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    public void PlayTickFlare()
    {
        tickFlare.Emit(flareCount);
    }

    // ---------------------------------------------------------------- //
    // Particle setup
    // ---------------------------------------------------------------- //

    private ParticleSystem CreateSystem(string systemName, Material mat)
    {
        GameObject go = new GameObject(systemName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localOffset;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // cone points up

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // flames trail behind a moving mob

        var psRenderer = go.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = mat;

        return ps;
    }

    private void ConfigureLoopFlames(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(flameLifetime.x, flameLifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(flameSpeed.x, flameSpeed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(flameSize.x, flameSize.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.3f; // heat rises
        main.maxParticles = 80;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = flameRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = bodyRadius;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FireGradient();

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(0.3f, 1f),
            new Keyframe(1f, 0f)));

        // Flicker / wobble
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.3f;
        noise.frequency = 1.5f;
        noise.scrollSpeed = 1f;
    }

    private void ConfigureEmbers(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        main.gravityModifier = -0.2f;
        main.maxParticles = 30;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emberRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = bodyRadius;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f),
                new GradientColorKey(new Color(1f, 0.35f, 0.05f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            });
        col.color = new ParticleSystem.MinMaxGradient(g);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 2f;
    }

    private void ConfigureTickFlare(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(flareSpeed.x, flareSpeed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(flareSize.x, flareSize.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.5f;
        main.maxParticles = 50;

        // Emission is driven manually through Emit() on each tick
        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = bodyRadius;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FireGradient();

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f)));
    }

    private static ParticleSystem.MinMaxGradient FireGradient()
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.92f, 0.35f), 0f),   // yellow core
                new GradientColorKey(new Color(1f, 0.45f, 0.05f), 0.4f), // orange
                new GradientColorKey(new Color(0.8f, 0.12f, 0.02f), 0.8f), // red
                new GradientColorKey(new Color(0.2f, 0.05f, 0.05f), 1f)  // smoke
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.95f, 0.15f),
                new GradientAlphaKey(0.7f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            });
        return new ParticleSystem.MinMaxGradient(g);
    }

    // ---------------------------------------------------------------- //
    // Runtime material (soft glow, additive)
    // ---------------------------------------------------------------- //

    private static Material GetRuntimeMaterial()
    {
        if (runtimeMaterial != null) return runtimeMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");

        runtimeMaterial = new Material(shader) { name = "BurningVFX_Runtime" };
        Texture2D glow = BuildGlowTexture();

        if (runtimeMaterial.HasProperty("_BaseMap")) runtimeMaterial.SetTexture("_BaseMap", glow);
        if (runtimeMaterial.HasProperty("_MainTex")) runtimeMaterial.SetTexture("_MainTex", glow);

        // URP Particles/Unlit: Transparent surface, Additive blend
        if (runtimeMaterial.HasProperty("_Surface")) runtimeMaterial.SetFloat("_Surface", 1f);
        if (runtimeMaterial.HasProperty("_Blend")) runtimeMaterial.SetFloat("_Blend", 2f);
        if (runtimeMaterial.HasProperty("_SrcBlend")) runtimeMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (runtimeMaterial.HasProperty("_DstBlend")) runtimeMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
        if (runtimeMaterial.HasProperty("_ZWrite")) runtimeMaterial.SetFloat("_ZWrite", 0f);
        runtimeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        runtimeMaterial.renderQueue = (int)RenderQueue.Transparent;

        return runtimeMaterial;
    }

    private static Texture2D BuildGlowTexture()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            name = "BurningVFX_Glow"
        };

        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxRadius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center) / maxRadius;
                float alpha = Mathf.Clamp01(1f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        tex.Apply();
        return tex;
    }
}

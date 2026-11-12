using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fire Beam (simplified): hold LMB to emit a fire beam from the player's hand toward the camera's aim point.
/// Deals fire damage to IDamageables (enemies). Stops at walls.
///
/// Beam visuals use a stretched cube mesh — works great for low-poly aesthetics.
/// When you build Crystal / Brazier / VineGate later, uncomment those sections.
/// </summary>
[RequireComponent(typeof(ElementSystem))]
[RequireComponent(typeof(TagSystem))]
public class FireBeamEmitter : MonoBehaviour
{
    [Header("Input")]
    public KeyCode fireKey = KeyCode.Mouse0;
    public bool requireFireElement = true;

    [Header("Beam")]
    public Transform emitPoint;          // where the beam starts (player's hand)
    public Camera aimCamera;             // beam aims at camera forward
    public float maxRange = 60f;
    public int maxBounces = 8;
    public float damagePerSecond = 25f;

    [Header("Beam Visuals (stretched cube)")]
    public Transform beamMesh;           // a Cube child scaled along Z
    public float beamWidth = 0.12f;
    public Material beamMaterial;        // additive fire material (optional override)

    [Header("Glow Light")]
    public Light beamLight;              // point light at the beam tip
    public Color lightColor = new Color(1f, 0.6f, 0.3f);
    public float lightRange = 6f;
    public float lightIntensity = 4f;

    [Header("Embers (hand)")]
    public ParticleSystem emberPrefab;   // spawned at the hand while firing
    public Transform emberSpawnPoint;    // defaults to emitPoint

    [Header("Bounce Sparks")]
    public ParticleSystem sparkPrefab;   // spawned at each bounce/hit point
    public int sparkCount = 8;

    [Header("Layers")]
    public LayerMask hitMask = ~0;       // what the beam collides with

    [Header("Tags (uncomment when you add these scripts)")]
    // public string crystalTag = "Crystal";
    // public string brazierTag = "Brazier";

    [Header("Tag Requirements")]
    public bool checkWeaponRangedTag = false;

    ElementSystem elements;
    TagSystem tags;
    bool isFiring;
    bool lastFiringState;

    readonly List<ParticleSystem> activeSparks = new();
    ParticleSystem handEmbers;
    Material beamMatInstance;

    public bool IsFiring => isFiring;

    void Awake()
    {
        elements = GetComponent<ElementSystem>();
        tags = GetComponent<TagSystem>();

        if (aimCamera == null) aimCamera = Camera.main;
        if (emitPoint == null) emitPoint = transform;
        if (emberSpawnPoint == null) emberSpawnPoint = emitPoint;

        if (beamMesh != null)
        {
            beamMesh.gameObject.SetActive(false);
            if (beamMaterial != null)
            {
                beamMatInstance = new Material(beamMaterial);
                var r = beamMesh.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = beamMatInstance;
            }
        }

        if (beamLight != null)
        {
            beamLight.color = lightColor;
            beamLight.range = lightRange;
            beamLight.intensity = lightIntensity;
            beamLight.enabled = false;
        }
    }

    void Update()
    {
        bool wantFire = Input.GetKey(fireKey) && CanFire();
        isFiring = wantFire;

        if (isFiring)
        {
            CastBeam();
            UpdateHandEmbers(true);
        }
        else
        {
            HideBeam();
            UpdateHandEmbers(false);
            ClearSparks();
        }

        lastFiringState = isFiring;
    }

    bool CanFire()
    {
        if (requireFireElement)
        {
            if (elements == null || elements.currentSelectedElement != GameplayTags.Element.fire)
                return false;
        }

        if (checkWeaponRangedTag && (tags == null || !tags.has(GameplayTags.Weapon.ranged)))
            return false;

        if (tags != null)
        {
            if (tags.has(GameplayTags.State.dead) ||
                tags.has(GameplayTags.StatusEffect.stunned) ||
                tags.has(GameplayTags.StatusEffect.frozen))
                return false;
        }

        return true;
    }

    void CastBeam()
    {
        List<Vector3> points = new() { emitPoint.position };

        Vector3 origin = emitPoint.position;
        Vector3 dir = aimCamera.transform.forward.normalized;

        for (int i = 0; i < maxBounces; i++)
        {
            if (!Physics.Raycast(origin, dir, out RaycastHit hit, maxRange, hitMask))
            {
                points.Add(origin + dir * maxRange);
                break;
            }

            points.Add(hit.point);

            // 1. Crystal → reflect  (UNCOMMENT WHEN YOU BUILD Crystal.cs)
            // if (hit.collider.CompareTag(crystalTag))
            // {
            //     Vector3 normal = hit.normal;
            //     var crystal = hit.collider.GetComponent<Crystal>();
            //     if (crystal != null) normal = crystal.GetNormal();
            //     dir = Vector3.Reflect(dir, normal).normalized;
            //     origin = hit.point + dir * 0.02f;
            //     SpawnSparks(hit.point, dir);
            //     continue;
            // }

            // 2. Brazier → light it  (UNCOMMENT WHEN YOU BUILD Brazier.cs)
            // if (hit.collider.CompareTag(brazierTag))
            // {
            //     var brazier = hit.collider.GetComponent<Brazier>();
            //     if (brazier != null) brazier.ApplyFire(Time.deltaTime);
            //     SpawnSparks(hit.point, -dir);
            //     break;
            // }

            // 3. VineGate → burn it (beam passes through)  (UNCOMMENT WHEN YOU BUILD VineGate.cs)
            // var vine = hit.collider.GetComponent<VineGate>();
            // if (vine != null)
            // {
            //     vine.ApplyFire(Time.deltaTime);
            //     SpawnSparks(hit.point, -dir);
            //     continue;
            // }

            // 4. Enemy / damageable → deal fire damage over time

            // 3. Burnable obstacle → ignite it (beam passes through)
            
            // Brazier → light it
            var brazier = hit.collider.GetComponent<L1Brazier>();
            if (brazier != null)
            {
                brazier.Ignite();   // skip the element check, just light it
                SpawnSparks(hit.point, -dir);
                continue;
            }       

            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                var dmg = new DamageData
                {
                    amount = damagePerSecond * Time.deltaTime,
                    element = GameplayTags.Element.fire,
                    source = gameObject
                };
                damageable.TakeDamage(dmg);
                SpawnSparks(hit.point, -dir);
                continue;  // beam passes through enemies
            }

            Debug.Log($"[FireBeam] Hit: {hit.collider.gameObject.name} (layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)})");

            // 3. Burnable obstacle → ignite it (beam passes through)
            var burnable = hit.collider.GetComponentInParent<BurnableObstacleL1>();
            if (burnable == null) burnable = hit.collider.GetComponentInChildren<BurnableObstacleL1>();
            if (burnable != null)
            {
                Debug.Log("[FireBeam] Found BurnableObstacle! Calling Ignite()");
                burnable.Ignite();
                SpawnSparks(hit.point, -dir);
                continue;
            }

            // 5. Wall → sizzle and stop
            SpawnSparks(hit.point, -dir);
            break;
        }

        RenderBeamPath(points);

        if (beamLight != null && points.Count > 1)
        {
            beamLight.enabled = true;
            beamLight.transform.position = points[points.Count - 1];
            float n = Mathf.PerlinNoise(Time.time * 12f, 0f);
            beamLight.intensity = lightIntensity + (n - 0.5f) * 2f;
        }
    }

    void RenderBeamPath(List<Vector3> points)
    {
        if (beamMesh == null || points.Count < 2) return;

        Vector3 start = points[0];
        Vector3 end = points[points.Count - 1];
        Vector3 dirVec = end - start;
        float length = dirVec.magnitude;

        if (length < 0.01f)
        {
            beamMesh.gameObject.SetActive(false);
            return;
        }

        beamMesh.gameObject.SetActive(true);
        beamMesh.position = start + dirVec / 2f;
        beamMesh.rotation = Quaternion.LookRotation(dirVec);
        beamMesh.localScale = new Vector3(beamWidth, beamWidth, length);
    }

    void HideBeam()
    {
        if (beamMesh != null) beamMesh.gameObject.SetActive(false);
        if (beamLight != null) beamLight.enabled = false;
    }

    void UpdateHandEmbers(bool firing)
    {
        if (emberPrefab == null) return;

        if (firing && handEmbers == null)
        {
            handEmbers = Instantiate(emberPrefab, emberSpawnPoint.position, emberSpawnPoint.rotation);
            handEmbers.transform.SetParent(emberSpawnPoint);
        }
        else if (!firing && handEmbers != null)
        {
            handEmbers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(handEmbers.gameObject, 1f);
            handEmbers = null;
        }
    }

    void SpawnSparks(Vector3 pos, Vector3 dir)
    {
        if (sparkPrefab == null) return;

        var ps = Instantiate(sparkPrefab, pos, Quaternion.LookRotation(dir));
        ps.Emit(sparkCount);
        activeSparks.Add(ps);
        if (ps != null) Destroy(ps.gameObject, 2f);
    }

    void ClearSparks()
    {
        foreach (var ps in activeSparks)
        {
            if (ps == null) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(ps.gameObject, 1f);
        }
        activeSparks.Clear();
    }
}
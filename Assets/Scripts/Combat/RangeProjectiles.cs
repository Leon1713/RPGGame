using UnityEngine;

public class RangeProjectiles : MonoBehaviour
{
    public DamageData data;
    public Rigidbody rb;
    public GameObject impactPrefab;
    public LayerMask origin;
    public float lifetime;
    float lifeTimer = 0;
    private void FixedUpdate()
    {
        // cast forwards
        Vector3 nextPos = gameObject.transform.position + rb.linearVelocity * Time.fixedDeltaTime;
        Vector3 castDir = (nextPos - transform.position).normalized;
        Ray ray = new Ray(transform.position, castDir);
        Debug.Log(rb.linearVelocity);
        if(Physics.SphereCast(ray, 0.2f, out RaycastHit hit, Mathf.Abs((nextPos - transform.position).magnitude), ~(1 << origin), QueryTriggerInteraction.Collide))
        {
            if (hit.transform.gameObject == this.gameObject)
                return;

            if (hit.collider.GetComponentInParent<DragonBoss>() && PlayerElementManager.Instance)
            {
                hit.collider.GetComponentInParent<DragonBoss>().ApplyDamage(PlayerElementManager.Instance.lastElement, false);
            }

            if(hit.collider.GetComponentInParent<IDamageable>() != null)
            {
                if(hit.collider.GetComponent<TagSystem>() != null)
                {
                    if(!hit.collider.GetComponent<TagSystem>().has(GameplayTags.State.hit))
                    hit.collider.GetComponent<TagSystem>().add(GameplayTags.State.hit);
                }
                hit.collider.GetComponentInParent<IDamageable>().TakeDamage(data);
            }
            if(hit.collider.gameObject.layer != LayerMask.NameToLayer("projectile.noCollision"))
            {
                GameObject impact = GameObject.Instantiate(impactPrefab);
                impact.transform.position = hit.point;
                GameObject.Destroy(this.gameObject);
            }
            
        }

    }
    private void Update()
    {
        if (lifeTimer > lifetime)
            GameObject.Destroy(this.gameObject);

        lifeTimer += Time.deltaTime;
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.aquamarine;
        Vector3 nextPos = gameObject.transform.position + rb.linearVelocity * Time.fixedDeltaTime;
        Vector3 castDir = (nextPos - transform.position).normalized;
        Ray ray = new Ray(transform.position, castDir);
        Gizmos.DrawLine(gameObject.transform.position, nextPos);
    }
}

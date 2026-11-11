using Unity.Android.Gradle.Manifest;
using UnityEngine;

public class RangeProjectiles : MonoBehaviour
{
    public DamageData data;
    public Rigidbody rb;
    public float speed;
    public GameObject impactPrefab;
    public LayerMask interactables;
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.GetComponentInParent<DragonBoss>() && PlayerElementManager.Instance)
        {
            collision.gameObject.GetComponentInParent<DragonBoss>().ApplyDamage(PlayerElementManager.Instance.lastElement, false);
        }

        if(collision.gameObject.GetComponentInParent<IDamageable>() != null && collision.gameObject.GetComponent<InputBroker>() == null)
        {
            collision.gameObject.GetComponentInParent<IDamageable>().TakeDamage(data);
            GameObject impact = GameObject.Instantiate(impactPrefab);
            impact.transform.position = collision.GetContact(0).point;
            GameObject.Destroy(this.gameObject);
        }

    }
}

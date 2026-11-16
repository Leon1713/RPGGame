using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DragonBoss : MonoBehaviour
{
    public float totalHealth = 100f;

    public Slider healthBar;

    public float meleeAttackDamage = 20f;
    public float rangedAttackDamage = 30f;
    public GameObject rangeFire;


    public float baseDamage = 1;
    public float meleeDamageModifier = 3;
    public float rangedDamageModifier = 1;
    public float elementDamageModifier = 10;

    public Animator animator;
    public SkinnedMeshRenderer meshRenderer;
    public ParticleSystem phaseChangeEffect;

    public Material[] phaseMaterials;

    public GameObject[] pillarLights;

    [Header("AI Settings")]
    [SerializeField] private float minIdleTime = 1f;
    [SerializeField] private float maxIdleTime = 3f;
    [SerializeField] private float attackDuration = 2f;
    [SerializeField] private float rotationSpeed = 5f;

    private float currentHealth;
    private int currentPhase = 0;
    bool playerInAttackRange = false;
    private float stateTimer;

    bool isAlive;

    public enum BossState
    {
        Idle,
        RotateTowardsPlayer,
        MeleeAttack,
        RangeAttack
    }

    BossState currentState = BossState.Idle;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = totalHealth;
        healthBar.maxValue = totalHealth;
        healthBar.value = currentHealth;

        currentPhase = 0;
        meshRenderer.material = phaseMaterials[currentPhase];
        pillarLights[currentPhase].SetActive(true);

        isAlive = true;
        EnterIdle();
    }

    private void Update()
    {
        if (!isAlive)
        {
            animator.SetBool("isDead", true);
            return;
        }

        switch (currentState)
        {
            case BossState.Idle:
                UpdateIdle();
                break;

            case BossState.RotateTowardsPlayer:
                UpdateRotation();
                break;

            case BossState.MeleeAttack:
                UpdateMeleeAttack();
                break;

            case BossState.RangeAttack:
                UpdateRangeAttack();
                break;
        }
    }

    // -------------------------
    // IDLE
    // -------------------------

    private void EnterIdle()
    {
        currentState = BossState.Idle;

        stateTimer = Random.Range(minIdleTime, maxIdleTime);

        if (animator.GetBool("IsIdle") == false)
            animator.SetBool("IsIdle", true);

        Debug.Log("Boss: Enter Idle");
    }

    private void UpdateIdle()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            animator.SetBool("IsIdle", false);
            EnterRotation();
        }
    }

    // -------------------------
    // ROTATION
    // -------------------------

    private void EnterRotation()
    {
        if (BossGameManager.instance.player == null)
        {
            Debug.LogWarning("Boss: Player is missing!");
            EnterIdle();
            return;
        }

        currentState = BossState.RotateTowardsPlayer;

        animator.SetBool("IsWalking", true);

        Debug.Log("Boss: Enter Rotation");
    }

    private void UpdateRotation()
    {
        Vector3 direction = BossGameManager.instance.player.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // Check if boss is facing the player.
        if (direction.sqrMagnitude < 0.001f ||
            Quaternion.Angle(
                transform.rotation,
                Quaternion.LookRotation(direction)
            ) < 5f)
        {
            animator.SetBool("IsWalking", false);
            ChooseAttack();
        }
    }

    // -------------------------
    // ATTACK SELECTION
    // -------------------------

    private void ChooseAttack()
    {
        if (Random.value < 0.5f)
        {
            EnterMeleeAttack();
        }
        else
        {
            EnterRangeAttack();
        }
    }

    // -------------------------
    // MELEE ATTACK
    // -------------------------

    private void EnterMeleeAttack()
    {
        currentState = BossState.MeleeAttack;
        stateTimer = attackDuration;

        Debug.Log("Boss: Enter Melee Attack");

        MeleeAttack();
    }

    private void UpdateMeleeAttack()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            animator.SetBool("IsMeleeAttack", false);
            EnterIdle();
        }
    }

    private void MeleeAttack()
    {
        Debug.Log(">> Melee Attack");
        animator.SetBool("IsMeleeAttack", true);
        GameAudioManager.PlayEnemyAttack();
        if (playerInAttackRange)
        {
            BossGameManager.instance.player.GetComponent<HealthComponent>().TakeDamage(new DamageData(meleeAttackDamage, GameplayTags.Element.none, gameObject));
        }
    }

    // -------------------------
    // RANGE ATTACK
    // -------------------------

    private void EnterRangeAttack()
    {
        currentState = BossState.RangeAttack;
        stateTimer = attackDuration;

        Debug.Log("Boss: Enter Range Attack");

        RangeAttack();
    }

    private void UpdateRangeAttack()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            animator.SetBool("IsRangeAttack", false);
            rangeFire.SetActive(false);
            EnterIdle();
        }
    }

    private void RangeAttack()
    {
        Debug.Log(">> Ranged Attack");
        animator.SetBool("IsRangeAttack", true);
        GameAudioManager.PlayEnemyAttack();
        rangeFire.SetActive(true);
    }

    internal void TryRangeDamage()
    {
        BossGameManager.instance.player.GetComponent<HealthComponent>().TakeDamage(new DamageData(rangedAttackDamage, GameplayTags.Element.none, gameObject));
    }

    private void ChangePhase()
    {
        phaseChangeEffect.Play();
        currentPhase++;
        if (currentPhase >= phaseMaterials.Length)
        {
            currentPhase = phaseMaterials.Length - 1;
        }
        meshRenderer.material = phaseMaterials[currentPhase];
        pillarLights[currentPhase - 1].SetActive(false);
        pillarLights[currentPhase].SetActive(true);
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            playerInAttackRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            playerInAttackRange = false;
        }
    }

    public void ApplyDamage(string element, bool isMelee)
    {
        if (currentHealth <= 0)
        {
            return;
        }

        Debug.Log(">> " + element);
        float appliedDamage = baseDamage;
        if (isMelee)
        {
            appliedDamage += meleeDamageModifier;
        }
        else
        {
            appliedDamage *= rangedDamageModifier;
        }


        if (element.Contains("fire") && currentPhase == 0)
        {
            appliedDamage += elementDamageModifier;
        }
        else if (element.Contains("frost") && currentPhase == 1)
        {
            appliedDamage += elementDamageModifier;
        }
        else if (element.Contains("thunder") && currentPhase == 2)
        {
            appliedDamage += elementDamageModifier;
        }

        currentHealth -= appliedDamage;
        healthBar.value = currentHealth;

        if (currentHealth <= 0)
        {
            isAlive = false;
            Debug.Log(">> " + name + " died");
            GameAudioManager.PlayEnemyDeath();
            animator.SetBool("IsDead", true);
            animator.SetBool("IsMeleeAttack", false);
            animator.SetBool("IsRangeAttack", false);
            animator.SetBool("IsIdle", false);
            animator.SetBool("IsWalking", false);
            BossGameManager.instance.GameWin();
            return;
        }

        GameAudioManager.PlayEnemyHit();

        float healthPercentage = currentHealth / totalHealth;

        if (healthPercentage <= 0.33f && currentPhase < 2)
        {
            ChangePhase();
        }
        else if (healthPercentage <= 0.66f && currentPhase < 1)
        {
            ChangePhase();
        }

    }
}

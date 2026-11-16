using UnityEngine;

public class PigmanAttackState : PigmanState
{
    protected override string StateAnimBool => pigman.IsAttackingParam;

    public PigmanAttackState(string name, GameObject entity, PigmanFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        pigman.PauseNavMeshAgent();
        Orientation.setLockOnTarget(Player, pigman.AttackTurnSpeed);
    }

    public override void LogicUpdate()
    {
        if (Player == null)
        {
            fsm.ChangeState(PigmanFSMController.States.Return);
            return;
        }

        HealthComponent playerHealth = Player.GetComponent<HealthComponent>();
        if (playerHealth != null && playerHealth.CurrentHealth <= 0f)
        {
            fsm.ChangeState(PigmanFSMController.States.Return);
            return;
        }

        float dist = Vector3.Distance(m_Entity.transform.position, Player.position);
        if (dist > pigman.AttackRange + 1.0f)
        {
            fsm.ChangeState(PigmanFSMController.States.Chase);
            return;
        }

        pigman.PauseNavMeshAgent();

        if (Time.time >= pigman.NextAttackTime)
        {
            pigman.NextAttackTime = Time.time + pigman.AttackCooldown;
            SetAnimTrigger(pigman.AttackTriggerParam);
            GameAudioManager.PlayEnemyAttack();

            pigman.DealDamageToPlayer();

            if (pigman.DebugLogs)
                Debug.Log($"[PigmanFSM:{m_Entity.name}] ATTACK! dist={dist:F2}");
        }
    }

    public override void Exit()
    {
        Orientation.setLockOnTarget(null);
        base.Exit();
    }
}

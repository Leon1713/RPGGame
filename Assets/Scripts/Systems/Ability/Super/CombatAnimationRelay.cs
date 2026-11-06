using System;
using UnityEngine;

/// <summary>
/// Bridge component attached to the GameObject with the Animator (or root entity).
/// Receives Unity Animation Events from animation clips and notifies the active ability.
/// Also provides editor gizmo visualization for the attack hitbox.
/// </summary>
public class CombatAnimationRelay : MonoBehaviour
{
    private Action onHitCallback;
    private Action onCompleteCallback;

    [Header("Editor Preview")]
    [Tooltip("Draws the melee attack hitbox gizmo when this character is selected in the editor")]
    [SerializeField] private bool showGizmosWhenSelected = true;

    public void RegisterAttackCallback(Action onHit, Action onComplete = null)
    {
        onHitCallback = onHit;
        onCompleteCallback = onComplete;
    }

    public void ClearCallbacks()
    {
        onHitCallback = null;
        onCompleteCallback = null;
    }

    public void AnimationEvent_AttackHit()
    {
        if (onHitCallback != null)
        {
            Action callback = onHitCallback;
            onHitCallback = null; 
            callback.Invoke();
        }
    }

    public void AnimationEvent_AttackEnd()
    {
        if (onCompleteCallback != null)
        {
            Action callback = onCompleteCallback;
            onCompleteCallback = null;
            callback.Invoke();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmosWhenSelected) return;

        var meleeComp = GetComponentInParent<MeleeAttackComponent>();
        if (meleeComp == null && transform.root != null)
        {
            meleeComp = transform.root.GetComponentInChildren<MeleeAttackComponent>();
        }

        if (meleeComp != null)
        {
            meleeComp.DrawGizmoPreview(meleeComp.transform);
            return;
        }
    }
}

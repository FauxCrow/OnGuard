using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAttackController : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private EnemySettings enemySettings;
    [SerializeField] private Difficulty difficulty = Difficulty.EASY;
    [SerializeField] private float fallbackAttackDuration = 1f;

    [Header("References")]
    [SerializeField] private Animator animator;

    private string[] fallbackTriggers;
    private string flinchTrigger = "Flinch";
    private string hitTrigger = "Hit";

    private float attackCooldownTime = 5.0f;
    private float chanceAttack = 0.0f; // Chance of ignoring block/interrupt
    private int attacksBeforeInterrupt = 5; // Change of backing off 
    private int attacksSinceInterrupt = 0;

    private int prevAttack = -1;
    private bool isAttacking;
    private Coroutine attackRoutine;
    private Coroutine hitboxRoutine;
    private readonly List<EnemyCollision> hitboxes = new List<EnemyCollision>();
    private AttackDefinition[] activeAttacks;

    public bool canLeave = false;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    // Setup enemy difficulty based on menu settings
    public void Initialize(EnemySettings settings, Difficulty selectedDifficulty)
    {
        enemySettings = settings;
        difficulty = selectedDifficulty;

        ApplyDifficulty(selectedDifficulty);
        ApplyEnemySettings(settings);

        ScheduleNextAttack(attackCooldownTime);
    }

    public void ApplyDifficulty(Difficulty selectedDifficulty)
    {
        difficulty = selectedDifficulty;

        switch (difficulty)
        {
            case Difficulty.HARD:
                attackCooldownTime = 2.0f;
                chanceAttack = 0.5f;
                break;
            case Difficulty.MEDIUM:
                attackCooldownTime = 3.0f;
                chanceAttack = 0.2f;
                break;
            default:
                attackCooldownTime = 5.0f;
                chanceAttack = 0.0f;
                break;
        }
    }

    private void ApplyEnemySettings(EnemySettings settings)
    {
        if (settings == null) return;

        if (settings.attacks != null && settings.attacks.Length > 0)
        {
            activeAttacks = settings.attacks;
            fallbackTriggers = null;
        }
        else if (settings.attackTriggers != null && settings.attackTriggers.Length > 0)
        {
            activeAttacks = null;
            fallbackTriggers = settings.attackTriggers;
        }

        if (!string.IsNullOrEmpty(settings.flinchTrigger))
        {
            flinchTrigger = settings.flinchTrigger;
        }

        if (!string.IsNullOrEmpty(settings.hitTrigger))
        {
            hitTrigger = settings.hitTrigger;
        }
    }

    // Choose a random new attack from pool of attacks, such that it won't repeat
    public void ChooseAttack()
    {
        if (isAttacking) return;

        if (activeAttacks != null && activeAttacks.Length > 0)
        {
            int index = PickNonRepeatingIndex(activeAttacks.Length, prevAttack);
            prevAttack = index;
            StartAttack(activeAttacks[index]);
            return;
        }

        if (fallbackTriggers != null && fallbackTriggers.Length > 0)
        {
            int index = PickNonRepeatingIndex(fallbackTriggers.Length, prevAttack);
            prevAttack = index;
            StartAttack(new AttackDefinition { animationTrigger = fallbackTriggers[index] });
        }
    }

    // Play selected attack
    private void StartAttack(AttackDefinition attack)
    {
        isAttacking = true;
        attacksSinceInterrupt += 1;

        if (!string.IsNullOrEmpty(attack.animationTrigger))
        {
            animator.ResetTrigger(attack.animationTrigger);
            animator.SetTrigger(attack.animationTrigger);
        }

        StopHitboxWindow();
        if (attack.hitboxIds != null && attack.hitboxIds.Length > 0)
        {
            hitboxRoutine = StartCoroutine(HitboxWindowRoutine(attack));
        }

        ReplaceAttackRoutine(FallbackAttackTimeout(fallbackAttackDuration));
    }

    // Timer before hitbox is made active
    private IEnumerator HitboxWindowRoutine(AttackDefinition attack)
    {
        if (attack.hitboxStartDelay > 0f)
        {
            yield return new WaitForSeconds(attack.hitboxStartDelay);
        }

        if (!isAttacking) yield break;

        SetHitboxesActive(attack.hitboxIds, true);

        if (attack.hitboxActiveDuration > 0f)
        {
            yield return new WaitForSeconds(attack.hitboxActiveDuration);
        }

        SetHitboxesActive(attack.hitboxIds, false);
        hitboxRoutine = null;
    }

    // If player manages to block an attack, this is called
    public void HandleBlockedAttack()
    {
        if (!isAttacking) return;

        EndAttackCycle();

        if (Random.value >= chanceAttack)
        {
            Flinch();
        }
    }

    // If player gets hit, this is called
    public void HandlePlayerHit()
    {
        if (!isAttacking) return;

        EndAttackCycle();

        if (!string.IsNullOrEmpty(hitTrigger))
        {
            animator.ResetTrigger(hitTrigger);
            animator.SetTrigger(hitTrigger);
        }
    }

    public void OnAttackAnimationFinished()
    {
        if (!isAttacking) return;
        EndAttackCycle();
    }

    private void EndAttackCycle()
    {
        isAttacking = false;
        StopHitboxWindow();

        // Check if its time for interrupt animation
        if (attacksSinceInterrupt == attacksBeforeInterrupt)
        {
            animator.SetTrigger("Interrupt");
            canLeave = true;
            StartCoroutine(WaitInterrupt());
        }
        else
        {
            ScheduleNextAttack(attackCooldownTime);
        }
    }

    private void StopHitboxWindow()
    {
        if (hitboxRoutine != null)
        {
            StopCoroutine(hitboxRoutine);
            hitboxRoutine = null;
        }

        SetAllHitboxesActive(false);
    }

    public void Flinch()
    {
        if (!string.IsNullOrEmpty(flinchTrigger))
        {
            animator.ResetTrigger(flinchTrigger);
            animator.SetTrigger(flinchTrigger);
        }
    }

    public void RegisterHitbox(EnemyCollision hitbox)
    {
        if (hitbox != null && !hitboxes.Contains(hitbox))
        {
            hitboxes.Add(hitbox);
        }
    }

    public void UnregisterHitbox(EnemyCollision hitbox)
    {
        hitboxes.Remove(hitbox);
    }

    public void SetHitboxActive(string hitboxId, bool active)
    {
        for (int i = 0; i < hitboxes.Count; i++)
        {
            if (hitboxes[i] != null && hitboxes[i].HitboxId == hitboxId)
            {
                hitboxes[i].SetActive(active);
            }
        }
    }

    public void SetHitboxesActive(string[] hitboxIds, bool active)
    {
        if (hitboxIds == null) return;

        for (int i = 0; i < hitboxIds.Length; i++)
        {
            if (!string.IsNullOrEmpty(hitboxIds[i]))
            {
                SetHitboxActive(hitboxIds[i], active);
            }
        }
    }

    public void SetAllHitboxesActive(bool active)
    {
        for (int i = 0; i < hitboxes.Count; i++)
        {
            if (hitboxes[i] != null)
            {
                hitboxes[i].SetActive(active);
            }
        }
    }

    private void ScheduleNextAttack(float delay)
    {
        ReplaceAttackRoutine(CooldownThenAttack(delay));
    }

    private IEnumerator CooldownThenAttack(float delay)
    {
        yield return new WaitForSeconds(delay);
        ChooseAttack();
    }

    private IEnumerator FallbackAttackTimeout(float duration)
    {
        yield return new WaitForSeconds(duration);
        OnAttackAnimationFinished();
    }

    private IEnumerator WaitInterrupt()
    {
        yield return new WaitForSeconds(3.0f);
        canLeave = false;
        ScheduleNextAttack(attackCooldownTime);

    }

    private void ReplaceAttackRoutine(IEnumerator nextRoutine)
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
        }
        attackRoutine = StartCoroutine(nextRoutine);
    }

    private int PickNonRepeatingIndex(int length, int lastIndex)
    {
        if (length <= 1) return 0;

        int next = Random.Range(0, length);
        if (next == lastIndex)
        {
            next = (next + 1) % length;
        }
        return next;
    }
}
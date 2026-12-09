using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Oculus.Interaction.Context;

public class EnemyAttackController : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private EnemySettings enemySettings;
    [SerializeField] private Difficulty difficulty = Difficulty.EASY;
    [SerializeField] private float fallbackAttackDuration = 1f;
    [SerializeField] private bool isKnife = false;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private TextMeshProUGUI outcomeText;
    [SerializeField] private Image flashImage;
    [SerializeField] private AudioSource attackSound;
    [SerializeField] private AudioSource flinchSound;
    [SerializeField] private AudioSource grrSound;

    [Header("KnifePositions")]
    [SerializeField] private GameObject rightKnife;
    [SerializeField] private GameObject leftKnife;

    private string[] fallbackTriggers;
    private string flinchTrigger = "Flinch";
    private string hitTrigger = "Hit";

    private Coroutine activeFlashCoroutine;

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

    private static int nextAttackId = 1;
    private int currentAttackId = -1;
    private bool resolved = false;

    public bool canLeave = false;

    private bool isSessionEnded = false;
    private Coroutine interruptRoutine;

    public InputAction endAction;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            outcomeText = GameObject.FindWithTag("OutcomeText").GetComponent<TextMeshProUGUI>();
            flashImage = GameObject.FindWithTag("FlashHurt").GetComponent<Image>();

            EndGame endGame = GameObject.FindWithTag("EndGame").GetComponent<EndGame>();
            endGame.SetAttackController(this);
        }

        endAction.performed += ctx => HandleBlockedAttack();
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
        if (isSessionEnded) return;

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
        if (isSessionEnded) return;

        isAttacking = true;
        attacksSinceInterrupt += 1;

        if (!string.IsNullOrEmpty(attack.animationTrigger))
        {
            animator.ResetTrigger(attack.animationTrigger);
            animator.SetTrigger(attack.animationTrigger);

            SetKnifeDirection(attack.animationTrigger);
        }

        StopHitboxWindow();
        if (attack.hitboxIds != null && attack.hitboxIds.Length > 0)
        {
            hitboxRoutine = StartCoroutine(HitboxWindowRoutine(attack));
        }

        ReplaceAttackRoutine(FallbackAttackTimeout(fallbackAttackDuration));

        currentAttackId = nextAttackId++;
        resolved = false;
        GetComponent<EnemyMovementController>().StartAttackStep();
        GameManager.Instance?.BeginAttackWindow(currentAttackId);
    }

    private void SetKnifeDirection(string Trigger)
    {
        if (!isKnife) { return; }

        switch (Trigger) {
            case "LeftPunch":
                KnifeLeft();
                break;
            case "Headbutt":
                break;
            case "RightStab":
            case "FrontStab":
            default:
                KnifeRight();
                break;
        }
    }

    private void KnifeLeft()
    {
        rightKnife.SetActive(false);
        leftKnife.SetActive(true);
    }

    private void KnifeRight()
    {
        rightKnife.SetActive(true);
        leftKnife.SetActive(false);
    }

    // Timer before hitbox is made active
    private IEnumerator HitboxWindowRoutine(AttackDefinition attack)
    {
        if (attack.hitboxStartDelay > 0f)
        {
            yield return new WaitForSeconds(attack.hitboxStartDelay);
        }

        if (!isAttacking) yield break;

        attackSound.Play();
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
        if (resolved || currentAttackId < 0 || !isAttacking) return;
        if (isSessionEnded) return;

        resolved = true;
        outcomeText.text = "Attack Outcome: " + DefenseOutcome.Blocked;
        GetComponent<EnemyMovementController>().EndAttackStep();
        GameManager.Instance?.ResolveAttack(currentAttackId, DefenseOutcome.Blocked);

        if (Random.value >= chanceAttack)
        {
            Flinch();
            StartCoroutine(WaitFlinch());
        }
        else
        {
            EndAttackCycle();
        }
    }

    // If player gets hit, this is called
    public void HandlePlayerHit()
    {
        if (resolved || currentAttackId < 0 || !isAttacking) return;
        if (isSessionEnded) return;

        resolved = true;
        outcomeText.text = "Attack Outcome: " + DefenseOutcome.Hit;
        GetComponent<EnemyMovementController>().EndAttackStep();
        GameManager.Instance?.ResolveAttack(currentAttackId, DefenseOutcome.Hit);
        EndAttackCycle();

        if (!string.IsNullOrEmpty(hitTrigger))
        {
            animator.ResetTrigger(hitTrigger);
            animator.SetTrigger(hitTrigger);
        }

        TriggerFlash();
    }

    public void OnAttackAnimationFinished()
    {
        if (resolved || currentAttackId < 0 || !isAttacking) return;
        if (isSessionEnded) return;

        resolved = true;
        GetComponent<EnemyMovementController>().EndAttackStep();
        outcomeText.text = "Attack Outcome: " + DefenseOutcome.Dodged;
        GameManager.Instance?.ResolveAttack(currentAttackId, DefenseOutcome.Dodged);

        EndAttackCycle();
    }

    private void EndAttackCycle()
    {
        isAttacking = false;
        StopHitboxWindow();
        GetComponent<EnemyMovementController>().ClearStepOffset();

        // Check if its time for interrupt animation
        if (attacksSinceInterrupt >= attacksBeforeInterrupt)
        {
            attacksSinceInterrupt = 0;
            animator.SetTrigger("Interrupt");
            grrSound.Play();
            canLeave = true;
            interruptRoutine = StartCoroutine(WaitInterrupt());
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
        flinchSound.Play();
        canLeave = true;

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
        if (isSessionEnded) return;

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

    private IEnumerator WaitFlinch()
    {
        yield return new WaitForSeconds(1.5f);
        canLeave = false;
        ScheduleNextAttack(attackCooldownTime);
        EndAttackCycle();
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

    public void TriggerFlash()
    {
        if (activeFlashCoroutine != null)
        {
            StopCoroutine(activeFlashCoroutine);
        }

        activeFlashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        float startAlpha = flashImage.color.a;

        float elapsed = 0f;
        while (elapsed < 0.05f)
        {
            elapsed += Time.deltaTime;
            float t = 0.05f > 0f ? Mathf.Clamp01(elapsed / 0.05f) : 1f;
            SetAlpha(Mathf.Lerp(startAlpha, 0.25f, t));
            yield return null;
        }
        SetAlpha(0.25f);

        elapsed = 0f;
        while (elapsed < 0.05f)
        {
            elapsed += Time.deltaTime;
            float t = 0.05f > 0f ? Mathf.Clamp01(elapsed / 0.05f) : 1f;
            SetAlpha(Mathf.Lerp(0.25f, 0f, t));
            yield return null;
        }
        SetAlpha(0f);

        activeFlashCoroutine = null;
    }

    private void SetAlpha(float alpha)
    {
        Color c = flashImage.color;
        c.a = Mathf.Clamp01(alpha);
        flashImage.color = c;
    }

    public void EndAttacks()
    {
        if (isSessionEnded) return;
        isSessionEnded = true;

        isAttacking = false;
        resolved = true;
        currentAttackId = -1;
        canLeave = false;

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (interruptRoutine != null)
        {
            StopCoroutine(interruptRoutine);
            interruptRoutine = null;
        }

        StopHitboxWindow();

        EnemyMovementController movement = GetComponent<EnemyMovementController>();
        if (movement != null)
        {
            movement.EndAttackStep();
            movement.ClearStepOffset();
        }

        if (attackSound != null && attackSound.isPlaying)
        {
            attackSound.Stop();
        }

        if (animator != null && activeAttacks != null)
        {
            if (animator != null && activeAttacks != null)
            {
                for (int i = 0; i < activeAttacks.Length; i++)
                {
                    if (!string.IsNullOrEmpty(activeAttacks[i].animationTrigger))
                    {
                        animator.ResetTrigger(activeAttacks[i].animationTrigger);
                    }
                }
            }
        }
    }

    public void ResetForNewRound()
    {
        isSessionEnded = false;
        attacksSinceInterrupt = 0;
        prevAttack = -1;
        currentAttackId = -1;
        resolved = false;
        isAttacking = false;
        canLeave = false;
        SetAllHitboxesActive(false);
    }
}
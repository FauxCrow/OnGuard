using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCollision : MonoBehaviour
{
    public enum CollisionAction
    {
        None,
        BlockedAttack,
        PlayerHit
    }

    [Serializable]
    public struct TagActionMapping
    {
        public string targetTag;
        public CollisionAction action;
    }

    [Header("Hitbox Identity")]
    [SerializeField] private string hitboxId = "Weapon";
    [SerializeField] private Collider hitboxCollider;

    [Header("References")]
    [SerializeField] private EnemyAttackController attackController;

    [Header("Tag Routing")]
    [SerializeField]
    private List<TagActionMapping> tagActions = new List<TagActionMapping>
    {
        new TagActionMapping { targetTag = "Forearm", action = CollisionAction.BlockedAttack },
        new TagActionMapping { targetTag = "Player", action = CollisionAction.PlayerHit }
    };

    public string HitboxId => hitboxId;

    private void Awake()
    {
        if (hitboxCollider == null)
        {
            hitboxCollider = GetComponent<Collider>();
        }

        if (attackController == null)
        {
            attackController = GetComponentInParent<EnemyAttackController>();
        }

        if (attackController != null)
        {
            attackController.RegisterHitbox(this);
        }

        SetActive(false);
    }

    private void OnDestroy()
    {
        if (attackController != null)
        {
            attackController.UnregisterHitbox(this);
        }
    }

    public void SetActive(bool active)
    {
        if (hitboxCollider != null)
        {
            hitboxCollider.enabled = active;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (attackController == null) return;

        for (int i = 0; i < tagActions.Count; i++)
        {
            TagActionMapping entry = tagActions[i];
            if (string.IsNullOrEmpty(entry.targetTag)) continue;

            if (other.CompareTag(entry.targetTag))
            {
                Debug.Log("Hit: " + hitboxId);

                ExecuteAction(entry.action);
                break;
            }
        }
    }

    private void ExecuteAction(CollisionAction action)
    {
        switch (action)
        {
            case CollisionAction.BlockedAttack:
                attackController.HandleBlockedAttack();
                break;

            case CollisionAction.PlayerHit:
                attackController.HandlePlayerHit();
                break;

            case CollisionAction.None:
            default:
                break;
        }
    }
}
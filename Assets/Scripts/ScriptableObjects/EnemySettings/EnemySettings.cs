using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Enemy", menuName = "Scriptable Objects/EnemySettings")]
public class EnemySettings : ScriptableObject
{
    public Weapon weapon; // tells enemy if it should be holding a weapon

    [Header("Attacks")]
    public AttackDefinition[] attacks; // animation trigger + hitbox timing per attack

    [Header("Legacy / Fallback")]
    public string[] attackTriggers; // optional fallback if using trigger-only setup

    [Header("Reactions")]
    public string flinchTrigger;
    public string hitTrigger;
}

[Serializable]
public struct AttackDefinition
{
    public string animationTrigger;
    public string[] hitboxIds;
    public float hitboxStartDelay;
    public float hitboxActiveDuration;
}
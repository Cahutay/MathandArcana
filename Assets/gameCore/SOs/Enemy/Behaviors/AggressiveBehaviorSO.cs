using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "AggressiveBehaviorSO", menuName = "Scriptable Objects/Enemy/Behaviors/Aggressive")]
public class AggressiveBehaviorSO : EnemyBehaviorSO
{
    public override void Act(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null || target == null) return;

        var context = GetSituationalContext(enemy, target, tilemap);
        footsprint fp = controller.enemyData.footprint;
        int range = controller.instance.data.attackRange;

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int playerCell = tilemap.WorldToCell(target.transform.position);
        if (controller.enemyData.attackAbility != null)
        {
            if (TryExecuteAbility(enemy, target, tilemap, controller.enemyData.attackAbility))
            {
                Debug.Log($"{enemy.name} used primary attack: {controller.enemyData.attackAbility.abilityName}");
                return;
            }
            if (aggression < 0.4f)
            {
                Debug.Log($"{enemy.name} retreating - attack on cooldown");
                if (context.safePosition != Vector3Int.zero)
                {
                    ExecuteMovement(enemy, context.safePosition, tilemap);
                    return;
                }
            }
        }
        else
        {
            if (rangeCheker.IsTargetInAttackRange(enemyCell, fp, playerCell, range))
            {
                var playerResources = target.GetComponent<PlayerResources>();
                if (playerResources != null)
                {
                    float damage = controller.instance.data.damage;
                    controller.StartCoroutine(controller.attackSequence(playerCell));
                    playerResources.DamagePlayer((int)damage);
                    PlayerMovement.Instance?.InterruptMovementOnDamage();
                    Debug.Log($"{enemy.name} melee attacks for {damage}!");
                    return;
                }
            }
        }
        if (abilities.Count > 0 && Random.Range(0f, 1f) < aggression * 0.5f)
        {
            foreach (var ability in abilities)
            {
                if (ability != null && ability != controller.enemyData.attackAbility)
                {
                    if (TryExecuteAbility(enemy, target, tilemap, ability))
                    {
                        Debug.Log($"{enemy.name} used secondary ability: {ability.abilityName}");
                        return;
                    }
                }
            }
        }

        if (context.healthPercentage < lowHealthThreshold && aggression < 0.5f)
        {
            Debug.Log($"{enemy.name} low health, backing off");
            if (context.safePosition != Vector3Int.zero)
            {
                ExecuteMovement(enemy, context.safePosition, tilemap);
                return;
            }
        }
        if (context.dangerLevel > dangerThreshold)
        {
            if (mobility < 0.3f)
            {
                Debug.Log($"{enemy.name} high danger, low mobility - retreating");
                if (context.safePosition != Vector3Int.zero)
                {
                    ExecuteMovement(enemy, context.safePosition, tilemap);
                    return;
                }
            }
            else if (aggression < 0.4f && context.isFlankingOpportunity)
            {
                Debug.Log($"{enemy.name} flanking to avoid danger");
                if (context.flankingPosition != Vector3Int.zero)
                {
                    ExecuteMovement(enemy, context.flankingPosition, tilemap);
                    return;
                }
            }
        }
        DecisionSystem.MakeDecision(enemy, target, tilemap, this);
    }
}
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "IntelligentBehavior", menuName = "Scriptable Objects/Enemy/Behaviors/Intelligent")]
public class IntelligentBehaviorSO : EnemyBehaviorSO
{
    [Header("Intelligence Parameters")]
    [Range(0f, 1f)] public float abilityUsageChance = 0.3f;

    public override void Act(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null || target == null) return;

        var context = GetSituationalContext(enemy, target, tilemap);
        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int playerCell = tilemap.WorldToCell(target.transform.position);

       
        if (controller.enemyData.attackAbility != null)
        {

            if (TryExecuteAbility(enemy, target, tilemap, controller.enemyData.attackAbility))
            {
                Debug.Log($"{enemy.name} used ranged attack: {controller.enemyData.attackAbility.abilityName}");
                return;
            }

         
            if (intelligence > 0.6f)
            {
     
                if (context.isFlankingOpportunity && context.flankingPosition != Vector3Int.zero)
                {
                    Debug.Log($"{enemy.name} intelligently flanking while waiting");
                    ExecuteMovement(enemy, context.flankingPosition, tilemap);
                    return;
                }
                int distanceToTarget = Mathf.Max(Mathf.Abs(playerCell.x - enemyCell.x), Mathf.Abs(playerCell.y - enemyCell.y));
                int optimalDistance = controller.enemyData.attackAbility.range - 1;

                if (distanceToTarget < optimalDistance)
                {
                
                    Debug.Log($"{enemy.name} backing away to optimal range");
                    if (context.safePosition != Vector3Int.zero)
                    {
                        ExecuteMovement(enemy, context.safePosition, tilemap);
                        return;
                    }
                }
            }
            else
            {
             
                Debug.Log($"{enemy.name} retreating (low intelligence)");
                if (context.safePosition != Vector3Int.zero)
                {
                    ExecuteMovement(enemy, context.safePosition, tilemap);
                    return;
                }
            }
        }
        else
        {
            int dx = Mathf.Abs(enemyCell.x - playerCell.x);
            int dy = Mathf.Abs(enemyCell.y - playerCell.y);

            if ((dx <= 1 && dy <= 1) && (dx + dy > 0))
            {
                var playerResources = target.GetComponent<PlayerResources>();
                if (playerResources != null)
                {
                    float damage = controller.instance.data.damage;
                    playerResources.DamagePlayer((int)damage);
                    PlayerMovement.Instance?.InterruptMovementOnDamage();
                    Debug.Log($"{enemy.name} melee attacks for {damage}!");
                    return;
                }
            }
        }

     
        if (context.healthPercentage < lowHealthThreshold)
        {
            Debug.Log($"{enemy.name} critically low on health!");


            foreach (var ability in abilities)
            {
                if (ability != null && ability != controller.enemyData.attackAbility)
                {
                    if (ability.CanUse(enemy, target, tilemap, context))
                    {
                        if (TryExecuteAbility(enemy, target, tilemap, ability))
                        {
                            return;
                        }
                    }
                }
            }

            if (context.safePosition != Vector3Int.zero)
            {
                ExecuteMovement(enemy, context.safePosition, tilemap);
                return;
            }
        }


        if (context.dangerLevel > dangerThreshold)
        {
            if (intelligence > 0.7f)
            {
     
                if (context.isFlankingOpportunity && context.flankingPosition != Vector3Int.zero)
                {
                    Debug.Log($"{enemy.name} intelligently flanking!");
                    ExecuteMovement(enemy, context.flankingPosition, tilemap);
                    return;
                }
            }
            else if (aggression > 0.6f)
            {
      
                Debug.Log($"{enemy.name} pushing through danger (high aggression)");
            }
            else
            {
         
                Debug.Log($"{enemy.name} retreating from danger");
                if (context.safePosition != Vector3Int.zero)
                {
                    ExecuteMovement(enemy, context.safePosition, tilemap);
                    return;
                }
            }
        }


        float abilityRoll = Random.Range(0f, 1f);
        if (abilityRoll < (intelligence * abilityUsageChance) && abilities.Count > 0)
        {
            foreach (var ability in abilities)
            {
                if (ability != null && ability != controller.enemyData.attackAbility)
                {
                    if (ability.CanUse(enemy, target, tilemap, context))
                    {
                        if (TryExecuteAbility(enemy, target, tilemap, ability))
                        {
                            return;
                        }
                    }
                }
            }
        }

       
        if (mobility > 0.7f && context.isCrowded)
        {
            // High mobility - avoid crowding
            if (context.safePosition != Vector3Int.zero)
            {
                ExecuteMovement(enemy, context.safePosition, tilemap);
                return;
            }
        }
        DecisionSystem.MakeDecision(enemy, target, tilemap, this);
    }
}
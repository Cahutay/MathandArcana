using UnityEngine;

[RequireComponent(typeof(Projectile))]
public class ShadowHand_spellfacingfix : MonoBehaviour
{
    private Projectile projectileScript;
    private bool hasOriented = false;

    void Awake()
    {
        // Get reference to the existing Projectile script
        projectileScript = GetComponent<Projectile>();
    }

    void Update()
    {
        if (projectileScript == null || hasOriented)
            return;

        // Access the target position using reflection since target is private
        var targetField = typeof(Projectile).GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (targetField != null)
        {
            Vector3 targetPosition = (Vector3)targetField.GetValue(projectileScript);
            Vector3 direction = (targetPosition - transform.position).normalized;

            Vector3 localScale = transform.localScale;

            // Flip sprite based on direction
            if (direction.x < 0)
            {
                localScale.x = -Mathf.Abs(localScale.x);
                localScale.y = -Mathf.Abs(localScale.y);
                Debug.Log("Facing left");
            }

            else
            {
                localScale.x = -Mathf.Abs(localScale.x);
                Debug.Log("Facing right");
            }

            transform.localScale = localScale;

            // Mark as oriented so it doesn’t keep flipping
            hasOriented = true;
        }
    }
}

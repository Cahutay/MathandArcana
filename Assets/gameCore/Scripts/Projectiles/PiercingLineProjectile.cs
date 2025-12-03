using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
public class PiercingLineProjectile : MonoBehaviour
{
    private Vector3 startPos;
    private Vector3 endPos;
    public float travelSpeed = 10f;
    public float lifetime;

    public void Initialize(Vector3 start, Vector3 end, float duration)
    {
        startPos = start;
        endPos = end;
        lifetime = duration;
        transform.position = startPos;
        Vector3 direction = (endPos - startPos).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        float distance = Vector3.Distance(startPos, endPos);
        travelSpeed = distance / lifetime;

        StartCoroutine(Travel());
    }

    private IEnumerator Travel()
    {
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / lifetime;
            transform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        transform.position = endPos;
        Debug.Log($"Lifetime {lifetime}");
        Destroy(gameObject);
    }
}
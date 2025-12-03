using Unity.VisualScripting;
using UnityEngine;

public class DummyCtrl : MonoBehaviour
{

    public float totaldmg;
    public void TakeDmg(float damage,Vector3Int coords)
    {
        totaldmg += damage;
        Debug.Log("hit at " + coords);
        Debug.Log("Total damage taken" + totaldmg);
    }
}

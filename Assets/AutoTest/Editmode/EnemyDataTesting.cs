using NUnit.Framework;
using UnityEngine;

public class EnemyDataTesting
{
    [Test]
    public void EnemyDataSO_Initialization_SetsPropertiesCorrectly()
    {
        var enemyData = ScriptableObject.CreateInstance<EnemyDataSO>();
        enemyData.enemyName = "Gnoll";
        enemyData.Mhealth = 100f;
        enemyData.damage = 15f;

        Assert.AreEqual("Gnoll", enemyData.enemyName);
        Assert.AreEqual(100f, enemyData.Mhealth);
        Assert.AreEqual(15f, enemyData.damage);

        Object.DestroyImmediate(enemyData);
    }

  
}
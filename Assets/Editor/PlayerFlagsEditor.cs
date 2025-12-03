using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PlayerFlags))]
public class PlayerFlagsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PlayerFlags pf = (PlayerFlags)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Runtime Flags", EditorStyles.boldLabel);

        if (Application.isPlaying)
        {
            var flags = pf.GetAllFlags();
            if (flags.Count == 0)
            {
                EditorGUILayout.LabelField("(No flags set)");
            }
            else
            {
                foreach (var f in flags)
                {
                    EditorGUILayout.LabelField($"{f.Key}: {f.Value}");
                }
            }
        }
        else
        {
            EditorGUILayout.LabelField("(Enter Play Mode to see flags)");
        }
    }
}

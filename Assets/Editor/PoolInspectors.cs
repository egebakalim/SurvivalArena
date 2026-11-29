using UnityEditor;
using UnityEngine;

public abstract class PoolInspector<T> : Editor where T : Component
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying) return;
        var pool = (PrefabPool<T>)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Runtime diagnostics", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Total created", pool.TotalCreated.ToString());
        EditorGUILayout.LabelField("Active", pool.ActiveCount.ToString());
        EditorGUILayout.LabelField("Inactive", pool.InactiveCount.ToString());
        EditorGUILayout.LabelField("Peak active", pool.PeakActive.ToString());
        EditorGUILayout.LabelField("Runtime expansions", pool.RuntimeExpansions.ToString());
        EditorGUILayout.LabelField("Acquired from stock", pool.ReuseCount.ToString());
    }
}

[CustomEditor(typeof(EnemyPool))]
public sealed class EnemyPoolInspector : PoolInspector<EnemyLife> { }

[CustomEditor(typeof(ProjectilePool))]
public sealed class ProjectilePoolInspector : PoolInspector<Projectile> { }

[CustomEditor(typeof(ExperienceGemPool))]
public sealed class ExperienceGemPoolInspector : PoolInspector<ExperienceGem> { }

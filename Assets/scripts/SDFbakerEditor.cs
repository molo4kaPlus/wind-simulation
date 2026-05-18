#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SimpleSDFBaker))]
public class SimpleSDFBakerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        SimpleSDFBaker baker = (SimpleSDFBaker)target;
        
        EditorGUILayout.Space();
        if (GUILayout.Button("Bake SDF", GUILayout.Height(30)))
        {
            baker.BakeSDF();
        }
    }
}
#endif
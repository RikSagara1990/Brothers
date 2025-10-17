using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NodeView))]
public class NodeViewEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // if (Selection.gameObjects.Length > 1)
        //     return;

        DrawDefaultInspector();

#if UNITY_EDITOR
        if (!EditorApplication.isPlaying)
            DrawEditorTools();
#endif
    }

#if UNITY_EDITOR
    private void DrawEditorTools()
    {
        EditorGUILayout.Space();
        GUIStyle buttonStyle = new GUIStyle(EditorStyles.toolbarButton);
        buttonStyle.normal.textColor = Color.red;
        if (GUILayout.Button("Delete", buttonStyle))
        {
            NodeView _nodeView = (NodeView)target;
            _nodeView.DeleteNode();
        }
    }
#endif
}

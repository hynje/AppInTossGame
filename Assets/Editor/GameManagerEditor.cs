using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GameManager))]
public class GameManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();                          // 기존 필드 그대로 표시

        EditorGUILayout.Space(10);

        if (GUILayout.Button("🗑  Clear Saved Data"))
        {
            if (EditorUtility.DisplayDialog(
                    "Reset PlayerPrefs",
                    "Delete high-score and audio-mute flags?\nThis cannot be undone.",
                    "Yes, clear", "Cancel"))
            {
                ((GameManager)target).ClearPlayerPrefs();
            }
        }
    }
}
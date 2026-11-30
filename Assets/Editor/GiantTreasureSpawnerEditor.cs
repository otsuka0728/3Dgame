// GiantTreasureSpawner の Inspector に「今すぐ巨大お宝を出す」ボタンを付ける（テスト用）
// ボタンはプレイ中だけ押せる

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GiantTreasureSpawner))]
public class GiantTreasureSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("テスト用", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("今すぐ巨大お宝を出す", GUILayout.Height(30)))
            {
                ((GiantTreasureSpawner)target).SpawnNow();
            }
        }
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("プレイ中に押すと、すぐに巨大お宝が出ます（2回の上限は気にしません）", MessageType.Info);
        }
        else
        {
            EditorGUILayout.LabelField("出した回数", ((GiantTreasureSpawner)target).SpawnedCount.ToString());
        }
    }
}

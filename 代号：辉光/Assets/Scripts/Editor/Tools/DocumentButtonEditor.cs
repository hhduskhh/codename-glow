using UnityEditor;

// Button 自带的 Inspector 只显示按钮字段，因此补充证件的缩放参数。
[CustomEditor(typeof(DocumentButton))]
[CanEditMultipleObjects]
public class DocumentButtonEditor : UnityEditor.UI.ButtonEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("证件缩放设置", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enlargedScale"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("minimumScale"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maximumScale"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("zoomStep"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("visibleEdgeSize"),
            new UnityEngine.GUIContent("屏幕内保留边缘", "放大拖动时至少保留这些 Canvas 单位，方便再次抓住证件。"));
        serializedObject.ApplyModifiedProperties();
    }
}

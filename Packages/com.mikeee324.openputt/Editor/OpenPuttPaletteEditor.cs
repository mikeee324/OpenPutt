#if UNITY_EDITOR
using dev.mikeee324.OpenPutt;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(OpenPuttPalette))]
public class OpenPuttPaletteEditor : Editor
{
    private int presetIndex;

    public override void OnInspectorGUI()
    {
        if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target))
            return;

        var palette = (OpenPuttPalette)target;

        using (new EditorGUILayout.HorizontalScope())
        {
            presetIndex = EditorGUILayout.Popup("Preset", presetIndex, OpenPuttPalettePresets.Names);
            if (GUILayout.Button("Load", GUILayout.Width(60)))
            {
                Undo.RecordObject(palette, "Load OpenPutt Palette Preset");
                OpenPuttPalettePresets.Load(palette, presetIndex);
                UdonSharpEditorUtility.CopyProxyToUdon(palette);
                PrefabUtility.RecordPrefabInstancePropertyModifications(palette);
            }
        }

        if (GUILayout.Button("Apply Palette To Scene"))
            OpenPuttPaletteRole.ApplyToScene(palette);

        DrawDefaultInspector();
    }
}
#endif

using System.IO;
using UnityEditor;
using UnityEngine;

public static class UIPrefabStructureExporterMenu
{
    private const string MenuPath = "DG Entity/Tools/Export Selected UI Prefab Structure JSON";

    [MenuItem(MenuPath)]
    public static void ExportSelected()
    {
        var prefabPath = AssetDatabase.GetAssetPath(Selection.activeObject);
        var defaultPath = UIPrefabStructureExporter.GetDefaultOutputAssetPath(prefabPath);
        var directory = Path.GetDirectoryName(defaultPath)?.Replace("\\", "/") ?? "Assets";
        var defaultName = Path.GetFileName(defaultPath);
        var outputPath = EditorUtility.SaveFilePanelInProject("Export UI Prefab Structure JSON", defaultName, "json", "Choose where to write the UI prefab structure JSON.", directory);

        if (string.IsNullOrEmpty(outputPath))
        {
            return;
        }

        var result = UIPrefabStructureExporter.TryExportToFile(prefabPath, outputPath);

        if (!result.Success)
        {
            Debug.LogError("UI prefab structure export failed: " + result.Error);
            EditorUtility.DisplayDialog("UI Prefab Structure Export", result.Error, "OK");
            return;
        }

        Debug.Log("UI prefab structure exported: " + outputPath);
        EditorUtility.RevealInFinder(outputPath);
    }

    [MenuItem(MenuPath, true)]
    public static bool CanExportSelected()
    {
        var path = AssetDatabase.GetAssetPath(Selection.activeObject);
        return UIPrefabStructureExporter.TryValidatePrefabAssetPath(path, out _, out _);
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

using Object = UnityEngine.Object;

[Serializable]
public sealed class UIPrefabStructureExportOptions
{
    public int MaxSerializedProperties = 64;
    public int MaxStringLength = 240;
    public string ExportedAtUtcOverride = "";
    public bool IncludeGenericSerializedFields = true;
}

public sealed class UIPrefabStructureExportResult
{
    public bool Success;
    public string Json;
    public string Error;
    public string OutputPath;
    public UIPrefabStructureDocument Document;
}

[Serializable]
public sealed class UIPrefabStructureDocument
{
    public string schemaVersion;
    public string exportedAtUtc;
    public string prefabPath;
    public string prefabGuid;
    public string prefabName;
    public string prefabAssetType;
    public int nodeCount;
    public int componentCount;
    public List<string> warnings = new List<string>();
    public UIPrefabStructureNode root;
}

[Serializable]
public sealed class UIPrefabStructureNode
{
    public string name;
    public string path;
    public int depth;
    public int siblingIndex;
    public bool activeSelf;
    public bool activeInHierarchy;
    public string tag;
    public int layer;
    public string layerName;
    public bool isStatic;
    public string staticFlags;
    public string prefabSourcePath;
    public List<string> componentTypeNames = new List<string>();
    public UIPrefabTransformInfo transform;
    public UIPrefabRectTransformInfo rectTransform;
    public List<UIPrefabComponentInfo> components = new List<UIPrefabComponentInfo>();
    public List<UIPrefabStructureNode> children = new List<UIPrefabStructureNode>();
}

[Serializable]
public sealed class UIPrefabTransformInfo
{
    public UIPrefabVector3 localPosition;
    public UIPrefabQuaternion localRotation;
    public UIPrefabVector3 localEulerAngles;
    public UIPrefabVector3 localScale;
}

[Serializable]
public sealed class UIPrefabRectTransformInfo
{
    public UIPrefabVector2 anchorMin;
    public UIPrefabVector2 anchorMax;
    public UIPrefabVector2 pivot;
    public UIPrefabVector2 anchoredPosition;
    public UIPrefabVector2 sizeDelta;
    public UIPrefabVector2 offsetMin;
    public UIPrefabVector2 offsetMax;
}

[Serializable]
public sealed class UIPrefabComponentInfo
{
    public int index;
    public string typeName;
    public string assemblyName;
    public string displayName;
    public bool missingScript;
    public bool hasEnabled;
    public bool enabled;
    public bool serializedFieldsTruncated;
    public List<UIPrefabPropertyInfo> summary = new List<UIPrefabPropertyInfo>();
    public List<UIPrefabPropertyInfo> serializedFields = new List<UIPrefabPropertyInfo>();
    public List<string> warnings = new List<string>();
}

[Serializable]
public sealed class UIPrefabPropertyInfo
{
    public string name;
    public string path;
    public string type;
    public string value;
    public UIPrefabObjectReferenceInfo reference;
}

[Serializable]
public sealed class UIPrefabObjectReferenceInfo
{
    public string status;
    public string name;
    public string typeName;
    public string assetPath;
    public string guid;
    public long localFileId;
    public int instanceId;
}

[Serializable]
public struct UIPrefabVector2
{
    public float x;
    public float y;
}

[Serializable]
public struct UIPrefabVector3
{
    public float x;
    public float y;
    public float z;
}

[Serializable]
public struct UIPrefabVector4
{
    public float x;
    public float y;
    public float z;
    public float w;
}

[Serializable]
public struct UIPrefabQuaternion
{
    public float x;
    public float y;
    public float z;
    public float w;
}

[Serializable]
public struct UIPrefabColor
{
    public float r;
    public float g;
    public float b;
    public float a;
}

public static class UIPrefabStructureExporter
{
    private const string SchemaVersion = "ui-prefab-structure.v1";

    public static UIPrefabStructureExportResult TryExportToJson(string prefabAssetPath)
    {
        return TryExportToJson(prefabAssetPath, new UIPrefabStructureExportOptions());
    }

    public static UIPrefabStructureExportResult TryExportToJson(string prefabAssetPath, UIPrefabStructureExportOptions options)
    {
        options = NormalizeOptions(options);
        var result = new UIPrefabStructureExportResult();

        if (!TryValidatePrefabAssetPath(prefabAssetPath, out var prefab, out var error))
        {
            result.Success = false;
            result.Error = error;
            return result;
        }

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(prefabAssetPath);
            var document = BuildDocument(prefabAssetPath, prefab, root, options);
            var json = JsonConvert.SerializeObject(document, Formatting.Indented);

            result.Success = true;
            result.Json = json;
            result.Document = document;
            return result;
        }
        catch (Exception exception)
        {
            result.Success = false;
            result.Error = exception.Message;
            return result;
        }
        finally
        {
            if (root != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    public static UIPrefabStructureExportResult TryExportToFile(string prefabAssetPath, string outputAssetPath)
    {
        return TryExportToFile(prefabAssetPath, outputAssetPath, new UIPrefabStructureExportOptions());
    }

    public static UIPrefabStructureExportResult TryExportToFile(string prefabAssetPath, string outputAssetPath, UIPrefabStructureExportOptions options)
    {
        var result = TryExportToJson(prefabAssetPath, options);

        if (!result.Success)
        {
            return result;
        }

        if (string.IsNullOrWhiteSpace(outputAssetPath))
        {
            result.Success = false;
            result.Error = "Output path is empty.";
            return result;
        }

        var directory = Path.GetDirectoryName(outputAssetPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(outputAssetPath, result.Json, new UTF8Encoding(false));
        result.OutputPath = outputAssetPath;

        if (outputAssetPath.StartsWith("Assets/", StringComparison.Ordinal) || outputAssetPath == "Assets")
        {
            AssetDatabase.ImportAsset(outputAssetPath);
        }

        return result;
    }

    public static string GetDefaultOutputAssetPath(string prefabAssetPath)
    {
        var prefabName = Path.GetFileNameWithoutExtension(prefabAssetPath);
        return "Assets/Generated/UIPrefabStructure/" + prefabName + ".ui-prefab-structure.json";
    }

    public static bool TryValidatePrefabAssetPath(string prefabAssetPath, out GameObject prefab, out string error)
    {
        prefab = null;
        error = "";

        if (string.IsNullOrWhiteSpace(prefabAssetPath))
        {
            error = "Prefab asset path is empty.";
            return false;
        }

        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabAssetPath);

        if (prefab == null)
        {
            error = "Asset is not a GameObject prefab: " + prefabAssetPath;
            return false;
        }

        var prefabType = PrefabUtility.GetPrefabAssetType(prefab);

        if (prefabType != PrefabAssetType.Regular && prefabType != PrefabAssetType.Variant)
        {
            error = "Asset is not a regular or variant prefab: " + prefabAssetPath;
            return false;
        }

        return true;
    }

    private static UIPrefabStructureExportOptions NormalizeOptions(UIPrefabStructureExportOptions options)
    {
        if (options == null)
        {
            options = new UIPrefabStructureExportOptions();
        }

        if (options.MaxSerializedProperties <= 0)
        {
            options.MaxSerializedProperties = 64;
        }

        if (options.MaxStringLength <= 0)
        {
            options.MaxStringLength = 240;
        }

        return options;
    }

    private static UIPrefabStructureDocument BuildDocument(string prefabAssetPath, GameObject prefabAsset, GameObject root, UIPrefabStructureExportOptions options)
    {
        var document = new UIPrefabStructureDocument
        {
            schemaVersion = SchemaVersion,
            exportedAtUtc = string.IsNullOrEmpty(options.ExportedAtUtcOverride) ? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) : options.ExportedAtUtcOverride,
            prefabPath = prefabAssetPath,
            prefabGuid = AssetDatabase.AssetPathToGUID(prefabAssetPath),
            prefabName = prefabAsset.name,
            prefabAssetType = PrefabUtility.GetPrefabAssetType(prefabAsset).ToString()
        };

        document.root = BuildNode(root, "", 0, document, options);
        return document;
    }

    private static UIPrefabStructureNode BuildNode(GameObject gameObject, string parentPath, int depth, UIPrefabStructureDocument document, UIPrefabStructureExportOptions options)
    {
        document.nodeCount++;

        var nodePath = string.IsNullOrEmpty(parentPath) ? "/" + gameObject.name : parentPath + "/" + gameObject.name;
        var node = new UIPrefabStructureNode
        {
            name = gameObject.name,
            path = nodePath,
            depth = depth,
            siblingIndex = gameObject.transform.GetSiblingIndex(),
            activeSelf = gameObject.activeSelf,
            activeInHierarchy = gameObject.activeInHierarchy,
            tag = gameObject.tag,
            layer = gameObject.layer,
            layerName = LayerMask.LayerToName(gameObject.layer),
            isStatic = gameObject.isStatic,
            staticFlags = GameObjectUtility.GetStaticEditorFlags(gameObject).ToString(),
            prefabSourcePath = GetPrefabSourcePath(gameObject),
            transform = BuildTransformInfo(gameObject.transform)
        };

        if (gameObject.transform is RectTransform rectTransform)
        {
            node.rectTransform = BuildRectTransformInfo(rectTransform);
        }

        AddComponents(gameObject, node, document, options);

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            var child = gameObject.transform.GetChild(i).gameObject;
            node.children.Add(BuildNode(child, nodePath, depth + 1, document, options));
        }

        return node;
    }

    private static string GetPrefabSourcePath(GameObject gameObject)
    {
        var source = PrefabUtility.GetCorrespondingObjectFromSource(gameObject);

        if (source == null)
        {
            return "";
        }

        return AssetDatabase.GetAssetPath(source);
    }

    private static UIPrefabTransformInfo BuildTransformInfo(Transform transform)
    {
        return new UIPrefabTransformInfo
        {
            localPosition = ToVector3(transform.localPosition),
            localRotation = ToQuaternion(transform.localRotation),
            localEulerAngles = ToVector3(transform.localEulerAngles),
            localScale = ToVector3(transform.localScale)
        };
    }

    private static UIPrefabRectTransformInfo BuildRectTransformInfo(RectTransform transform)
    {
        return new UIPrefabRectTransformInfo
        {
            anchorMin = ToVector2(transform.anchorMin),
            anchorMax = ToVector2(transform.anchorMax),
            pivot = ToVector2(transform.pivot),
            anchoredPosition = ToVector2(transform.anchoredPosition),
            sizeDelta = ToVector2(transform.sizeDelta),
            offsetMin = ToVector2(transform.offsetMin),
            offsetMax = ToVector2(transform.offsetMax)
        };
    }

    private static void AddComponents(GameObject gameObject, UIPrefabStructureNode node, UIPrefabStructureDocument document, UIPrefabStructureExportOptions options)
    {
        var components = gameObject.GetComponents<Component>();

        for (var i = 0; i < components.Length; i++)
        {
            var component = components[i];
            var info = BuildComponentInfo(component, i, options);
            node.components.Add(info);
            node.componentTypeNames.Add(info.typeName);
            document.componentCount++;

            if (info.missingScript)
            {
                document.warnings.Add("Missing script at " + node.path + " component index " + i.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    private static UIPrefabComponentInfo BuildComponentInfo(Component component, int index, UIPrefabStructureExportOptions options)
    {
        var info = new UIPrefabComponentInfo
        {
            index = index
        };

        if (component == null)
        {
            info.typeName = "MissingScript";
            info.displayName = "Missing Script";
            info.assemblyName = "";
            info.missingScript = true;
            return info;
        }

        var type = component.GetType();
        info.typeName = type.FullName ?? type.Name;
        info.assemblyName = type.Assembly.GetName().Name;
        info.displayName = ObjectNames.NicifyVariableName(type.Name);

        if (component is Behaviour behaviour)
        {
            info.hasEnabled = true;
            info.enabled = behaviour.enabled;
        }

        AddComponentSummary(component, info, options);

        if (options.IncludeGenericSerializedFields)
        {
            AddSerializedFields(component, info, options);
        }

        return info;
    }

    private static void AddComponentSummary(Component component, UIPrefabComponentInfo info, UIPrefabStructureExportOptions options)
    {
        if (component is Canvas canvas)
        {
            AddValue(info.summary, "uiKind", "String", "Canvas");
            AddValue(info.summary, "renderMode", "Enum", canvas.renderMode.ToString());
            AddValue(info.summary, "sortingOrder", "Integer", canvas.sortingOrder.ToString(CultureInfo.InvariantCulture));
            AddValue(info.summary, "overrideSorting", "Boolean", canvas.overrideSorting.ToString());
            AddValue(info.summary, "pixelPerfect", "Boolean", canvas.pixelPerfect.ToString());
            AddValue(info.summary, "scaleFactor", "Float", FloatToString(canvas.scaleFactor));
            AddValue(info.summary, "referencePixelsPerUnit", "Float", FloatToString(canvas.referencePixelsPerUnit));
            AddObjectReference(info.summary, "worldCamera", canvas.worldCamera, canvas.worldCamera != null ? canvas.worldCamera.GetInstanceID() : 0);
        }

        if (component is CanvasGroup canvasGroup)
        {
            AddValue(info.summary, "uiKind", "String", "CanvasGroup");
            AddValue(info.summary, "alpha", "Float", FloatToString(canvasGroup.alpha));
            AddValue(info.summary, "interactable", "Boolean", canvasGroup.interactable.ToString());
            AddValue(info.summary, "blocksRaycasts", "Boolean", canvasGroup.blocksRaycasts.ToString());
            AddValue(info.summary, "ignoreParentGroups", "Boolean", canvasGroup.ignoreParentGroups.ToString());
        }

        var type = component.GetType();
        var serializedObject = CreateSerializedObject(component, info);

        if (serializedObject == null)
        {
            return;
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Graphic"))
        {
            AddValue(info.summary, "uiKind", "String", "Graphic");
            AddSerializedProperty(info.summary, serializedObject, "m_Color", "color", options);
            AddSerializedProperty(info.summary, serializedObject, "m_RaycastTarget", "raycastTarget", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Material", "material", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Image"))
        {
            AddValue(info.summary, "uiKind", "String", "Image");
            AddSerializedProperty(info.summary, serializedObject, "m_Sprite", "sprite", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Type", "imageType", options);
            AddSerializedProperty(info.summary, serializedObject, "m_PreserveAspect", "preserveAspect", options);
            AddSerializedProperty(info.summary, serializedObject, "m_FillAmount", "fillAmount", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Text"))
        {
            AddValue(info.summary, "uiKind", "String", "Text");
            AddSerializedProperty(info.summary, serializedObject, "m_Text", "text", options);
            AddSerializedProperty(info.summary, serializedObject, "m_FontData.m_Font", "font", options);
            AddSerializedProperty(info.summary, serializedObject, "m_FontData.m_FontSize", "fontSize", options);
            AddSerializedProperty(info.summary, serializedObject, "m_FontData.m_Alignment", "alignment", options);
            AddSerializedProperty(info.summary, serializedObject, "m_FontData.m_FontStyle", "fontStyle", options);
            AddSerializedProperty(info.summary, serializedObject, "m_FontData.m_RichText", "richText", options);
        }

        if (IsTypeOrSubclass(type, "TMPro.TMP_Text"))
        {
            AddValue(info.summary, "uiKind", "String", "TMP_Text");
            AddSerializedProperty(info.summary, serializedObject, "m_text", "text", options);
            AddSerializedProperty(info.summary, serializedObject, "m_fontAsset", "fontAsset", options);
            AddSerializedProperty(info.summary, serializedObject, "m_fontSize", "fontSize", options);
            AddSerializedProperty(info.summary, serializedObject, "m_fontColor", "fontColor", options);
            AddSerializedProperty(info.summary, serializedObject, "m_HorizontalAlignment", "horizontalAlignment", options);
            AddSerializedProperty(info.summary, serializedObject, "m_VerticalAlignment", "verticalAlignment", options);
            AddSerializedProperty(info.summary, serializedObject, "m_textAlignment", "alignment", options);
            AddSerializedProperty(info.summary, serializedObject, "m_enableWordWrapping", "wordWrapping", options);
            AddSerializedProperty(info.summary, serializedObject, "m_isRichText", "richText", options);
            AddSerializedProperty(info.summary, serializedObject, "m_RaycastTarget", "raycastTarget", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Selectable"))
        {
            AddValue(info.summary, "uiKind", "String", "Selectable");
            AddSerializedProperty(info.summary, serializedObject, "m_Interactable", "interactable", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Transition", "transition", options);
            AddSerializedProperty(info.summary, serializedObject, "m_TargetGraphic", "targetGraphic", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Button"))
        {
            AddValue(info.summary, "uiKind", "String", "Button");
            AddArraySize(info.summary, serializedObject, "m_OnClick.m_PersistentCalls.m_Calls", "onClickPersistentCallCount");
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Toggle"))
        {
            AddValue(info.summary, "uiKind", "String", "Toggle");
            AddSerializedProperty(info.summary, serializedObject, "m_IsOn", "isOn", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Group", "group", options);
            AddArraySize(info.summary, serializedObject, "m_OnValueChanged.m_PersistentCalls.m_Calls", "onValueChangedPersistentCallCount");
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.Slider"))
        {
            AddValue(info.summary, "uiKind", "String", "Slider");
            AddSerializedProperty(info.summary, serializedObject, "m_Direction", "direction", options);
            AddSerializedProperty(info.summary, serializedObject, "m_MinValue", "minValue", options);
            AddSerializedProperty(info.summary, serializedObject, "m_MaxValue", "maxValue", options);
            AddSerializedProperty(info.summary, serializedObject, "m_WholeNumbers", "wholeNumbers", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Value", "value", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.ScrollRect"))
        {
            AddValue(info.summary, "uiKind", "String", "ScrollRect");
            AddSerializedProperty(info.summary, serializedObject, "m_Content", "content", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Horizontal", "horizontal", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Vertical", "vertical", options);
            AddSerializedProperty(info.summary, serializedObject, "m_MovementType", "movementType", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Viewport", "viewport", options);
            AddSerializedProperty(info.summary, serializedObject, "m_HorizontalScrollbar", "horizontalScrollbar", options);
            AddSerializedProperty(info.summary, serializedObject, "m_VerticalScrollbar", "verticalScrollbar", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.LayoutGroup"))
        {
            AddValue(info.summary, "uiKind", "String", "LayoutGroup");
            AddSerializedProperty(info.summary, serializedObject, "m_ChildAlignment", "childAlignment", options);
            AddSerializedProperty(info.summary, serializedObject, "m_Spacing", "spacing", options);
            AddSerializedProperty(info.summary, serializedObject, "m_ChildForceExpandWidth", "childForceExpandWidth", options);
            AddSerializedProperty(info.summary, serializedObject, "m_ChildForceExpandHeight", "childForceExpandHeight", options);
            AddSerializedProperty(info.summary, serializedObject, "m_ChildControlWidth", "childControlWidth", options);
            AddSerializedProperty(info.summary, serializedObject, "m_ChildControlHeight", "childControlHeight", options);
        }

        if (IsTypeOrSubclass(type, "UnityEngine.UI.ContentSizeFitter"))
        {
            AddValue(info.summary, "uiKind", "String", "ContentSizeFitter");
            AddSerializedProperty(info.summary, serializedObject, "m_HorizontalFit", "horizontalFit", options);
            AddSerializedProperty(info.summary, serializedObject, "m_VerticalFit", "verticalFit", options);
        }
    }

    private static SerializedObject CreateSerializedObject(Component component, UIPrefabComponentInfo info)
    {
        try
        {
            var serializedObject = new SerializedObject(component);
            serializedObject.Update();
            return serializedObject;
        }
        catch (Exception exception)
        {
            info.warnings.Add("SerializedObject failed: " + exception.Message);
            return null;
        }
    }

    private static void AddSerializedFields(Component component, UIPrefabComponentInfo info, UIPrefabStructureExportOptions options)
    {
        var serializedObject = CreateSerializedObject(component, info);

        if (serializedObject == null)
        {
            return;
        }

        var iterator = serializedObject.GetIterator();
        var enterChildren = true;
        var exportedCount = 0;

        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = false;

            if (exportedCount >= options.MaxSerializedProperties)
            {
                info.serializedFieldsTruncated = true;
                break;
            }

            if (TryCreatePropertyInfo(iterator, iterator.displayName, options, out var property))
            {
                info.serializedFields.Add(property);
                exportedCount++;
            }
        }
    }

    private static void AddSerializedProperty(List<UIPrefabPropertyInfo> target, SerializedObject serializedObject, string propertyPath, string outputName, UIPrefabStructureExportOptions options)
    {
        var property = serializedObject.FindProperty(propertyPath);

        if (property == null)
        {
            return;
        }

        if (TryCreatePropertyInfo(property, outputName, options, out var propertyInfo))
        {
            target.Add(propertyInfo);
        }
    }

    private static bool TryCreatePropertyInfo(SerializedProperty property, string outputName, UIPrefabStructureExportOptions options, out UIPrefabPropertyInfo propertyInfo)
    {
        propertyInfo = new UIPrefabPropertyInfo
        {
            name = string.IsNullOrEmpty(outputName) ? property.displayName : outputName,
            path = property.propertyPath,
            type = property.propertyType.ToString()
        };

        switch (property.propertyType)
        {
            case SerializedPropertyType.Integer:
                propertyInfo.value = property.intValue.ToString(CultureInfo.InvariantCulture);
                return true;
            case SerializedPropertyType.Boolean:
                propertyInfo.value = property.boolValue.ToString();
                return true;
            case SerializedPropertyType.Float:
                propertyInfo.value = FloatToString(property.floatValue);
                return true;
            case SerializedPropertyType.String:
                propertyInfo.value = Truncate(property.stringValue, options.MaxStringLength);
                return true;
            case SerializedPropertyType.Color:
                propertyInfo.value = ColorToString(property.colorValue);
                return true;
            case SerializedPropertyType.ObjectReference:
                propertyInfo.reference = BuildObjectReference(property.objectReferenceValue, property.objectReferenceInstanceIDValue);
                propertyInfo.value = propertyInfo.reference.status;
                return true;
            case SerializedPropertyType.LayerMask:
                propertyInfo.value = property.intValue.ToString(CultureInfo.InvariantCulture);
                return true;
            case SerializedPropertyType.Enum:
                propertyInfo.value = GetEnumDisplayName(property);
                return true;
            case SerializedPropertyType.Vector2:
                propertyInfo.value = Vector2ToString(property.vector2Value);
                return true;
            case SerializedPropertyType.Vector3:
                propertyInfo.value = Vector3ToString(property.vector3Value);
                return true;
            case SerializedPropertyType.Vector4:
                propertyInfo.value = Vector4ToString(property.vector4Value);
                return true;
            case SerializedPropertyType.Rect:
                propertyInfo.value = RectToString(property.rectValue);
                return true;
            case SerializedPropertyType.Bounds:
                propertyInfo.value = BoundsToString(property.boundsValue);
                return true;
            case SerializedPropertyType.Quaternion:
                propertyInfo.value = QuaternionToString(property.quaternionValue);
                return true;
            case SerializedPropertyType.Generic:
                if (property.isArray)
                {
                    propertyInfo.type = "Array";
                    propertyInfo.value = property.arraySize.ToString(CultureInfo.InvariantCulture);
                    return true;
                }
                return false;
            default:
                return false;
        }
    }

    private static string GetEnumDisplayName(SerializedProperty property)
    {
        var index = property.enumValueIndex;

        if (property.enumDisplayNames != null && index >= 0 && index < property.enumDisplayNames.Length)
        {
            return property.enumDisplayNames[index];
        }

        return property.intValue.ToString(CultureInfo.InvariantCulture);
    }

    private static void AddArraySize(List<UIPrefabPropertyInfo> target, SerializedObject serializedObject, string propertyPath, string outputName)
    {
        var property = serializedObject.FindProperty(propertyPath);

        if (property == null || !property.isArray)
        {
            return;
        }

        AddValue(target, outputName, "Integer", property.arraySize.ToString(CultureInfo.InvariantCulture));
    }

    private static void AddValue(List<UIPrefabPropertyInfo> target, string name, string type, string value)
    {
        target.Add(new UIPrefabPropertyInfo
        {
            name = name,
            path = "",
            type = type,
            value = value
        });
    }

    private static void AddObjectReference(List<UIPrefabPropertyInfo> target, string name, Object value, int instanceId)
    {
        var reference = BuildObjectReference(value, instanceId);

        target.Add(new UIPrefabPropertyInfo
        {
            name = name,
            path = "",
            type = "ObjectReference",
            value = reference.status,
            reference = reference
        });
    }

    private static UIPrefabObjectReferenceInfo BuildObjectReference(Object value, int instanceId)
    {
        var reference = new UIPrefabObjectReferenceInfo
        {
            instanceId = instanceId
        };

        if (value == null)
        {
            reference.status = instanceId != 0 ? "missing" : "null";
            reference.name = "";
            reference.typeName = "";
            reference.assetPath = "";
            reference.guid = "";
            reference.localFileId = 0;
            return reference;
        }

        reference.name = value.name;
        reference.typeName = value.GetType().FullName ?? value.GetType().Name;
        reference.assetPath = AssetDatabase.GetAssetPath(value);
        reference.guid = string.IsNullOrEmpty(reference.assetPath) ? "" : AssetDatabase.AssetPathToGUID(reference.assetPath);
        reference.status = string.IsNullOrEmpty(reference.assetPath)
            ? (EditorUtility.IsPersistent(value) ? "unresolved" : "sceneObject")
            : "asset";

        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out var guid, out long localFileId))
        {
            reference.guid = guid;
            reference.localFileId = localFileId;
        }

        return reference;
    }

    private static bool IsTypeOrSubclass(Type type, string fullName)
    {
        while (type != null)
        {
            if (type.FullName == fullName)
            {
                return true;
            }

            type = type.BaseType;
        }

        return false;
    }

    private static UIPrefabVector2 ToVector2(Vector2 value)
    {
        return new UIPrefabVector2
        {
            x = value.x,
            y = value.y
        };
    }

    private static UIPrefabVector3 ToVector3(Vector3 value)
    {
        return new UIPrefabVector3
        {
            x = value.x,
            y = value.y,
            z = value.z
        };
    }

    private static UIPrefabQuaternion ToQuaternion(Quaternion value)
    {
        return new UIPrefabQuaternion
        {
            x = value.x,
            y = value.y,
            z = value.z,
            w = value.w
        };
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value.Substring(0, maxLength) + "...";
    }

    private static string FloatToString(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    private static string Vector2ToString(Vector2 value)
    {
        return FloatToString(value.x) + "," + FloatToString(value.y);
    }

    private static string Vector3ToString(Vector3 value)
    {
        return FloatToString(value.x) + "," + FloatToString(value.y) + "," + FloatToString(value.z);
    }

    private static string Vector4ToString(Vector4 value)
    {
        return FloatToString(value.x) + "," + FloatToString(value.y) + "," + FloatToString(value.z) + "," + FloatToString(value.w);
    }

    private static string QuaternionToString(Quaternion value)
    {
        return FloatToString(value.x) + "," + FloatToString(value.y) + "," + FloatToString(value.z) + "," + FloatToString(value.w);
    }

    private static string ColorToString(Color value)
    {
        return FloatToString(value.r) + "," + FloatToString(value.g) + "," + FloatToString(value.b) + "," + FloatToString(value.a);
    }

    private static string RectToString(Rect value)
    {
        return FloatToString(value.x) + "," + FloatToString(value.y) + "," + FloatToString(value.width) + "," + FloatToString(value.height);
    }

    private static string BoundsToString(Bounds value)
    {
        return "center=" + Vector3ToString(value.center) + ";size=" + Vector3ToString(value.size);
    }
}

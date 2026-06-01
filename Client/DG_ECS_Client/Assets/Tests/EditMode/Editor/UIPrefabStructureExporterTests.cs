#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class UIPrefabStructureExporterTests
{
    private const string TestFolder = "Assets/Generated/Tests/UIPrefabStructureExporter";
    private readonly List<string> assetsToDelete = new List<string>();

    [TearDown]
    public void TearDown()
    {
        foreach (var path in assetsToDelete)
        {
            AssetDatabase.DeleteAsset(path);
        }

        AssetDatabase.DeleteAsset(TestFolder);
    }

    [Test]
    public void EmptyPrefab_ExportsPrefabIdentityAndRootNode()
    {
        var prefabPath = SavePrefab(CreateRoot("EmptyRoot"), "EmptyRoot.prefab");

        var result = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());

        Assert.That(result.Success, Is.True);
        Assert.That(result.Document.prefabPath, Is.EqualTo(prefabPath));
        Assert.That(result.Document.prefabGuid, Is.EqualTo(AssetDatabase.AssetPathToGUID(prefabPath)));
        Assert.That(result.Document.root.name, Is.EqualTo("EmptyRoot"));
        Assert.That(result.Document.root.path, Is.EqualTo("/EmptyRoot"));
        Assert.That(result.Document.nodeCount, Is.EqualTo(1));
        Assert.That(result.Json, Does.Contain("\"schemaVersion\": \"ui-prefab-structure.v1\""));
    }

    [Test]
    public void Hierarchy_ExportsSiblingOrderAndStableNodePaths()
    {
        var root = CreateRoot("CanvasRoot");
        var first = CreateChild(root.transform, "First");
        var second = CreateChild(root.transform, "Second");
        CreateChild(first.transform, "Nested");
        var prefabPath = SavePrefab(root, "CanvasRoot.prefab");

        var result = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());

        Assert.That(result.Success, Is.True);
        Assert.That(result.Document.root.children[0].name, Is.EqualTo("First"));
        Assert.That(result.Document.root.children[0].path, Is.EqualTo("/CanvasRoot/First"));
        Assert.That(result.Document.root.children[0].children[0].path, Is.EqualTo("/CanvasRoot/First/Nested"));
        Assert.That(result.Document.root.children[1].name, Is.EqualTo("Second"));
        Assert.That(result.Document.root.children[1].siblingIndex, Is.EqualTo(1));
        Assert.That(result.Document.nodeCount, Is.EqualTo(4));
        Assert.That(second, Is.Not.Null);
    }

    [Test]
    public void RectTransform_ExportsLayoutFields()
    {
        var root = CreateRoot("CanvasRoot");
        var panel = CreateChild(root.transform, "Panel");
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.25f, 0.5f);
        rect.anchorMax = new Vector2(0.75f, 1f);
        rect.pivot = new Vector2(0.2f, 0.8f);
        rect.anchoredPosition = new Vector2(12f, 34f);
        rect.sizeDelta = new Vector2(100f, 50f);
        var prefabPath = SavePrefab(root, "RectTransform.prefab");

        var result = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());
        var panelNode = result.Document.root.children[0];

        Assert.That(result.Success, Is.True);
        Assert.That(panelNode.rectTransform.anchorMin.x, Is.EqualTo(0.25f).Within(0.001f));
        Assert.That(panelNode.rectTransform.anchorMax.y, Is.EqualTo(1f).Within(0.001f));
        Assert.That(panelNode.rectTransform.pivot.x, Is.EqualTo(0.2f).Within(0.001f));
        Assert.That(panelNode.rectTransform.anchoredPosition.x, Is.EqualTo(12f).Within(0.001f));
        Assert.That(panelNode.rectTransform.sizeDelta.y, Is.EqualTo(50f).Within(0.001f));
    }

    [Test]
    public void UguiComponents_ExportImageTextAndButtonSummaries()
    {
        var root = CreateRoot("CanvasRoot");
        var buttonObject = CreateChild(root.transform, "PlayButton");
        var image = buttonObject.AddComponent<Image>();
        image.color = Color.red;
        image.raycastTarget = true;
        var button = buttonObject.AddComponent<Button>();

        var labelObject = CreateChild(buttonObject.transform, "Label");
        var text = labelObject.AddComponent<Text>();
        text.text = "Play";
        text.fontSize = 24;
        text.alignment = TextAnchor.MiddleCenter;
        var prefabPath = SavePrefab(root, "Ugui.prefab");

        var result = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());
        var buttonNode = result.Document.root.children[0];
        var imageInfo = FindComponent(buttonNode, typeof(Image).FullName);
        var buttonInfo = FindComponent(buttonNode, typeof(Button).FullName);
        var textInfo = FindComponent(buttonNode.children[0], typeof(Text).FullName);

        Assert.That(result.Success, Is.True);
        Assert.That(HasSummary(imageInfo, "uiKind", "Image"), Is.True);
        Assert.That(HasSummary(imageInfo, "color", "1,0,0,1"), Is.True);
        Assert.That(HasSummary(buttonInfo, "uiKind", "Button"), Is.True);
        Assert.That(HasSummary(buttonInfo, "interactable", "True"), Is.True);
        Assert.That(HasSummary(textInfo, "uiKind", "Text"), Is.True);
        Assert.That(HasSummary(textInfo, "text", "Play"), Is.True);
        Assert.That(button, Is.Not.Null);
    }

    [Test]
    public void ObjectReference_ExportsAssetPathGuidAndType()
    {
        EnsureFolder(TestFolder);
        var texture = new Texture2D(2, 2);
        var texturePath = TestFolder + "/SpriteTexture.png";
        File.WriteAllBytes(texturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(texturePath);
        assetsToDelete.Add(texturePath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);

        var root = CreateRoot("CanvasRoot");
        var imageObject = CreateChild(root.transform, "Icon");
        var image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        var prefabPath = SavePrefab(root, "SpriteReference.prefab");

        var result = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());
        var imageInfo = FindComponent(result.Document.root.children[0], typeof(Image).FullName);
        var spriteProperty = FindSummary(imageInfo, "sprite");

        Assert.That(result.Success, Is.True);
        Assert.That(spriteProperty.reference.status, Is.EqualTo("asset"));
        Assert.That(spriteProperty.reference.assetPath, Is.EqualTo(texturePath));
        Assert.That(spriteProperty.reference.guid, Is.EqualTo(AssetDatabase.AssetPathToGUID(texturePath)));
        Assert.That(spriteProperty.reference.typeName, Is.EqualTo(typeof(Sprite).FullName));
    }

    [Test]
    public void NonPrefabAsset_ReturnsFailure()
    {
        EnsureFolder(TestFolder);
        var materialPath = TestFolder + "/NotPrefab.mat";
        var material = new Material(Shader.Find("UI/Default"));
        AssetDatabase.CreateAsset(material, materialPath);
        assetsToDelete.Add(materialPath);

        var result = UIPrefabStructureExporter.TryExportToJson(materialPath, StableOptions());

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error, Does.Contain("not a GameObject prefab"));
    }

    [Test]
    public void ExportJson_IsStableWhenTimestampIsFixed()
    {
        var root = CreateRoot("StableRoot");
        CreateChild(root.transform, "Child");
        var prefabPath = SavePrefab(root, "Stable.prefab");

        var first = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());
        var second = UIPrefabStructureExporter.TryExportToJson(prefabPath, StableOptions());

        Assert.That(first.Success, Is.True);
        Assert.That(second.Success, Is.True);
        Assert.That(second.Json, Is.EqualTo(first.Json));
    }

    private static UIPrefabStructureExportOptions StableOptions()
    {
        return new UIPrefabStructureExportOptions
        {
            ExportedAtUtcOverride = "2026-06-01T00:00:00.0000000Z",
            MaxSerializedProperties = 48,
            MaxStringLength = 80
        };
    }

    private static GameObject CreateRoot(string name)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        return root;
    }

    private static GameObject CreateChild(Transform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }

    private string SavePrefab(GameObject root, string fileName)
    {
        EnsureFolder(TestFolder);
        var path = TestFolder + "/" + fileName;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        assetsToDelete.Add(path);
        return path;
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];

        for (var i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static UIPrefabComponentInfo FindComponent(UIPrefabStructureNode node, string typeName)
    {
        foreach (var component in node.components)
        {
            if (component.typeName == typeName)
            {
                return component;
            }
        }

        Assert.Fail("Missing component " + typeName + " on " + node.path);
        return null;
    }

    private static UIPrefabPropertyInfo FindSummary(UIPrefabComponentInfo component, string name)
    {
        foreach (var property in component.summary)
        {
            if (property.name == name)
            {
                return property;
            }
        }

        Assert.Fail("Missing summary " + name + " on " + component.typeName);
        return null;
    }

    private static bool HasSummary(UIPrefabComponentInfo component, string name, string value)
    {
        foreach (var property in component.summary)
        {
            if (property.name == name && property.value == value)
            {
                return true;
            }
        }

        return false;
    }
}
#endif

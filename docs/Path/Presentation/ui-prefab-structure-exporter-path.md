# UI Prefab Structure Exporter 路径

## 目的

UI Prefab Structure Exporter 是 Editor-only 的开发期小工具，用来把 UI prefab asset 的层级、组件摘要、布局字段和资源引用导出为稳定 JSON，方便 AI 阅读 UI 结构。

它不参与运行时 ECS，不进入 Play Mode，不写 Domain authority facts，不创建 Presentation entity / GameObject proxy，也不新增 EventBus、请求入口、缓存服务或渲染路径。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Editor/UIPrefabStructure/UIPrefabStructureExporter.cs
Client/DG_ECS_Client/Assets/Game/Editor/UIPrefabStructure/UIPrefabStructureExporterMenu.cs
Client/DG_ECS_Client/Assets/Game/Editor/DG_ECS_Client.Editor.asmdef
Client/DG_ECS_Client/Assets/Tests/EditMode/Editor/UIPrefabStructureExporterTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/DG_ECS_Client.EditMode.Tests.asmdef
```

## 当前流程

导出 JSON：

```text
Unity Editor selection
-> DG Entity/Tools/Export Selected UI Prefab Structure JSON
-> UIPrefabStructureExporter.TryValidatePrefabAssetPath
-> PrefabUtility.LoadPrefabContents
-> 递归扫描 GameObject hierarchy
-> 读取 Transform / RectTransform
-> 读取 Canvas / CanvasGroup / Graphic / Image / Text / TMP / Selectable / Layout 组件摘要
-> 读取有限 SerializedObject 字段摘要和 UnityEngine.Object 引用摘要
-> JsonConvert.SerializeObject(Formatting.Indented)
-> 写入选择的 .json 文件
-> PrefabUtility.UnloadPrefabContents
```

核心导出接口 `TryExportToJson` 可以被 EditMode 测试直接调用。菜单入口只负责从当前选择推导 prefab path、选择输出文件和记录成功 / 失败日志。

## 边界

- 只读取 prefab asset，不扫描场景实例作为第一阶段输入。
- 对象引用只导出 name、type、asset path、GUID、local file id 和状态，不导出二进制资源内容。
- 通用序列化字段有数量上限和字符串长度上限，避免生成不可读的大 JSON。
- missing script 被记录为组件项和 warning，不阻断其他节点导出。
- 输出 JSON 是开发期快照，不是 ECS 权威事实，不是 Presentation 输入，也不是运行时缓存。

## 测试清单

```text
UIPrefabStructureExporterTests.EmptyPrefab_ExportsPrefabIdentityAndRootNode
UIPrefabStructureExporterTests.Hierarchy_ExportsSiblingOrderAndStableNodePaths
UIPrefabStructureExporterTests.RectTransform_ExportsLayoutFields
UIPrefabStructureExporterTests.UguiComponents_ExportImageTextAndButtonSummaries
UIPrefabStructureExporterTests.ObjectReference_ExportsAssetPathGuidAndType
UIPrefabStructureExporterTests.NonPrefabAsset_ReturnsFailure
UIPrefabStructureExporterTests.ExportJson_IsStableWhenTimestampIsFixed
```

## 手动端到端验证

```text
1. 在 Unity Editor 中选择一个 UI prefab asset。
2. 执行 DG Entity/Tools/Export Selected UI Prefab Structure JSON。
3. 选择输出 json 文件路径。
4. 打开生成的 JSON，确认 prefabPath / prefabGuid / root / nodeCount / componentCount 正确。
5. 对照 Inspector 确认层级顺序、RectTransform、Image / Text / Button 等组件摘要和资源引用被记录。
6. 确认没有进入 Play Mode，当前场景没有新增 GameObject，运行时 ECS facts / Presentation 路径没有变化。
```

## 依赖了谁

- 无

## 被谁依赖

- 无

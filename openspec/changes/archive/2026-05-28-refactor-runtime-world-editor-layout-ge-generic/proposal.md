# Change: Refactor Runtime World Editor Layout 为通用 GE Spec Id 列表

## Why

当前 Runtime World Editor 的 layout / snapshot 把 GE 状态压缩成了 port 专属字段：

- `RuntimeWorldEditorEntityMetadata.PortDirection` 是单 direction 字段。
- `RuntimeWorldEditorEntitySnapshot` 有 `HasPort` / `HasAutoMove` / `HasImmobile` / `PortDirection` 等枚举别名字段。
- `RuntimeWorldEditorLayoutEntry.PortDirection` 是单 string，最近为了多 port 又加了 `PortDirections` 列表。
- `RuntimeWorldEditorRuntimeEffectKind` 枚举把 GE 投影成 4 个固定 case，其中 `TemporaryAutoMove` / `TemporaryImmobile` 仍是占位符未实现。

后果：

- 一个 entity 同时拥有多个 port GE 时，单字段写不下，已经迫使引入 port 专属的 bitmask 兼容层。
- 之后任意新 GE（`Rooted` / `PushWeight` / `MovementPermission` / 其它 modifier-only spec）接入 layout 都需要再写一份 enum + helper + flags + ToLayoutDocument 投影，每次 GE 扩展都重复 port 同样的脚手架。
- `RuntimeEffectKind` 同时承担"layout 输入缓冲"和"snapshot 标记位"两种角色，且与真正权威的 `OwnedGameplayTag` / `ActiveGameplayEffect` 并行存在，违反 GE 单源原则。

正确的边界：layout 应该按 entity 当前持有的 `ActiveGameplayEffect` 的 `GameplayEffectSpecId` 列表保存。spec id 是 GE 模型本来就有的 唯一标识，新 GE 接入零代码改动。

## What Changes

- `RuntimeWorldEditorEntitySnapshot` 删除 `HasAutoMove` / `HasPort` / `HasImmobile` / `PortDirection` / `PortDirections`，新增 `ActiveSpecIds : List<GameplayEffectSpecId>`，由 `ActiveGameplayEffect` 反查 `Target == entity` 重建。
- `RuntimeWorldEditorLayoutEntry` 删除 `EffectKind` / `PortDirection` / `PortDirections`，新增 `ActiveSpecIds : List<ulong>`，序列化为 spec id 数字数组。
- 删除 `RuntimeWorldEditorRuntimeEffectKind` 枚举与 `RuntimeWorldEditorEntityMetadata.RuntimeEffectKind` / `RuntimeWorldEditorEntityMetadata.PortDirection` 字段；metadata 仅保留 `Kind` / `Direction`。
- 删除 `SetRuntimeEffect` 与 `ApplyPortDirectionsAsGameplayEffects` / `ResolveRuntimeEffectKind`；layout 加载、Copy 复制走通用 `ApplyGameplayEffect(target, specId)`，遍历 entry 的 `ActiveSpecIds`。
- `PushableTag` 不再通过 `EffectKind == TemporaryPushable` 推导：`PushBox` 在 `CreateEntity` 时已经写入 `PushableTag`，layout 通过 `Kind = PushBox` 还原；其它需要 `PushableTag` 的 fixture 后续应通过 GE modifier 表达，不在本 change 内引入。
- `inspection.Selected.OwnedPortDirections` 维持只读 inspection 行为不变（继续读 `OwnedGameplayTag`）。
- 兼容老 layout：`TryLoadLayout` 在反序列化 `EffectKind == "TemporaryPort"` + `PortDirections` / 旧 `PortDirection` 时把 `RuntimeWorldEditorPort*` 的 4 个 spec id（`GameplayPortEffectSpecIds.Right/Down/Left/Up`）填入 `ActiveSpecIds`，迁移完成后字段保留为废弃可读。
- 重写已有 EditMode 测试：`LayoutPortDirectionPlacesApplyRequestWithoutGraphAuthority`、`LayoutPortRoundTrip_RebuildsApplyRequestFromOwnedPortTag`、`LayoutMultiPortRoundTrip_PreservesAllPortDirections`、`LayoutLegacyPortDirectionFieldStillLoadsAsSinglePort`、`SaveLayout_RefreshesStaleSnapshotsBeforeSerialization`，断言改为基于 `ActiveSpecIds`。新增覆盖非 port spec id（用 test-only spec）也能 round-trip 的测试。
- 更新 `docs/Path/Presentation/runtime-world-editor-path.md`、`docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md` 描述通用 layout schema。

## Impact

- Affected specs: `runtime-world-editor`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`（仅在使用 `RuntimeEffectKind` / `PortDirection` 处同步迁移）
  - `Client/DG_ECS_Client/Assets/DebugLayouts/*.dgentitylayout.json`（通过兼容路径读取，不强制改）
  - `docs/Path/Presentation/runtime-world-editor-path.md`
  - `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`
- 兼容：旧 layout 文件继续可读；新 layout 的 schema 是 `ActiveSpecIds` 数字数组。

## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、`runtime-world-editor` 当前 spec、`gameplay-effect` 当前 spec、`runtime-world-editor-path.md`、`gameplay-effect-path.md`，确认 GE 单源边界。
- [x] 1.2 创建 change `refactor-runtime-world-editor-layout-ge-generic`。
- [x] 1.3 编写 `proposal.md`，明确 layout 通用 GE spec id 列表方向。
- [x] 1.4 编写 `design.md`，覆盖 snapshot / layout schema、SetRuntimeEffect 删除、metadata 收敛、兼容老 layout、未注册 spec id 跳过策略。
- [x] 1.5 编写 `runtime-world-editor` capability delta，覆盖 MODIFIED 与 REMOVED scenario。
- [x] 1.6 运行 `openspec validate refactor-runtime-world-editor-layout-ge-generic --strict --no-interactive`。
- [x] 1.7 等用户批准后再开始实现。

## 2. Snapshot 与 Layout Entry Schema

- [x] 2.1 在 `RuntimeWorldEditorEntitySnapshot` 中加 `ActiveSpecIds : List<GameplayEffectSpecId>`。
- [x] 2.2 删除 `HasAutoMove` / `HasPort` / `HasImmobile` / `PortDirection` / `PortDirections` 字段。
- [x] 2.3 在 `RuntimeWorldEditorLayoutEntry` 中加 `ActiveSpecIds : List<ulong>`。
- [x] 2.4 在 `RuntimeWorldEditorLayoutEntry` 中保留旧 `EffectKind` / `PortDirection` / `PortDirections` 字段为兼容只读，反序列化默认值不丢字段。
- [x] 2.5 删除 `RuntimeWorldEditorPortDirectionFlags` 枚举与所有 port 专属 helper（`ResolveOwnedPortDirectionFlags` / `ToPortDirectionFlag` / `FirstPortDirectionFromFlags` / `PortDirectionsToStrings` / `PortDirectionsFromStrings`）。

## 3. EntityMetadata 收敛

- [x] 3.1 在 `RuntimeWorldEditorEntityMetadata` 中删除 `RuntimeEffectKind` / `PortDirection` 字段，仅保留 `Kind` / `Direction`。
- [x] 3.2 删除 `RuntimeWorldEditorRuntimeEffectKind` 枚举。
- [x] 3.3 在 `CreateEntity` 中删除 `RuntimeEffectKind` / `PortDirection` 写入；`PushBox` 仍写 `PushableTag`。
- [x] 3.4 删除 `ResolveRuntimeEffectKind` 函数与所有调用点。

## 4. Snapshot 重建

- [x] 4.1 在 `TrySnapshot` 中通过 `ActiveGameplayEffect` query 反查 `Target == entity && State == Active`，把 `SpecId` 列表写入 `snapshot.ActiveSpecIds`。
- [x] 4.2 删除 `TrySnapshot` 中对 `metadata.RuntimeEffectKind` / `metadata.PortDirection` / `OwnedGameplayTag` 的 port 专属读取分支。
- [x] 4.3 inspection `OwnedPortDirections` 标签生成保持读取 `OwnedGameplayTag` 不变（仅给 inspection UI 使用）。

## 5. ToLayoutDocument 与 Save

- [x] 5.1 在 `ToLayoutDocument` 中写出 `ActiveSpecIds`（按 spec id 数字升序稳定排序）。
- [x] 5.2 在 `ToLayoutDocument` 中不再写 `EffectKind` / `PortDirection` / `PortDirections`（保持反序列化兼容但不再产出新值）。
- [x] 5.3 `SaveLayout` 在序列化前继续调 `selection.RemoveMissing(entityManager)`（保留之前的 stale 修复）。
- [x] 5.4 `SaveLayout` / `TryLoadLayout` 继续走 `Newtonsoft.Json`。

## 6. TryLoadLayout 兼容映射

- [x] 6.1 在 `TryLoadLayout` 反序列化后，遍历 entries，对 `ActiveSpecIds` 为空的 entry 应用兼容映射。
- [x] 6.2 当 entry `EffectKind == "TemporaryPort"` 时把 `PortDirections` 与旧 `PortDirection` 合并映射为 `GameplayPortEffectSpecIds.{Right/Down/Left/Up}.Value`。
- [x] 6.3 当 entry `EffectKind` 是 `TemporaryAutoMove` / `TemporaryImmobile` 时仅复原 fixture，不映射任何 spec id。
- [x] 6.4 兼容映射结果直接写入 `entry.ActiveSpecIds`，后续 PlaceLayout 走通用路径。

## 7. PlaceLayout 与 CopySelectionTo 通用 Apply

- [x] 7.1 `PlaceLayout` 在 `CreateEntity` 后遍历 `entry.ActiveSpecIds`，对每个 spec id 调 `RuntimeWorldEditorUtility.ApplyGameplayEffect(entityManager, entity, specId, "layout/" + specId.Value)`。
- [x] 7.2 `CopySelectionTo` 在 `CreateEntity` 后遍历 `source.ActiveSpecIds`，调同一 `ApplyGameplayEffect`。
- [x] 7.3 `PlaceLayout` 在 apply 前对未在 `GameplayEffectStaticSpecRegistry.TryGet` 中的 spec id 跳过 apply，使用 `GameplayPortDiagnostics.Log` 记录原因。
- [x] 7.4 当 `entry.ActiveSpecIds` 包含 4 个 port spec id 之一时，PlaceLayout 在 apply 前调 `PortEffectSpecRegistration.Register()`，确保 port spec 已注册。
- [x] 7.5 删除 `SetRuntimeEffect` 与 `ApplyPortDirectionsAsGameplayEffects` 函数。

## 8. EditMode Tests

- [x] 8.1 重写 `LayoutPortDirectionPlacesApplyRequestWithoutGraphAuthority`：构造 `ActiveSpecIds = [GameplayPortEffectSpecIds.Right.Value]` 的 layout，断言 PlaceLayout 创建 `GameplayEffectApplyRequest(SpecId = Right)` 且不创建 GraphCreateRequest / GraphEdge。
- [x] 8.2 重写 `LayoutPortRoundTrip_RebuildsApplyRequestFromOwnedPortTag`：先在 entity 上手写 `ActiveGameplayEffect(SpecId = Up)`，TrySnapshot → ToLayoutDocument → 验证 `entry.ActiveSpecIds = [Up.Value]` → PlaceLayout 后断言新 entity 上有 `GameplayEffectApplyRequest(SpecId = Up)`。
- [x] 8.3 重写 `LayoutMultiPortRoundTrip_PreservesAllPortDirections`：手写两个 `ActiveGameplayEffect(SpecId = Right / Up)`，断言 layout `ActiveSpecIds` 同时包含两个数字，PlaceLayout 后产生两个 ApplyRequest。
- [x] 8.4 重写 `LayoutLegacyPortDirectionFieldStillLoadsAsSinglePort`：构造仅含 `EffectKind = "TemporaryPort"` + `PortDirection = "Down"` 的 entry，TryLoadLayout → 断言兼容路径将 `ActiveSpecIds` 填为 `[Down.Value]`，PlaceLayout 后产生 ApplyRequest。
- [x] 8.5 新增 `LayoutLegacyPortDirectionsListLoadsAsMultiPort`：构造 `EffectKind = "TemporaryPort"` + `PortDirections = [Right, Up]`，断言 `ActiveSpecIds` 含两个 port spec id。
- [x] 8.6 新增 `LayoutNonPortGameplayEffectSpecIdRoundTrip`：在 test 中向 `GameplayEffectStaticSpecRegistry` 注册一个 test-only `GameplayEffectSpec`，将其 spec id 写入 `entry.ActiveSpecIds`，断言 PlaceLayout 创建对应 `GameplayEffectApplyRequest`。
- [x] 8.7 新增 `LayoutSkipsUnregisteredSpecId`：在 `entry.ActiveSpecIds` 中放一个未注册的 spec id，断言 PlaceLayout 仍创建 fixture，但不创建 ApplyRequest。
- [x] 8.8 保留 `SaveLayout_RefreshesStaleSnapshotsBeforeSerialization`，但断言改为 `entry.ActiveSpecIds`。
- [x] 8.9 检查 `MovePushDebugPlaytestTests`、`BehaviorPresentationEmissionTests` 等使用 `RuntimeWorldEditorEntityMetadata.PortDirection` / `RuntimeEffectKind` / `RuntimeWorldEditorPortDirectionFlags` / 旧字段的位置，按新 schema 调整。
- [x] 8.10 保留 `Inspection_ReadsOwnedPortTagsAndHardEdgesWithoutWritingFacts`、`ApplyPortGameplayEffect_CreatesGeApplyRequestAndActiveGameplayTickOnly` 行为不变。

## 9. Documentation

- [x] 9.1 更新 `docs/Path/Presentation/runtime-world-editor-path.md`：删掉 `RuntimeEffectKind` / `PortDirectionFlags` / `SetRuntimeEffect` 相关段，新增"Layout 与 GE 通用 spec id 列表"流程描述、未注册 spec id 跳过策略与兼容映射说明。
- [x] 9.2 更新 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md` 中关于 Runtime World Editor 消费 `OwnedGameplayTag` 的描述，明确 layout 通过 `ActiveGameplayEffect` 重建 `ActiveSpecIds` 而不是 port tag 投影。
- [x] 9.3 递归检查 `docs/Path/Presentation/debug-player-control-path.md` / `docs/Path/Service/Gameplay/relation-port-bridge-path.md` / `docs/Path/Presentation/runtime-debug-imgui-console-path.md`，确认无对旧 metadata 字段的引用。
- [x] 9.4 运行 `python C:\Users\Lenovo\.codex\skills\update-path-docs\scripts\check_path_links.py D:\Unity_Project_1\DG_Entity\docs\Path` 双向依赖检查。

## 10. Validation

- [x] 10.1 运行 `openspec validate refactor-runtime-world-editor-layout-ge-generic --strict --no-interactive`。
- [ ] 10.2 运行 EditMode 测试集 `RuntimeWorldEditorTests`、`MovePushDebugPlaytestTests`、`BehaviorPresentationEmissionTests`、`PresentationSystemTests`、`PresentationBodyAnimationTests`。
- [x] 10.3 如果 Unity 测试无法运行，记录原因和用户可执行的验证命令：本机 Unity MCP 当前无可用 session；直接对主项目跑 batchmode 被已打开的同项目 Unity 实例拦截；复制到临时 warmed project 后，`RuntimeWorldEditorTests` 单类和指定 EditMode 套件均在 `Application.AssetDatabase Initial Refresh End` 后等待异步操作 300 秒超时，未生成 test results XML。用户可在已打开的 Unity Editor Test Runner 中运行这些 EditMode 测试，或关闭所有同项目 Unity 后执行：`"C:\Program Files\Unity\Hub\Editor\2022.3.62f2c1\Editor\Unity.exe" -batchmode -projectPath "D:\Unity_Project_1\DG_Entity\Client\DG_ECS_Client" -runTests -testPlatform EditMode -testFilter "RuntimeWorldEditorTests;MovePushDebugPlaytestTests;BehaviorPresentationEmissionTests;PresentationSystemTests;PresentationBodyAnimationTests" -testResults "D:\Unity_Project_1\DG_Entity\Client\DG_ECS_Client\TestResults-refactor-runtime-world-editor-layout-ge-generic.xml" -logFile "D:\Unity_Project_1\DG_Entity\Client\DG_ECS_Client\Logs\refactor-runtime-world-editor-layout-ge-generic-tests.log" -quit`。
- [x] 10.4 手动验证：在 `MovePushDebug` 中放置 Actor → 通过 ContextMenu Apply Port Right → Full Tick → Apply Port Up → Full Tick → Save layout，确认生成的 json 中 `ActiveSpecIds` 包含 Right 与 Up 的 spec id 数字。
- [x] 10.5 手动验证：删除该 Actor → Load layout → 放置回去 → Full Tick → 确认 `OwnedGameplayTag` 同时含 Right 与 Up，inspection `Owned ports` 显示 `Right,Up`。
- [x] 10.6 手动验证：使用旧 `debug-selection.dgentitylayout.json` 加载，确认 PushBox 五连仍正常重建。
- [x] 10.7 手动验证：手工编辑 layout json 写入未注册 spec id，PlaceLayout 仍创建 fixture，且不创建 ApplyRequest。
- [ ] 10.8 完成后只 stage 本 change 相关文件。
- [ ] 10.9 完成后创建 git commit。

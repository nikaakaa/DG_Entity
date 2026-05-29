# Luban 导表环境

当前目录只负责导表工具链配置，不直接接入 Unity 运行时。

## 目录

- `luban.conf`：Luban 全局配置。
- `Defines/`：XML schema 定义。
- `Datas/`：源数据，`smoke_items.json` 用于验证管线；`BehaviorIdRegistry.xlsx`、`BehaviorRequestDeclaration.xlsx`、`BehaviorDefinition.xlsx`、`BehaviorProgramStep.xlsx`、`BehaviorResultTransition.xlsx` 和 `BehaviorCommandBinding.xlsx` 是行为静态配置表源。
- `Generated/Code`：生成的 C# 配置代码。
- `Generated/Data`：生成的配置数据。

## 生成

在仓库根目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File Tool\gen-luban.ps1
```

行为静态配置使用 Excel 作为编辑源，先写表再跑 Luban 和 catalog 生成：

```powershell
powershell -ExecutionPolicy Bypass -File Tool\gen-behavior-static-config.ps1
```

如果需要指定 Python：

```powershell
powershell -ExecutionPolicy Bypass -File Tool\gen-behavior-static-config.ps1 -Python C:\Path\To\python.exe
```

首次构建或更新 Luban 源码后运行：

```powershell
powershell -ExecutionPolicy Bypass -File Tool\gen-luban.ps1 -Build
```

## 验证

运行生成命令后确认：

- `Config/Luban/Generated/Code/Tables.cs` 存在。
- `Config/Luban/Generated/Code/SmokeItem.cs` 的命名空间是 `cfg`。
- `Config/Luban/Generated/Data/smoke_items.json` 存在且包含 `id = 1` 的 smoke 数据。
- `Config/Luban/Generated/Data/behavior_id_registry.json` 存在，数字 id 来自 `IdRegistry` 表显式分配。
- `Config/Luban/Generated/Data/behavior_request_declarations.json` 存在，Move / Push 只声明静态 request declaration 契约。
- `Config/Luban/Generated/Data/behavior_definitions.json` 存在，行为定义 id 来自 `IdRegistry(kind = BehaviorDefinition)`。
- `Config/Luban/Generated/Data/behavior_program_steps.json` 存在，step 使用连续 `stepIndex`，不使用额外 step 字符串 id。
- `Config/Luban/Generated/Data/behavior_result_transitions.json` 存在，result transition 使用 `ResultClassId + ReasonMatchMode + ResultReasonId`。
- `Config/Luban/Generated/Data/behavior_command_bindings.json` 存在，入口命令绑定使用 `CommandId + BehaviorDefinitionId + RequestTypeId + CommandTargetBindingId`。
- `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedIdRegistryCatalog.cs` 存在，用于校验 `IdRegistry` 中显式分配的 request、module、trace、plan、effect、authority fact 等数字 id。
- `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedStaticRequestCatalog.cs` 存在。
- `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedDefinitionCatalog.cs` 存在。
- `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedCommandBindingCatalog.cs` 存在。

Unity 行为运行时不读取 Excel、Luban schema 或 `Generated/Data` JSON；request declaration 只读取生成后的 `BehaviorGeneratedStaticRequestCatalog`，VM definition bootstrap 只读取生成后的 `BehaviorGeneratedDefinitionCatalog`，调试 / 玩家入口只读取生成后的 `BehaviorGeneratedCommandBindingCatalog`。`BehaviorGeneratedIdRegistryCatalog` 只承载 id 元数据，不执行模块、不写事实、不创建新管线。Excel 表不得配置方向、target entity、当前 blocker、winner 或本次执行数值。

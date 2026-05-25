## Context

当前目录：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/
  Authoring/
  Baker/
  Component/
  System/
  DG_ECS_Client.ECS.asmdef
```

实际架构语言已经按四层组织：

```text
Infrastructure
Domain
Service
Presentation
```

当前路径已经在第二层或第三层体现四层，例如：

```text
ECS/Component/Domain/Grid
ECS/System/Service/Behavior
ECS/Authoring/Presentation
```

这导致代码浏览时优先看到 DOTS 技术分类，而不是模块所属层级。随着 Behavior、Relation、Grid、Presentation 继续扩展，跨层搜索和 Path 文档维护会变得更绕。

## Goals / Non-Goals

Goals:

- 让运行时代码目录优先表达装载边界和领域层边界。
- 让 `Infrastructure`、`Domain`、`Service`、`Presentation` 成为 AOT 运行时代码的顶层业务分类。
- 保持 `Component`、`System`、`Authoring`、`Baker` 作为模块内部实现细节。
- 预留 HotUpdate 边界，但不在本 change 实现热更运行时代码。
- 保持程序集名、命名空间、系统顺序、ECS 行为和测试语义不变。
- 更新 Path 文档中的实际代码路径，并递归维护双向依赖。

Non-Goals:

- 不新增新的 EventBus、请求入口、Resolver、Commit、Presentation proxy 或事实写入路径。
- 不调整 ECS 组件语义、系统职责、TickPipeline 顺序或 EntityLifecycle 语义。
- 不把 HotUpdate 变成可以直接写 Domain 权威事实的路径。
- 不把 `ECS` 作为新的领域层或长期架构层。
- 不在 proposal 阶段移动代码或修改实现。

## Decisions

### Decision: 顶层先表达装载边界

长期目录以 `Runtime/AOT` 和未来可能的 `Runtime/HotUpdate` 表达编译 / 装载边界。

目标形态：

```text
Assets/Game/Runtime/
  AOT/
    Infrastructure/
    Domain/
    Service/
    Presentation/

  HotUpdate/
    DomainConfig/
    ServiceRules/
    PresentationConfig/
```

本 change 只迁移现有 AOT 代码。HotUpdate 只记录边界原则，不创建未批准的热更执行链路。

### Decision: AOT 顶层按四层组织

目标 AOT 目录：

```text
Assets/Game/Runtime/AOT/
  Infrastructure/
    Tick/
      Components/
      Systems/
    Event/
      Components/
      Systems/
    Destroy/
      Components/
      Systems/

  Domain/
    Core/
      Components/
    Grid/
      Components/
      Systems/
    Relation/
      Tree/
        Components/
        Systems/
      Graph/
        Components/
        Systems/
      Body/
        Components/
        Systems/
      Protocol/
        Components/
        Systems/

  Service/
    Behavior/
      Runtime/
        Core/
          Components/
        Control/
          Components/
          Systems/
        Program/
          Components/
          Systems/
        Wait/
          Components/
      Request/
        Core/
          Components/
        Lifecycle/
          Components/
          Systems/
        Result/
          Components/
          Systems/
      Resolver/
        Components/
        Systems/
      Arbitration/
        Components/
        Systems/
      Commit/
        Components/
        Systems/
      Policy/
        Components/
        Systems/

  Presentation/
    PrefabCatalog/
      Authoring/
      Bakers/
    Materialization/
      Components/
      Systems/
```

具体模块可以保留现有更细的子目录，但分类顺序必须是：

```text
装载边界 -> 领域层 -> 领域模块 -> 实现形态
```

### Decision: `ECS` 不是长期顶层架构目录

`ECS` 是实现技术，不是领域层。迁移后不再用 `Runtime/AOT/ECS` 包住全部四层代码。

程序集文件可以迁移到 `Runtime/AOT/DG_ECS_Client.ECS.asmdef`，也可以在实施时通过最小步骤先保持程序集名不变。无论文件位置如何，程序集名继续表达这是 ECS 运行时程序集，目录不再用 `ECS` 作为架构顶层。

### Decision: 移动代码不改变命名空间和系统顺序

本 change 是目录结构重构，不改变：

```text
C# namespace
ECS component shape
SystemGroup
UpdateBefore / UpdateAfter
TickPipelineFlags
EntityLifecycle
Resolver / Arbitration / Commit 责任边界
Presentation 只读边界
```

如果迁移时发现必须修改这些语义，实施必须停下来补 OpenSpec，而不是把语义变化混进目录重构。

### Decision: HotUpdate 只能提供数据或策略输入

HotUpdate 当前只允许作为未来边界被文档化。它可以在未来提供：

```text
行为配置
规则表
VM 指令数据
非权威策略参数
表现配置
```

但最终事实写入仍必须通过 AOT 中已批准的链路：

```text
Request -> Resolver -> Arbitration -> Commit -> Domain Fact
```

任何让 HotUpdate 直接写 Domain 权威事实、直接销毁实体、直接驱动 Presentation proxy 或绕过 TickPipeline 的设计，都必须另起 OpenSpec change。

## Risks / Trade-offs

- Risk: Unity `.meta` 移动错误导致 GUID 丢失。缓解：实施时使用 Unity / 文件移动方式保留 `.meta`，并检查 `.meta` 数量和引用。
- Risk: asmdef 位置变化导致编译或测试引用失效。缓解：保持程序集 name 不变，运行 Unity EditMode 测试和 Console 编译检查。
- Risk: 大量 Path 文档路径变更导致依赖链单向。缓解：实施阶段运行 Path dependency checker，逐个修复双向依赖。
- Risk: 活跃 OpenSpec change 中的路径与迁移目标冲突。缓解：实施前检查活跃 changes，并在目录迁移后更新相关 change 的任务或文档引用。

## Migration Plan

1. 盘点 `Runtime/AOT/ECS` 下所有 `.cs`、`.asmdef` 和 `.meta` 文件。
2. 确认每个文件所属四层和模块。
3. 创建 `Runtime/AOT/{Infrastructure,Domain,Service,Presentation}` 目标目录。
4. 按模块移动组件、系统、Authoring、Baker 和泛型注册文件，保留 `.meta`。
5. 移动或保留 asmdef，并保证 `DG_ECS_Client.ECS` 程序集名和引用不变。
6. 更新测试、Path 文档和 Goal README 中的路径引用。
7. 运行 Unity EditMode 测试、Path dependency checker 和 OpenSpec 校验。

## Resolved Questions

- `DG_ECS_Client.ECS.asmdef` 已在本 change 中移动到 `Runtime/AOT` 根目录，程序集 name 保持 `DG_ECS_Client.ECS` 不变。
- `Assets/Game/RunTime` 与 `Assets/Game/Runtime` 的大小写不一致已在当前 Goal / Path / project 文档中统一到 `Runtime`；本 change 不额外创建 `RunTime` 兼容路径。

## MODIFIED Requirements
### Requirement: MovePush Downstream Ownership Under Configured VM
MovePush SHALL keep a single owner for downstream push request creation when behavior configuration and MovePush blocked-by-pushable handling both participate in a flow. A single source blocked-by-pushable outcome SHALL NOT create duplicate downstream PushRequests through both automatic MovePush handling and VM-configured branch emission. MovePush-owned result reasons such as `PushRequestCreated` SHALL be declared or accessed from MovePush-owned static id data, not from Pipeline common result reason constants.

#### Scenario: Automatic downstream push remains single owner
- **GIVEN** the current MovePush automatic blocked-by-pushable handler is enabled
- **AND** a Move or Push request produces `BlockedByPushable`
- **WHEN** MovePush handling creates a downstream PushRequest
- **THEN** the source request may finish as `PushRequestCreated`
- **AND** a configured VM branch for the same source result does not create a second equivalent PushRequest in the same ownership mode

#### Scenario: First version keeps automatic downstream push
- **WHEN** the first behavior configuration-driven boundary implementation is applied
- **THEN** MovePush automatic blocked-by-pushable propagation remains enabled
- **AND** VM configuration may branch after observing `PushRequestCreated`
- **AND** VM configuration does not become the owner of the downstream PushRequest in that first version

#### Scenario: VM-owned downstream push requires explicit mode
- **GIVEN** a future approved configuration mode makes VM branch steps responsible for creating downstream PushRequests
- **WHEN** a Move or Push request produces a pushable-blocked result
- **THEN** automatic MovePush downstream request creation is disabled or made non-authoritative for that request mode
- **AND** the VM-configured branch is the single owner that emits the follow-up PushRequest
- **AND** the follow-up request still enters the standard request, declaration, resolver, consequence, plan, commit, and result lifecycle path

#### Scenario: MovePush request ids are not the whole config boundary
- **WHEN** behavior configuration support is added
- **THEN** the change does not require immediately replacing `Move` and `Push` request type constants
- **AND** the critical boundary remains whether request declaration, module reducer / solver, Plan Arbitration, and Commit are preserved

#### Scenario: PushRequestCreated reason belongs to MovePush
- **WHEN** MovePush code writes the blocked-by-pushable terminal reason
- **THEN** it uses a MovePush-owned reason id or generated static id for `PushRequestCreated`
- **AND** the numeric id matches the `IdRegistry` entry for `推动请求已创建`
- **AND** Pipeline common result reason constants do not need to name `PushRequestCreated`

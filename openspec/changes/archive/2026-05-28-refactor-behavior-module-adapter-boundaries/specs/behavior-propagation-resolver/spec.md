## ADDED Requirements

### Requirement: Resolver Contract Writer
Behavior Resolver SHALL provide optional reusable non-authoritative contract writer helpers for common resolver declaration patterns. These helpers SHALL only add resolver marker / scope / edge filter declaration components and SHALL NOT perform resolution, terminal failure, plan creation, authority writes, or concrete business branching.

#### Scenario: Target scoped body contract helper writes markers only
- **WHEN** a module requests target-scoped body resolution for an approved scope
- **THEN** the helper may add `BehaviorResolveWithTargetScopedBody`
- **AND** it may add `BehaviorResolveScope<TScope>`
- **AND** it does not add `BehaviorResolveResult`
- **AND** it does not add `BehaviorResolvedBody`, `BehaviorResolvedMember`, or `BehaviorResolvedEdge`

#### Scenario: Contract helper is business agnostic
- **WHEN** MovePush, future Rotate, or future Rope modules use the helper
- **THEN** the helper does not inspect `BehaviorRequestTypeId`
- **AND** it does not reference concrete request type catalogs
- **AND** it does not read typed business input components

#### Scenario: Contract helper does not bypass resolver validation
- **WHEN** a helper writes resolver declaration markers
- **THEN** resolver declaration count / validation systems still validate strategy, scope, and edge filter counts
- **AND** concrete resolver strategy systems still own resolver output

#### Scenario: Contract helper does not write authority facts
- **WHEN** a helper is executed by a request declaration module
- **THEN** it does not write `GridPosition`, `TreeChild`, `GraphEdge`, `BodyMember`, `BodySourceTag<TScope>`, `PendingDestroy`, `DestroyRequest`, `BehaviorResult`, or GE authority facts

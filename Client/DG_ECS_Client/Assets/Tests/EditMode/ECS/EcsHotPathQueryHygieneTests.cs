using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Unity.Entities;

public sealed class EcsHotPathQueryHygieneTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void RelationBodyHotPathSystemsCacheStableEntityQueries()
    {
        AssertQueryFields(
            typeof(ScopedBodySourceDirtySystem<RigidBodyScopeTag>),
            "tickQuery");
        AssertQueryFields(
            typeof(ScopedBodyLifecycleSystem<RigidBodyScopeTag, HardEdgeTag>),
            "tickQuery",
            "dirtyQuery",
            "sourceQuery",
            "bodyQuery",
            "ownerIndexDirtyQuery",
            "affectedSetQuery",
            "ownerAffectedSetQuery");
        AssertQueryFields(
            typeof(ScopedBodyMemberOwnerIndexSystem<RigidBodyScopeTag>),
            "tickQuery",
            "ownerQuery",
            "bodyQuery",
            "dirtyQuery",
            "affectedSetQuery");
        AssertQueryFields(
            typeof(ScopedBodyGraphDirtySystem<RigidBodyScopeTag, HardEdgeTag>),
            "tickQuery",
            "createRequestQuery",
            "retagRequestQuery",
            "destroyRequestQuery",
            "dirtyQuery",
            "affectedSetQuery");
        AssertQueryFields(
            typeof(ScopedBodyDirtyFromDestroySystem<RigidBodyScopeTag, HardEdgeTag>),
            "tickQuery",
            "destroyEventQuery",
            "scopeEdgeQuery",
            "dirtyQuery",
            "affectedSetQuery");
        AssertQueryFields(
            typeof(ScopedBodySourceCommandSystem<RigidBodyScopeTag>),
            "tickQuery",
            "declareRequestQuery",
            "revokeRequestQuery",
            "dirtyQuery",
            "affectedSetQuery");
    }

    [Test]
    public void MovementAndDerivedIndexHotPathSystemsCacheStableEntityQueries()
    {
        AssertQueryFields(
            typeof(BehaviorMovementContributionReducerSystem),
            "tickQuery",
            "simulationTickQuery",
            "contributionQuery");
        AssertQueryFields(
            typeof(BehaviorMovementSolveSystem),
            "tickQuery",
            "simulationTickQuery",
            "reductionQuery");
        AssertQueryFields(
            typeof(BehaviorMovementPlanBuildSystem),
            "tickQuery",
            "simulationTickQuery",
            "solveOutcomeQuery");
        AssertQueryFields(
            typeof(BehaviorMovePushBlockedByPushableSystem),
            "tickQuery",
            "simulationTickQuery",
            "solveOutcomeQuery",
            "pushRequestDedupeQuery");
        AssertQueryFields(
            typeof(GraphLifecycleSystem),
            "tickQuery",
            "createRequestQuery",
            "retagRequestQuery",
            "destroyRequestQuery",
            "incidentDirtyQuery");
        AssertQueryFields(
            typeof(GraphIncidentIndexBuildSystem),
            "tickQuery",
            "dirtyQuery",
            "incidentBufferQuery",
            "graphEdgeQuery");
        AssertQueryFields(
            typeof(GraphIncidentIndexDirtyFromDestroySystem),
            "tickQuery",
            "destroyEventQuery",
            "graphEdgeQuery",
            "dirtyQuery");
        AssertQueryFields(
            typeof(GridSpatialIndexBuildSystem),
            "tickQuery",
            "stateQuery",
            "fingerprintQuery",
            "dirtyQuery",
            "inputQuery");
    }

    [Test]
    public void TargetHotPathSystemsDoNotCreateEntityQueryInsideUpdateHelpers()
    {
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodySourceDirtySystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyLifecycleSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyMemberOwnerIndexSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyGraphDirtySystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyDirtyFromDestroySystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphLifecycleSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexBuildSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexDirtyFromDestroySystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs");
        AssertNoCreateEntityQuery("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs");
    }

    [Test]
    public void RelationBodyDerivedHotPathDoesNotKeepGlobalCoverageOrEdgeScanQueries()
    {
        AssertNoField(typeof(ScopedBodySourceDirtySystem<RigidBodyScopeTag>), "sourceQuery");
        AssertNoField(typeof(ScopedBodySourceDirtySystem<RigidBodyScopeTag>), "bodyQuery");
        AssertNoField(typeof(ScopedBodySourceDirtySystem<RigidBodyScopeTag>), "dirtyQuery");
        AssertNoField(typeof(ScopedBodyLifecycleSystem<RigidBodyScopeTag, HardEdgeTag>), "edgeQuery");
    }

    [Test]
    public void MovePushDownstreamReusesCurrentUpdateDedupeCandidates()
    {
        var text = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs");

        Assert.That(text, Does.Contain("CollectPushRequestDedupeCandidates()"));
        Assert.That(text, Does.Contain("ref NativeList<PushRequestDedupeCandidate> pushRequestCandidates"));
        Assert.That(text, Does.Contain("pushRequestCandidates.Add(new PushRequestDedupeCandidate"));
        Assert.That(text, Does.Not.Contain("EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestDedupeKey))"));
    }

    private static void AssertQueryFields(Type systemType, params string[] fieldNames)
    {
        for (int i = 0; i < fieldNames.Length; i++)
        {
            var field = systemType.GetField(fieldNames[i], PrivateInstance);
            Assert.That(field, Is.Not.Null, $"{systemType.Name}.{fieldNames[i]}");
            Assert.That(field.FieldType, Is.EqualTo(typeof(EntityQuery)), $"{systemType.Name}.{fieldNames[i]}");
        }
    }

    private static void AssertNoField(Type systemType, string fieldName)
    {
        var field = systemType.GetField(fieldName, PrivateInstance);
        Assert.That(field, Is.Null, $"{systemType.Name}.{fieldName}");
    }

    private static void AssertNoCreateEntityQuery(string path)
    {
        var text = File.ReadAllText(path);
        Assert.That(text, Does.Not.Contain("EntityManager.CreateEntityQuery("), path);
    }
}

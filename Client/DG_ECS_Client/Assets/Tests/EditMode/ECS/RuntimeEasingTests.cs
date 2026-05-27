using NUnit.Framework;
using Unity.Entities;

public sealed class RuntimeEasingTests
{
    private const float Tolerance = 0.0001f;

    [Test]
    public void RuntimeEasing_AllCurvesStartAtZero()
    {
        foreach (var kind in AllKinds())
        foreach (var mode in AllModes())
        {
            Assert.That(RuntimeEasing.Evaluate(kind, mode, 0f), Is.EqualTo(0f).Within(Tolerance), kind + " " + mode);
        }
    }

    [Test]
    public void RuntimeEasing_AllCurvesEndAtOne()
    {
        foreach (var kind in AllKinds())
        foreach (var mode in AllModes())
        {
            Assert.That(RuntimeEasing.Evaluate(kind, mode, 1f), Is.EqualTo(1f).Within(Tolerance), kind + " " + mode);
        }
    }

    [Test]
    public void RuntimeEasing_ProgressBelowZeroClampsToZero()
    {
        foreach (var kind in AllKinds())
        foreach (var mode in AllModes())
        {
            var clamped = RuntimeEasing.Evaluate(kind, mode, 0f);

            Assert.That(RuntimeEasing.Evaluate(kind, mode, -0.5f), Is.EqualTo(clamped).Within(Tolerance), kind + " " + mode);
        }
    }

    [Test]
    public void RuntimeEasing_ProgressAboveOneClampsToOne()
    {
        foreach (var kind in AllKinds())
        foreach (var mode in AllModes())
        {
            var clamped = RuntimeEasing.Evaluate(kind, mode, 1f);

            Assert.That(RuntimeEasing.Evaluate(kind, mode, 1.5f), Is.EqualTo(clamped).Within(Tolerance), kind + " " + mode);
        }
    }

    [Test]
    public void RuntimeEasing_NonBackCurvesStayInUnitRange()
    {
        foreach (var kind in AllNonBackKinds())
        foreach (var mode in AllModes())
        {
            for (var i = 0; i <= 20; i++)
            {
                var value = RuntimeEasing.Evaluate(kind, mode, i / 20f);

                Assert.That(value, Is.GreaterThanOrEqualTo(0f - Tolerance), kind + " " + mode);
                Assert.That(value, Is.LessThanOrEqualTo(1f + Tolerance), kind + " " + mode);
            }
        }
    }

    [Test]
    public void RuntimeEasing_NonBackCurvesAreMonotonic()
    {
        foreach (var kind in AllNonBackKinds())
        foreach (var mode in AllModes())
        {
            var previous = RuntimeEasing.Evaluate(kind, mode, 0f);

            for (var i = 1; i <= 20; i++)
            {
                var current = RuntimeEasing.Evaluate(kind, mode, i / 20f);

                Assert.That(current + Tolerance, Is.GreaterThanOrEqualTo(previous), kind + " " + mode);
                previous = current;
            }
        }
    }

    [Test]
    public void RuntimeEasing_LinearIgnoresMode()
    {
        for (var i = 0; i <= 10; i++)
        {
            var t = i / 10f;

            Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Linear, RuntimeEasingMode.In, t), Is.EqualTo(t).Within(Tolerance));
            Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Linear, RuntimeEasingMode.Out, t), Is.EqualTo(t).Within(Tolerance));
            Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Linear, RuntimeEasingMode.InOut, t), Is.EqualTo(t).Within(Tolerance));
        }
    }

    [Test]
    public void RuntimeEasing_EvaluateDispatchesToModeCurves()
    {
        foreach (var kind in AllKinds())
        {
            Assert.That(RuntimeEasing.Evaluate(kind, RuntimeEasingMode.In, 0.35f), Is.EqualTo(RuntimeEasing.EaseIn(kind, 0.35f)).Within(Tolerance), kind.ToString());
            Assert.That(RuntimeEasing.Evaluate(kind, RuntimeEasingMode.Out, 0.35f), Is.EqualTo(RuntimeEasing.EaseOut(kind, 0.35f)).Within(Tolerance), kind.ToString());
            Assert.That(RuntimeEasing.Evaluate(kind, RuntimeEasingMode.InOut, 0.35f), Is.EqualTo(RuntimeEasing.EaseInOut(kind, 0.35f)).Within(Tolerance), kind.ToString());
        }
    }

    [Test]
    public void RuntimeEasing_BackAllowsOvershootButKeepsEndpoints()
    {
        Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Back, RuntimeEasingMode.In, 0.2f), Is.LessThan(0f));
        Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Back, RuntimeEasingMode.Out, 0.8f), Is.GreaterThan(1f));
        Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Back, RuntimeEasingMode.InOut, 0f), Is.EqualTo(0f).Within(Tolerance));
        Assert.That(RuntimeEasing.Evaluate(RuntimeEasingKind.Back, RuntimeEasingMode.InOut, 1f), Is.EqualTo(1f).Within(Tolerance));
    }

    [Test]
    public void RuntimeEasing_DoesNotCreateEntitiesOrRequireWorldState()
    {
        using var world = new World("RuntimeEasingTests");
        var entityManager = world.EntityManager;
        var before = entityManager.UniversalQuery.CalculateEntityCount();

        RuntimeEasing.Evaluate(RuntimeEasingKind.Cubic, RuntimeEasingMode.InOut, 0.5f);

        Assert.That(entityManager.UniversalQuery.CalculateEntityCount(), Is.EqualTo(before));
    }

    private static RuntimeEasingKind[] AllKinds()
    {
        return new[]
        {
            RuntimeEasingKind.Linear,
            RuntimeEasingKind.Quad,
            RuntimeEasingKind.Cubic,
            RuntimeEasingKind.Quart,
            RuntimeEasingKind.Quint,
            RuntimeEasingKind.Sine,
            RuntimeEasingKind.Expo,
            RuntimeEasingKind.Circ,
            RuntimeEasingKind.Back
        };
    }

    private static RuntimeEasingKind[] AllNonBackKinds()
    {
        return new[]
        {
            RuntimeEasingKind.Linear,
            RuntimeEasingKind.Quad,
            RuntimeEasingKind.Cubic,
            RuntimeEasingKind.Quart,
            RuntimeEasingKind.Quint,
            RuntimeEasingKind.Sine,
            RuntimeEasingKind.Expo,
            RuntimeEasingKind.Circ
        };
    }

    private static RuntimeEasingMode[] AllModes()
    {
        return new[]
        {
            RuntimeEasingMode.In,
            RuntimeEasingMode.Out,
            RuntimeEasingMode.InOut
        };
    }
}

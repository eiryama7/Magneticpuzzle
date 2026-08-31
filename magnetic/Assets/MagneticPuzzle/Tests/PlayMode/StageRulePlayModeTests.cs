using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class StageRulePlayModeTests
{
    private readonly System.Collections.Generic.List<GameObject> objects =
        new System.Collections.Generic.List<GameObject>();

    [UnityTest]
    public IEnumerator 同時ゴール条件は保持時間を満たすまで未達成()
    {
        StageRuleConfig config = ScriptableObject.CreateInstance<StageRuleConfig>();
        config.stageId = "PlayModeTest";
        config.challengeId = "simultaneous";
        config.requireAllBallsSimultaneously = true;
        config.simultaneousGoalHoldSeconds = 0.2f;
        config.useFallFailure = false;
        GameObject runtimeObject = new GameObject("runtime");
        objects.Add(runtimeObject);
        StageRuleRuntime runtime = runtimeObject.AddComponent<StageRuleRuntime>();
        runtime.Initialize(config, "PlayModeTest");

        runtime.NotifyAllBallsInGoal(true);
        runtime.TickGoalHold(0.1f);
        Assert.That(runtime.ValidateGoal().canClear, Is.False);
        runtime.TickGoalHold(0.1f);
        Assert.That(runtime.ValidateGoal().canClear, Is.True);
        yield return null;
        Object.DestroyImmediate(config);
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        for (int index = objects.Count - 1; index >= 0; index--)
        {
            if (objects[index] != null) Object.Destroy(objects[index]);
        }
        yield return null;
    }
}

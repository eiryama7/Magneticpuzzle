#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageRuleTestSceneTests
{
    private const string ScenePath = "Assets/Scenes/StageRuleSystemTest.unity";

    [Test]
    public void TestScene_実行に必要な参照とボール設定が揃っている()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            StageRuleProvider[] providers = GetComponents<StageRuleProvider>(roots);
            StageResetManager[] resetManagers = GetComponents<StageResetManager>(roots);
            balls[] ballControllers = GetComponents<balls>(roots);
            SignalDoor[] doors = GetComponents<SignalDoor>(roots);
            SignalMovingPlatform[] platforms = GetComponents<SignalMovingPlatform>(roots);

            Assert.That(providers, Has.Length.EqualTo(1));
            Assert.That(providers[0].RuleConfig, Is.Not.Null);
            Assert.That(resetManagers, Has.Length.EqualTo(1));
            Assert.That(ballControllers, Has.Length.EqualTo(2));
            for (int index = 0; index < ballControllers.Length; index++)
            {
                GameObject ballObject = ballControllers[index].gameObject;
                Assert.That(ballObject.GetComponent<Rigidbody>(), Is.Not.Null);
                Assert.That(ballObject.GetComponent<Rigidbody>().useGravity, Is.False);
                Assert.That(ballObject.GetComponent<beachball>(), Is.Not.Null);
            }

            Assert.That(doors, Has.Length.EqualTo(1));
            AssertReferenceIsAssigned(doors[0], "closedTransform");
            AssertReferenceIsAssigned(doors[0], "openTransform");
            Assert.That(platforms, Has.Length.EqualTo(1));
            AssertReferenceIsAssigned(platforms[0], "pointA");
            AssertReferenceIsAssigned(platforms[0], "pointB");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void TestScene_BuildSettingsには含まれない()
    {
        Assert.That(EditorBuildSettings.scenes.Any(item => item.path == ScenePath), Is.False);
    }

    private static T[] GetComponents<T>(GameObject[] roots) where T : Component
    {
        return roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }

    private static void AssertReferenceIsAssigned(Object target, string propertyName)
    {
        SerializedProperty property = new SerializedObject(target).FindProperty(propertyName);
        Assert.That(property, Is.Not.Null, propertyName + "が見つかりません");
        Assert.That(property.objectReferenceValue, Is.Not.Null, propertyName + "が未設定です");
    }
}
#endif

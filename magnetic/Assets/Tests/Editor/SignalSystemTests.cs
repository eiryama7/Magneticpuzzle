#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

public class SignalSystemTests
{
    [Test]
    public void SignalCombine_AnyとAllを正しく評価する()
    {
        GameObject registryObject = new GameObject("signal-registry-test");
        SignalRegistry registry = registryObject.AddComponent<SignalRegistry>();
        GameObject emitterAObject = new GameObject("emitter-a");
        GameObject emitterBObject = new GameObject("emitter-b");
        SignalEmitter emitterA = emitterAObject.AddComponent<SignalEmitter>();
        SignalEmitter emitterB = emitterBObject.AddComponent<SignalEmitter>();
        emitterA.Configure("a", false);
        emitterB.Configure("b", false);
        GameObject receiverObject = new GameObject("receiver");
        SignalReceiver receiver = receiverObject.AddComponent<SignalReceiver>();
        receiver.Configure(new[] { "a", "b" }, SignalCombineMode.Any, false);
        registry.RegisterEmitter(emitterA);
        registry.RegisterEmitter(emitterB);
        registry.RegisterReceiver(receiver);

        emitterA.Activate();
        Assert.That(receiver.CurrentState, Is.True);
        emitterA.Deactivate();
        Assert.That(receiver.CurrentState, Is.False);
        receiver.Configure(new[] { "a", "b" }, SignalCombineMode.All, false);
        emitterA.Activate();
        Assert.That(receiver.CurrentState, Is.False);
        emitterB.Activate();
        Assert.That(receiver.CurrentState, Is.True);

        Object.DestroyImmediate(receiverObject);
        Object.DestroyImmediate(emitterAObject);
        Object.DestroyImmediate(emitterBObject);
        Object.DestroyImmediate(registryObject);
    }

    [Test]
    public void Signal登録_同じEmitterを二重登録してもイベントは一度だけ()
    {
        GameObject registryObject = new GameObject("signal-registry-test");
        SignalRegistry registry = registryObject.AddComponent<SignalRegistry>();
        GameObject emitterObject = new GameObject("emitter");
        SignalEmitter emitter = emitterObject.AddComponent<SignalEmitter>();
        emitter.Configure("unique", false);
        GameObject receiverObject = new GameObject("receiver");
        SignalReceiver receiver = receiverObject.AddComponent<SignalReceiver>();
        receiver.Configure(new[] { "unique" }, SignalCombineMode.Any, false);
        registry.RegisterEmitter(emitter);
        registry.RegisterReceiver(receiver);
        int eventCount = 0;
        receiver.StateChanged += _ => eventCount++;
        registry.RegisterEmitter(emitter);
        registry.RegisterEmitter(emitter);

        emitter.Activate();
        Assert.That(eventCount, Is.EqualTo(1));

        Object.DestroyImmediate(receiverObject);
        Object.DestroyImmediate(emitterObject);
        Object.DestroyImmediate(registryObject);
    }

    [Test]
    public void Signal解除_最後のEmitterを解除するとReceiverもOFFになる()
    {
        GameObject registryObject = new GameObject("signal-registry-test");
        SignalRegistry registry = registryObject.AddComponent<SignalRegistry>();
        GameObject emitterObject = new GameObject("emitter");
        SignalEmitter emitter = emitterObject.AddComponent<SignalEmitter>();
        emitter.Configure("temporary", true);
        GameObject receiverObject = new GameObject("receiver");
        SignalReceiver receiver = receiverObject.AddComponent<SignalReceiver>();
        receiver.Configure(new[] { "temporary" }, SignalCombineMode.Any, false);
        registry.RegisterEmitter(emitter);
        registry.RegisterReceiver(receiver);

        Assert.That(receiver.CurrentState, Is.True);
        registry.UnregisterEmitter(emitter);
        Assert.That(receiver.CurrentState, Is.False);

        Object.DestroyImmediate(receiverObject);
        Object.DestroyImmediate(emitterObject);
        Object.DestroyImmediate(registryObject);
    }
}
#endif

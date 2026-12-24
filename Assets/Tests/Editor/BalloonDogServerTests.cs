using System;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public sealed class BalloonDogServerTests
{
    const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Type Online = Type.GetType("BalloonDogOnline, Assembly-CSharp", true);
    GameObject root;
    Component game;
    float scale;
    void Set(string field, object value) => Online.GetField(field, Flags).SetValue(game, value);
    T Get<T>(string field) => (T)Online.GetField(field, Flags).GetValue(game);
    object Call(string name, params object[] args) => Online.GetMethod(name, Flags).Invoke(game, args);

    [SetUp]
    public void SetUp()
    {
        scale = Time.timeScale;
        root = new GameObject("ServerTest");
        game = root.AddComponent(Online);
        Call("BuildCover");
        Call("Block");
        Set("busy", true);
        Set("deadline", 30f);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = scale;
        UnityEngine.Object.DestroyImmediate(root);
    }

    [Test]
    public void SlowResponseDoesNotInvalidateVerification()
    {
        Set("verify", false);
        Call("CheckDeadline", 12f);
        Assert.IsFalse(Get<bool>("verify"));
        Assert.IsFalse(Get<bool>("serverDelayed"));
        Assert.IsTrue(Get<bool>("busy"));
    }

    [Test]
    public async Task TimeoutRetriesAndLateLoginCannotReleaseNewRequest()
    {
        var scores = Type.GetType("BalloonDogScores, Assembly-CSharp", true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var login = scores.GetField("login", flags);
        var start = scores.GetMethod("GetOrStartLogin", flags);
        var expire = scores.GetMethod("ExpireLogin", flags);
        var previous = login.GetValue(null);
        var delayed = new TaskCompletionSource<bool>();
        var fresh = new TaskCompletionSource<bool>();
        int calls = 0;
        Func<Task, Task> authenticate = _ => ++calls == 1 ? delayed.Task : fresh.Task;
        Task Connect() => (Task)start.Invoke(null, new object[] { authenticate });
        try
        {
            login.SetValue(null, null);
            Task first = Connect();
            var request = (Task)Call("Synchronize");
            Assert.AreSame(first, Get<Task>("pendingLogin"));
            Call("CheckDeadline", Get<float>("deadline") + 1f);
            Assert.IsInstanceOf<TimeoutException>(first.Exception?.InnerException);
            await request;
            Assert.IsFalse(Get<bool>("busy"));
            Assert.IsTrue(Get<bool>("serverDelayed"));
            Assert.IsNull(Get<Image>("offlineIcon"));
            Assert.IsTrue(Get<bool>("verify"));
            Assert.Greater(Get<float>("nextCheck"), 0);
            Call("RetryNow");
            Assert.AreEqual(0f, Get<float>("nextCheck"));
            Task second = Connect();
            Assert.AreNotSame(first, second);
            Assert.AreSame(second, Connect());
            Assert.AreEqual(2, calls);
            Set("busy", true);
            expire.Invoke(null, new object[] { first });
            delayed.SetResult(true);
            Assert.IsFalse(second.IsCompleted);
            Assert.IsTrue(Get<bool>("busy"));
            Assert.IsFalse(Get<bool>("ready"));
            fresh.SetResult(true);
            await second;
            Assert.IsTrue(second.IsCompletedSuccessfully);
        }
        finally { login.SetValue(null, previous); }
    }

    [Test]
    public async Task StandaloneLoginCanRetryBeforeOldSdkCallReturns()
    {
        var scores = Type.GetType("BalloonDogScores, Assembly-CSharp", true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var login = scores.GetField("login", flags);
        var previous = login.GetValue(null);
        var stalled = new TaskCompletionSource<bool>();
        try
        {
            login.SetValue(null, null);
            Task Start(Func<Task, Task> fn) => (Task)scores.GetMethod("GetOrStartLogin", flags)
                .Invoke(null, new object[] { fn });
            var old = Start(_ => stalled.Task);
            await (Task)scores.GetMethod("ExpireAfter", flags).Invoke(null, new object[] { old, 1 });
            Assert.IsInstanceOf<TimeoutException>(old.Exception?.InnerException);
            var next = Start(_ => Task.CompletedTask);
            Assert.IsTrue(next.IsCompletedSuccessfully);
            stalled.SetException(new InvalidOperationException("Late SDK failure"));
            Assert.IsTrue(next.IsCompletedSuccessfully);
            Assert.AreSame(next, ((TaskCompletionSource<bool>)login.GetValue(null)).Task);
        }
        finally { login.SetValue(null, previous); }
    }

    [Test]
    public void SaveCannotBeDuplicatedByTimeoutOrManualRetry()
    {
        var pending = new TaskCompletionSource<bool>();
        Set("pendingWrite", pending.Task);
        Call("CheckDeadline", 31f);
        Call("RetryNow");
        Assert.IsFalse(Get<bool>("busy"));
        Assert.IsTrue(Get<bool>("verify"));
        var error = Assert.Throws<TargetInvocationException>(() => Call("ResolvePendingWrite", true, null));
        Assert.IsInstanceOf<TimeoutException>(error.InnerException);
        Assert.AreSame(pending.Task, Get<Task>("pendingWrite"));
        pending.SetResult(true);
        Call("ResolvePendingWrite", false, null);
        Assert.IsNull(Get<Task>("pendingWrite"));
    }

    [Test]
    public void ChangedRevisionAllowsValidationOfLostSaveResponse()
    {
        Set("revision", "old");
        Set("pendingWrite", new TaskCompletionSource<bool>().Task);
        Call("ResolvePendingWrite", true, "new");
        Assert.IsNull(Get<Task>("pendingWrite"));
    }

    [Test]
    public void ServerPanelHasRetryAndStatusWithoutOfflineIcon()
    {
        object[] args = { Get<GameObject>("cover").transform, new UnityEngine.Events.UnityAction(() => Call("RetryNow")), null, null };
        var ui = Type.GetType("BalloonDogModernUI, Assembly-CSharp", true);
        var panel = (GameObject)ui.GetMethod("BuildServerRetry", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        Assert.IsNotNull(args[3]);
        Assert.AreEqual("RetryServer", ((Button)args[2]).name);
        Assert.IsNull(panel.transform.Find("OfflineWifi"));
    }
}

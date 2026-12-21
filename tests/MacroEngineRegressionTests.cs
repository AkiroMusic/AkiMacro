using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using AkiMacro.Input;
using AkiMacro.MacroEngine;
using AkiMacro.ViewModels;
using Xunit;

namespace AkiMacro.Tests;

public class MacroEngineRegressionTests
{
    private sealed class ThrowingButtonStateProvider : IButtonStateProvider
    {
        public bool IsXButton1Pressed() => throw new InvalidOperationException("boom");
        public bool IsXButton2Pressed() => false;
    }

    private sealed class OneShotX1Provider : IButtonStateProvider
    {
        private int _calls;

        public bool IsXButton1Pressed()
        {
            Interlocked.Increment(ref _calls);
            return _calls == 1;
        }

        public bool IsXButton2Pressed() => false;
    }

    [Fact]
    public void RotationWorker_Should_Restart_After_Stop()
    {
        var worker = new RotationWorker();
        var btn = new FakeButtonStateProvider();
        var sim = new FakeInputSimulator();

        btn.X1Pressed = true;
        worker.Start(btn, sim);
        Assert.True(SpinWait.SpinUntil(() => sim.Count > 0, 1500));
        Assert.True(worker.IsRunning);

        worker.Stop();
        Assert.False(worker.IsRunning);
        btn.X1Pressed = false;
        sim.Clear();

        worker.Start(btn, sim);
        Assert.True(SpinWait.SpinUntil(() => worker.IsRunning, 500));
        btn.X1Pressed = true;
        Assert.True(SpinWait.SpinUntil(() => sim.Count > 0, 1500), "Restarted rotation worker should move the mouse while X1 is held");

        worker.Stop();
        Assert.False(worker.IsRunning);
    }

    [Fact]
    public void DoubleClickWorker_Should_Restart_After_Stop()
    {
        var worker = new DoubleClickWorker();
        var btn = new FakeButtonStateProvider();
        var sim = new FakeInputSimulator();

        sim.FailAfterCallCount = 0;
        btn.X2Pressed = true;
        worker.Start(btn, sim);
        Assert.True(SpinWait.SpinUntil(() => !worker.IsRunning && worker.LastError != null, 1500));
        Assert.Contains("模拟失败", worker.LastError);
        worker.Stop();
        btn.X2Pressed = false;

        sim.FailAfterCallCount = null;
        sim.ReturnValue = true;
        sim.Clear();

        worker.Start(btn, sim);
        Assert.Null(worker.LastError);
        btn.X2Pressed = true;
        Assert.True(SpinWait.SpinUntil(() => sim.Count >= 8, 3000), "Restarted double-click worker should emit a full sequence");
        worker.Stop();
        btn.X2Pressed = false;

        Assert.False(worker.IsRunning);
    }

    [Fact]
    public void MacroCoordinator_WorkerError_Should_StopAll_And_AllowRestart()
    {
        var sim = new FakeInputSimulator();
        var btn = new FakeButtonStateProvider();
        var coord = new MacroCoordinator(sim, btn);
        var errors = new ConcurrentQueue<string>();

        coord.StartAll();
        coord.OnWorkerError += msg => errors.Enqueue(msg);
        Assert.True(coord.AnyRunning);

        btn.X1Pressed = true;
        sim.ReturnValue = false;

        Assert.True(SpinWait.SpinUntil(() => !coord.AnyRunning, 2000), "Worker error should stop both workers");
        Assert.True(SpinWait.SpinUntil(() => !errors.IsEmpty, 1000), "OnWorkerError should fire even when subscribed after StartAll");
        Assert.Contains("输入模拟失败", errors.ToArray()[0]);

        sim.ReturnValue = true;
        sim.Clear();
        btn.X2Pressed = true;
        Thread.Sleep(150);
        Assert.Equal(0, sim.Count);

        coord.StartAll();
        Assert.True(SpinWait.SpinUntil(() => sim.Count > 0, 2500), "Coordinator should restart after worker error");
        Assert.True(coord.AnyRunning);
        coord.StopAll();
        Assert.False(coord.AnyRunning);
    }

    [Fact]
    public void MacroCoordinator_UnsubscribedErrorHandler_Should_NotBeCalled()
    {
        var sim = new FakeInputSimulator { ReturnValue = false };
        var btn = new FakeButtonStateProvider { X1Pressed = true };
        var coord = new MacroCoordinator(sim, btn);

        int unsubscribedCalls = 0;
        Action<string> removed = _ => Interlocked.Increment(ref unsubscribedCalls);
        coord.OnWorkerError += removed;
        coord.OnWorkerError -= removed;

        int observed = 0;
        coord.OnWorkerError += _ => Interlocked.Increment(ref observed);

        coord.StartAll();
        Assert.True(SpinWait.SpinUntil(() => !coord.AnyRunning, 2000));
        Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref observed) > 0, 1000));
        Thread.Sleep(50);
        Assert.Equal(0, Volatile.Read(ref unsubscribedCalls));
        coord.StopAll();
    }

    [Fact]
    public void MainWindowViewModel_OnWorkerError_Should_UpdateState_And_AllowRetry()
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            var sim = new FakeInputSimulator { ReturnValue = false };
            var btn = new FakeButtonStateProvider { X1Pressed = true };
            var vm = new MainWindowViewModel(sim, btn);

            vm.Toggle();
            Assert.True(SpinWait.SpinUntil(
                () => !vm.IsRunning && vm.ErrorMessage.Contains("输入模拟失败"),
                2000));
            Assert.True(vm.ShowError);

            sim.ReturnValue = true;
            sim.Clear();
            vm.Toggle();
            Assert.True(SpinWait.SpinUntil(() => sim.Count > 0, 1500), "Retry after worker error should produce input");
            Assert.True(vm.IsRunning);

            vm.Toggle();
            Assert.False(vm.IsRunning);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    [Fact]
    public void MainWindowViewModel_Shutdown_Should_StopWorkers()
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            var sim = new FakeInputSimulator();
            var btn = new FakeButtonStateProvider { X1Pressed = true };
            var vm = new MainWindowViewModel(sim, btn);

            vm.Toggle();
            Assert.True(SpinWait.SpinUntil(() => sim.Count > 0, 1500));

            vm.Shutdown();
            var count = sim.Count;
            Thread.Sleep(150);
            Assert.Equal(count, sim.Count);
            Assert.False(vm.IsRunning);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    [Fact]
    public void RotationWorker_UnhandledException_Should_BeReported_NotCrash()
    {
        var worker = new RotationWorker();
        var sim = new FakeInputSimulator();
        int reported = 0;
        worker.OnError += _ => Interlocked.Increment(ref reported);

        worker.Start(new ThrowingButtonStateProvider(), sim);

        Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref reported) > 0, 1000));
        Assert.True(SpinWait.SpinUntil(() => !worker.IsRunning, 1000));
        Assert.NotNull(worker.LastError);
        Assert.Contains("宏运行异常", worker.LastError);
        worker.Stop();
    }

    [Fact]
    public void RotationWorker_Error_Should_ReportOutsideInputLock()
    {
        var worker = new RotationWorker();
        var btn = new FakeButtonStateProvider { X1Pressed = true };
        var sim = new FakeInputSimulator { ReturnValue = false };
        var signaled = new ManualResetEventSlim(false);
        bool? lockHeldInCallback = null;

        worker.OnError += _ =>
        {
            lockHeldInCallback = Monitor.IsEntered(InputLock.SyncRoot);
            signaled.Set();
        };

        worker.Start(btn, sim);
        Assert.True(signaled.Wait(2000));
        Assert.False(lockHeldInCallback);
        worker.Stop();
    }

    [Fact]
    public void DoubleClickWorker_Error_Should_ReportOutsideInputLock()
    {
        var worker = new DoubleClickWorker();
        var btn = new FakeButtonStateProvider { X2Pressed = true };
        var sim = new FakeInputSimulator { ReturnValue = false };
        var signaled = new ManualResetEventSlim(false);
        bool? lockHeldInCallback = null;

        worker.OnError += _ =>
        {
            lockHeldInCallback = Monitor.IsEntered(InputLock.SyncRoot);
            signaled.Set();
        };

        worker.Start(btn, sim);
        Assert.True(signaled.Wait(2000));
        Assert.False(lockHeldInCallback);
        worker.Stop();
    }

    [Fact]
    public void DoubleClickWorker_StopMidSequence_Should_ReturnQuickly_And_ReleaseButtons()
    {
        var worker = new DoubleClickWorker();
        var btn = new FakeButtonStateProvider { X2Pressed = true };
        var sim = new FakeInputSimulator();

        worker.Start(btn, sim);
        Assert.True(SpinWait.SpinUntil(() => sim.Count >= 1, 1000));

        var sw = Stopwatch.StartNew();
        worker.Stop();
        sw.Stop();
        btn.X2Pressed = false;

        Assert.True(sw.ElapsedMilliseconds < 500, $"Stop took {sw.ElapsedMilliseconds}ms");
        var snapshot = sim.CallLog;
        Assert.Equal("LeftButtonUp", snapshot[snapshot.Count - 1]);

        var count = sim.Count;
        Thread.Sleep(150);
        Assert.Equal(count, sim.Count);
    }

    [Fact]
    public void DoubleClickWorker_Should_RepeatWhileHeld()
    {
        var worker = new DoubleClickWorker();
        var btn = new FakeButtonStateProvider { X2Pressed = true };
        var sim = new FakeInputSimulator();

        worker.Start(btn, sim);
        Assert.True(SpinWait.SpinUntil(() => sim.Count >= 16, 4000));
        worker.Stop();
        btn.X2Pressed = false;

        var cycle = new[] { "LeftButtonDown", "RightButtonDown", "RightButtonUp", "LeftButtonUp" };
        var expected = Enumerable.Range(0, 4).SelectMany(_ => cycle).ToArray();
        Assert.Equal(expected, sim.CallLog.Take(16).ToArray());
    }

    [Fact]
    public void RotationWorker_Press_Should_CompleteOneSweep()
    {
        var worker = new RotationWorker();
        var sim = new FakeInputSimulator();

        worker.Start(new OneShotX1Provider(), sim);
        Assert.True(SpinWait.SpinUntil(() => sim.Count >= 20, 2000));
        worker.Stop();

        var snapshot = sim.CallLog;
        Assert.Equal(20, snapshot.Count);
        Assert.All(snapshot, c => Assert.Equal("MoveMouseBy(96,0)", c));
    }
}

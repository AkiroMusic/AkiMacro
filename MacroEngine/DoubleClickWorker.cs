using AkiMacro.Input;

namespace AkiMacro.MacroEngine;

public class DoubleClickWorker : MacroWorkerBase
{
    private const int PollIntervalMs = 50;

    private const int LeftHoldMs = 200;
    private const int RightClickDelayMs = 140;
    private const int LeftUpDelayMs = 130;

    [Flags]
    private enum ButtonState
    {
        None = 0,
        Cycle1LeftDown = 1,
        Cycle1RightDown = 2,
        Cycle1RightUp = 4,
        Cycle1LeftUp = 8,
        Cycle2LeftDown = 16,
        Cycle2RightDown = 32,
        Cycle2RightUp = 64,
        Cycle2LeftUp = 128
    }

    protected override void Run(IButtonStateProvider buttonState, IInputSimulator inputSim, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (buttonState.IsXButton2Pressed())
            {
                bool ok;
                string? error;
                lock (InputLock.SyncRoot)
                {
                    ok = ExecuteDoubleClickSequence(inputSim, token, out error);
                }
                if (!ok)
                {
                    if (error != null) ReportError(error);
                    return;
                }
            }
            if (token.WaitHandle.WaitOne(PollIntervalMs)) break;
        }
    }

    private bool ExecuteDoubleClickSequence(IInputSimulator inputSim, CancellationToken token, out string? error)
    {
        error = null;
        if (token.IsCancellationRequested) return false;

        var state = ButtonState.None;

        // Cycle 1
        if (!inputSim.LeftButtonDown()) return Fail("LeftButtonDown", state, inputSim, out error);
        state |= ButtonState.Cycle1LeftDown;
        if (WaitOrCancel(token, LeftHoldMs, state, inputSim)) return false;
        if (!inputSim.RightButtonDown()) return Fail("RightButtonDown", state, inputSim, out error);
        state |= ButtonState.Cycle1RightDown;
        if (!inputSim.RightButtonUp()) return Fail("RightButtonUp", state, inputSim, out error);
        state |= ButtonState.Cycle1RightUp;
        if (WaitOrCancel(token, RightClickDelayMs, state, inputSim)) return false;
        if (!inputSim.LeftButtonUp()) return Fail("LeftButtonUp", state, inputSim, out error);
        state |= ButtonState.Cycle1LeftUp;
        if (WaitOrCancel(token, LeftUpDelayMs, state, inputSim)) return false;

        // Cycle 2
        if (!inputSim.LeftButtonDown()) return Fail("LeftButtonDown", state, inputSim, out error);
        state |= ButtonState.Cycle2LeftDown;
        if (WaitOrCancel(token, LeftHoldMs, state, inputSim)) return false;
        if (!inputSim.RightButtonDown()) return Fail("RightButtonDown", state, inputSim, out error);
        state |= ButtonState.Cycle2RightDown;
        if (!inputSim.RightButtonUp()) return Fail("RightButtonUp", state, inputSim, out error);
        state |= ButtonState.Cycle2RightUp;
        if (WaitOrCancel(token, RightClickDelayMs, state, inputSim)) return false;
        if (!inputSim.LeftButtonUp()) return Fail("LeftButtonUp", state, inputSim, out error);
        state |= ButtonState.Cycle2LeftUp;
        if (WaitOrCancel(token, LeftUpDelayMs, state, inputSim)) return false;

        return true;
    }

    private static bool WaitOrCancel(CancellationToken token, int milliseconds, ButtonState state, IInputSimulator inputSim)
    {
        if (!token.WaitHandle.WaitOne(milliseconds)) return false;
        CleanupButtons(state, inputSim);
        return true;
    }

    private static bool CleanupButtons(ButtonState state, IInputSimulator inputSim)
    {
        bool released = true;
        if (state.HasFlag(ButtonState.Cycle2RightDown) && !state.HasFlag(ButtonState.Cycle2RightUp))
            released &= inputSim.RightButtonUp();
        if (state.HasFlag(ButtonState.Cycle2LeftDown) && !state.HasFlag(ButtonState.Cycle2LeftUp))
            released &= inputSim.LeftButtonUp();
        if (state.HasFlag(ButtonState.Cycle1RightDown) && !state.HasFlag(ButtonState.Cycle1RightUp))
            released &= inputSim.RightButtonUp();
        if (state.HasFlag(ButtonState.Cycle1LeftDown) && !state.HasFlag(ButtonState.Cycle1LeftUp))
            released &= inputSim.LeftButtonUp();
        return released;
    }

    private bool Fail(string action, ButtonState state, IInputSimulator inputSim, out string? error)
    {
        bool released = CleanupButtons(state, inputSim);
        error = $"双键宏：{action} 模拟失败，请检查是否以管理员权限运行";
        if (!released)
            error += "；按键释放失败，请手动检查鼠标按键状态";
        return false;
    }
}

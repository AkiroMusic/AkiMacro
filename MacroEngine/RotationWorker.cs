using AkiMacro.Input;

namespace AkiMacro.MacroEngine;

public class RotationWorker : MacroWorkerBase
{
    private const int PollIntervalMs = 20;
    private const int ScreenWidth = 1920;
    private const int SubSteps = 20;
    private const int PixelsPerSubStep = ScreenWidth / SubSteps;
    private const int SubStepDelayMs = PollIntervalMs / SubSteps;

    protected override void Run(IButtonStateProvider buttonState, IInputSimulator inputSim, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (buttonState.IsXButton1Pressed() &&
                Monitor.TryEnter(InputLock.SyncRoot, TimeSpan.FromMilliseconds(10)))
            {
                bool failed = false;
                try
                {
                    for (int i = 0; i < SubSteps; i++)
                    {
                        if (token.IsCancellationRequested) return;
                        if (!inputSim.MoveMouseBy(PixelsPerSubStep, 0))
                        {
                            failed = true;
                            break;
                        }
                        Thread.Sleep(SubStepDelayMs);
                    }
                }
                finally
                {
                    Monitor.Exit(InputLock.SyncRoot);
                }

                if (failed)
                {
                    ReportError("旋转宏：输入模拟失败，请检查是否以管理员权限运行");
                    return;
                }
            }
            if (token.WaitHandle.WaitOne(PollIntervalMs)) break;
        }
    }
}

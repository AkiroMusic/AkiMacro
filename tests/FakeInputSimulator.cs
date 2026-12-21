using System.Collections.Generic;
using AkiMacro.Input;

namespace AkiMacro.Tests;

public class FakeInputSimulator : IInputSimulator
{
    private readonly List<string> _log = new();
    private readonly object _sync = new();

    public IReadOnlyList<string> CallLog
    {
        get
        {
            lock (_sync)
                return _log.ToArray();
        }
    }

    public int Count
    {
        get
        {
            lock (_sync)
                return _log.Count;
        }
    }

    public bool ReturnValue { get; set; } = true;
    public int? FailAfterCallCount { get; set; }
    private int _callCount;

    private bool TrackAndReturn(string call)
    {
        lock (_sync)
        {
            _log.Add(call);
            _callCount++;
            if (FailAfterCallCount.HasValue && _callCount > FailAfterCallCount.Value)
                return false;
            return ReturnValue;
        }
    }

    public bool MoveMouseBy(int deltaX, int deltaY)
    {
        return TrackAndReturn($"MoveMouseBy({deltaX},{deltaY})");
    }

    public bool RightClick()
    {
        return TrackAndReturn("RightClick");
    }

    public bool LeftButtonDown()
    {
        return TrackAndReturn("LeftButtonDown");
    }

    public bool LeftButtonUp()
    {
        return TrackAndReturn("LeftButtonUp");
    }

    public bool RightButtonDown()
    {
        return TrackAndReturn("RightButtonDown");
    }

    public bool RightButtonUp()
    {
        return TrackAndReturn("RightButtonUp");
    }

    public void Clear()
    {
        lock (_sync)
        {
            _log.Clear();
            _callCount = 0;
        }
    }
}

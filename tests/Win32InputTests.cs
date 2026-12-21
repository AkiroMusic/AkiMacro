using System.Runtime.InteropServices;
using AkiMacro.Input;
using AkiMacro.Interop;
using Xunit;

namespace AkiMacro.Tests;

public class Win32InputTests
{
    [Fact]
    public void InputStruct_Layout_ShouldBeSequential()
    {
        var input = new INPUT
        {
            type = InputType.Mouse,
            union = new MouseKeyboardHardwareUnion
            {
                mi = new MOUSEINPUT { dx = 100, dy = 200, dwFlags = (uint)MouseEventFlags.MOUSEEVENTF_MOVE }
            }
        };
        Assert.Equal(InputType.Mouse, input.type);
        Assert.Equal(100, input.union.mi.dx);
        Assert.Equal(200, input.union.mi.dy);
    }

    [Fact]
    public void InputStruct_Layout_ShouldMatchWin32X64()
    {
        if (IntPtr.Size != 8) return;

        Assert.Equal(40, Marshal.SizeOf<INPUT>());
        Assert.Equal(0, (int)Marshal.OffsetOf<INPUT>("type"));
        Assert.Equal(8, (int)Marshal.OffsetOf<INPUT>("union"));

        Assert.Equal(32, Marshal.SizeOf<MOUSEINPUT>());
        Assert.Equal(0, (int)Marshal.OffsetOf<MOUSEINPUT>("dx"));
        Assert.Equal(4, (int)Marshal.OffsetOf<MOUSEINPUT>("dy"));
        Assert.Equal(8, (int)Marshal.OffsetOf<MOUSEINPUT>("mouseData"));
        Assert.Equal(12, (int)Marshal.OffsetOf<MOUSEINPUT>("dwFlags"));
        Assert.Equal(16, (int)Marshal.OffsetOf<MOUSEINPUT>("time"));
        Assert.Equal(24, (int)Marshal.OffsetOf<MOUSEINPUT>("dwExtraInfo"));

        Assert.Equal(24, Marshal.SizeOf<KEYBDINPUT>());
        Assert.Equal(0, (int)Marshal.OffsetOf<KEYBDINPUT>("wVk"));
        Assert.Equal(2, (int)Marshal.OffsetOf<KEYBDINPUT>("wScan"));
        Assert.Equal(4, (int)Marshal.OffsetOf<KEYBDINPUT>("dwFlags"));
        Assert.Equal(8, (int)Marshal.OffsetOf<KEYBDINPUT>("time"));
        Assert.Equal(16, (int)Marshal.OffsetOf<KEYBDINPUT>("dwExtraInfo"));
    }

    [Fact]
    public void FakeInputSimulator_Should_TrackCalls()
    {
        var fake = new FakeInputSimulator();
        Assert.True(fake.MoveMouseBy(50, 0));
        Assert.True(fake.RightClick());
        Assert.Contains(fake.CallLog, c => c.Contains("MoveMouseBy(50,0)"));
        Assert.Contains(fake.CallLog, c => c.Contains("RightClick"));
    }

    [Fact]
    public void FakeButtonStateProvider_Should_ReturnConfiguredValues()
    {
        var fake = new FakeButtonStateProvider();
        fake.X1Pressed = true;
        fake.X2Pressed = false;
        Assert.True(fake.IsXButton1Pressed());
        Assert.False(fake.IsXButton2Pressed());
    }

    [Fact]
    public void Win32ButtonStateProvider_ShouldNotCrash_WhenPolled()
    {
        var provider = new Win32ButtonStateProvider();
        Assert.IsType<bool>(provider.IsXButton1Pressed());
        Assert.IsType<bool>(provider.IsXButton2Pressed());
    }
}

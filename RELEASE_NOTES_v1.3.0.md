# AkiMacro v1.3.0

A stability and reliability release. No new features are added; macro behavior and timing semantics are unchanged, while worker lifecycle, error handling, tests, and documentation have been fixed to match actual behavior.

Macro 行为与计时语义不变；本次发布聚焦 Worker 生命周期、错误处理、测试与文档的真实性修正。

---

## Features

| Side Button | Function | Description |
|------|------|------|
| **X1** | Auto Rotation | While held, each sweep moves the mouse 1920px to the right (20 micro-steps of 96px, about 300ms at Windows' default timer resolution); polls every 20ms until released |
| **X2** | Two-Button Macro | While held, repeats a round of two cycles: left button down → ~200ms → right button down/up → ~140ms → left button up → ~130ms (~0.9s per round) |

Also included:

- Automatic UAC elevation at startup
- Global input lock (`InputLock.SyncRoot`) so only one worker simulates input at a time
- MVVM structure with input abstractions (`IInputSimulator` / `IButtonStateProvider`) and xUnit tests
- Borderless WPF main window with About and read-only Settings windows

### English summary

- **X1** (side button 1): auto rotation. While held, each sweep moves the cursor 1920px right in 20 steps of 96px (about 300ms per sweep at Windows' default timer resolution), polling every 20ms until the button is released.
- **X2** (side button 2): two-button macro. While held, repeats a round of two cycles: left button down → ~200ms → right button down/up → ~140ms → left button up → ~130ms (~0.9s per round).

### 中文说明

- **X1**（侧键 1）：自动旋转。按住时每次扫动向鼠标向右移动 1920px（20 个 96px 微步，Windows 默认计时精度下约 300ms）；每 20ms 轮询一次直至松开。
- **X2**（侧键 2）：双键宏。按住 X2 时持续循环执行（每轮 2 个循环，每轮约 0.9 秒）：左键按下 → 约 200ms → 右键按下/松开 → 约 140ms → 左键松开 → 约 130ms。

---

## Fixes and Improvements in v1.3.0

### Macro worker lifecycle and recovery

- Workers can be restarted after `Stop()`; a fresh `CancellationTokenSource` is created on every `Start()`, and the token is passed into `Run`.
- `Stop()` no longer leaves a disposed token source behind. It cancels the token, joins the thread (2s timeout), and only clears the thread/CTS after a successful join.
- `Start()` clears `LastError`, refuses to start while an old thread is still alive, and rolls back state if thread creation fails.
- Unhandled exceptions inside a worker's `Run` are caught and reported as `宏运行异常：...` instead of terminating the process.

### Error handling and coordinator state

- A worker error now stops **all** workers through the coordinator, and the coordinator can be started again after an error.
- Error callbacks are no longer raised while the global input lock is held (rotation and two-button workers report after releasing `InputLock.SyncRoot`).
- `MacroCoordinator` fixes: constructor always subscribes to worker errors; error handling uses a generation snapshot on the thread pool, checks inside `_gate`, stops both workers, and raises `OnWorkerError` outside the lock; `StartAll()` rolls back on failure.
- `MainWindowViewModel`: captures the UI `SynchronizationContext` and marshals worker errors through `Post`; `Toggle()` derives `IsRunning` from the coordinator; `Shutdown()` always stops the coordinator and unsubscribes.

### Two-button macro and input

- `DoubleClickWorker` uses a cancelable wait during the sequence: `Stop` interrupts a sequence quickly, releases any buttons already pressed, and does not report a cancel as an error.
- Button cleanup now checks the return value of `RightButtonUp` / `LeftButtonUp`; if releasing fails, the error message appends `；按键释放失败，请手动检查鼠标按键状态`.
- `Win32InputSimulator.RightClick()` now returns success only when **both** right-button events were inserted (`result == inputs.Length`).

### Tests

- 12 new regression tests covering stop/restart, coordinator error recovery and retry, unsubscribed error handlers, view-model error/retry/shutdown, unhandled worker exceptions, error callbacks outside the input lock, cancel-mid-sequence cleanup, repeated two-button rounds, and a full 20-step rotation sweep.
- xUnit parallelization is disabled at assembly level for deterministic tests.
- `FakeInputSimulator` is now thread-safe and exposes consistent `Count` / `CallLog` snapshots.
- x64 `INPUT` / `MOUSEINPUT` / `KEYBDINPUT` layout assertions were added to `Win32InputTests`.

### Documentation and UI text

- Version updated to 1.3.0 in README, About window, and assembly metadata (`<Version>1.3.0</Version>`, FileVersion `1.3.0.0`).
- README and landing page feature descriptions now match actual macro behavior (20 × 96px sweep, ~300ms, 20ms polling until release; repeated two-cycle rounds of ~0.9s while X2 is held).
- Main window labels cleaned up: “自动旋转” and “双键宏” (previously game-flavored wording).
- Settings window labels clarified to “旋转位移” / “旋转位移基准 1920px”.
- Added `release/` to `.gitignore` so publish outputs are not committed.

> **Note:** This release does not change macro behavior or timing semantics; documentation was corrected to match actual behavior.
>
> **说明：** 本次不改变宏的行为与计时语义，仅修正文档使其与实际行为一致。

---

## System Requirements

- Windows 10/11 (64-bit)
- [.NET 10.0 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) — the release executable is published self-contained (`win-x64`), so no separate runtime install is required for the self-contained build
- Administrator privileges (the program automatically requests UAC elevation at startup)

系统要求：

- Windows 10/11（64 位）
- [.NET 10.0 运行时](https://dotnet.microsoft.com/download/dotnet/10.0)（发布包为 `win-x64` 自包含单文件，自包含版本无需单独安装运行时）
- 管理员权限（程序启动时自动请求 UAC 提权）

---

## Installation

1. Download `AkiMacro.exe` (and `AkiMacro.exe.sha256`) from the v1.3.0 release assets.
2. Place the file in any folder and run `AkiMacro.exe`. Accept the UAC elevation prompt if shown.
3. Hold side button **X1** to rotate the mouse; hold side button **X2** to run the two-button macro.

安装步骤：

1. 从 v1.3.0 发布附件下载 `AkiMacro.exe`（以及校验文件 `AkiMacro.exe.sha256`）。
2. 将文件放到任意目录并运行 `AkiMacro.exe`，按提示允许 UAC 提权。
3. 按住侧键 **X1** 执行自动旋转；按住侧键 **X2** 执行双键宏。

---

## SHA-256 Verification

The release includes `AkiMacro.exe.sha256` containing the lowercase SHA-256 hash followed by two spaces and the file name (`<hash>  AkiMacro.exe`).

PowerShell:

```powershell
$expected = (Get-Content .\AkiMacro.exe.sha256).Trim().Split(' ')[0]
$actual   = (Get-FileHash -Algorithm SHA256 -LiteralPath .\AkiMacro.exe).Hash.ToLower()
$actual -eq $expected   # True if the download is intact
```

Command Prompt:

```cmd
certutil -hashfile AkiMacro.exe SHA256
```

Compare the printed hash (case-insensitive) with the first field of `AkiMacro.exe.sha256`.

校验说明：`AkiMacro.exe.sha256` 第一段为小写 SHA-256 哈希，后接两个空格与文件名 `AkiMacro.exe`。可用上方 PowerShell 或 `certutil -hashfile AkiMacro.exe SHA256` 对比哈希（不区分大小写）。

---

## Build from Source

```bash
dotnet restore
dotnet build -c Release
dotnet test
dotnet publish AkiMacro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

---

**Author: AkiMacro** | MIT License

# AkiMacro — Windows Macro Automation Tool

[![Website](https://img.shields.io/badge/site-akiromusic.github.io-6D82FF)](https://akiromusic.github.io/AkiMacro/)
General-purpose mouse macro tool | Author: AkiMacro | Version 1.3.0

## Features

| Side Button | Function | Description |
|------|------|------|
| **X1** | Auto Rotation | While held, each sweep moves the mouse 1920px to the right (20 micro-steps of 96px, about 300ms at Windows' default timer resolution); polls every 20ms until released |
| **X2** | Two-Button Macro | While held, repeats a round of two cycles: left button down → ~200ms → right button down/up → ~140ms → left button up → ~130ms (~0.9s per round) |

## System Requirements

- Windows 10/11 (64-bit)
- [.NET 10.0 runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- Administrator privileges (the program automatically requests UAC elevation)

## Download

Download the latest version from [Releases](https://github.com/AkiroMusic/AkiMacro/releases/latest)

## Build from Source

```bash
dotnet restore
dotnet build -c Release
dotnet test
dotnet publish AkiMacro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

You can also run `run.bat` directly to build and launch quickly.

## Project Structure

```
AkiMacro.sln
├── AkiMacro.csproj          # WPF project configuration
├── App.xaml / App.xaml.cs       # Application entry point + automatic UAC elevation
├── MainWindow.xaml / .cs        # Main window (borderless, custom title bar)
├── AboutWindow.xaml / .cs       # About window
├── SettingsWindow.xaml / .cs    # Settings window (read-only display)
├── app.manifest                 # Administrator privilege manifest
├── DESIGN.md                    # UI design specification
├── LICENSE                      # MIT License
├── ViewModels/
│   └── MainWindowViewModel.cs   # MVVM ViewModel
├── Interop/                     # Win32 P/Invoke
│   ├── Win32Input.cs            # SendInput / GetAsyncKeyState
│   ├── Win32Structs.cs          # INPUT / MOUSEINPUT structs
│   └── Win32Dwm.cs              # DWM backdrop / dark-mode attributes
├── Input/                       # Input abstraction layer
│   ├── IInputSimulator.cs       # Simulation interface
│   ├── IButtonStateProvider.cs  # Button state interface
│   ├── Win32InputSimulator.cs   # Win32 implementation
│   └── Win32ButtonStateProvider.cs
├── MacroEngine/                 # Macro engine
│   ├── MacroWorkerBase.cs       # Worker base class
│   ├── RotationWorker.cs        # Auto rotation macro
│   ├── DoubleClickWorker.cs     # Two-button macro
│   ├── MacroCoordinator.cs      # Coordinator
│   └── InputLock.cs             # Global input lock
├── Styles/Theme.xaml            # Dark theme resources
├── docs/                        # GitHub Pages landing site
├── tests/                       # xUnit tests
├── app.ico                      # Application icon
├── logo.png                     # UI icon
└── run.bat                      # One-click build and launch
```

## Technical Architecture

| Module | Description |
|------|------|
| **Interop** | Wraps the Win32 API |
| **Input** | Input abstraction layer for easy unit testing |
| **MacroEngine** | Macro execution engine; manages Worker thread lifecycles |
| **ViewModels** | MVVM pattern, keeping UI and business logic separate |

**Design highlights:**
- **Automatic elevation**: Checks for administrator privileges at startup and triggers UAC when not running as administrator
- **Thread safety**: The `InputLock.SyncRoot` global lock ensures only one Worker simulates input at a time
- **Error handling**: Automatically stops and reports an error when `SendInput` fails
- **Interface abstraction**: `IInputSimulator` / `IButtonStateProvider` support dependency injection and testing

## Disclaimer

This tool is for learning and entertainment purposes only. Do not use it for any behavior that violates game rules, laws, or regulations.

---

**Author: AkiMacro**

---

# AkiMacro

通用鼠标宏工具 | 作者：AkiMacro | 版本 1.3.0

## 功能

| 侧键 | 功能 | 说明 |
|------|------|------|
| **X1** | 自动旋转 | 按住时每次扫动向鼠标向右移动 1920px（20 个 96px 微步，Windows 默认计时精度下约 300ms）；每 20ms 轮询一次直至松开 |
| **X2** | 双键宏 | 按住 X2 时持续循环执行（每轮 2 个循环，每轮约 0.9 秒）：左键按下 → 约 200ms → 右键按下/松开 → 约 140ms → 左键松开 → 约 130ms |

## 系统要求

- Windows 10/11（64 位）
- [.NET 10.0 运行时](https://dotnet.microsoft.com/download/dotnet/10.0)
- 管理员权限（程序会自动请求 UAC 提权）

## 下载

从 [Releases](https://github.com/AkiroMusic/AkiMacro/releases/latest) 下载最新版本

## 从源码构建

```bash
dotnet restore
dotnet build -c Release
dotnet test
dotnet publish AkiMacro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

也可直接运行 `run.bat` 快速构建并启动。

## 项目结构

```
AkiMacro.sln
├── AkiMacro.csproj          # WPF 项目配置
├── App.xaml / App.xaml.cs       # 应用入口 + UAC 自动提权
├── MainWindow.xaml / .cs        # 主界面（无边框、自定义标题栏）
├── AboutWindow.xaml / .cs       # 关于窗口
├── SettingsWindow.xaml / .cs    # 设置窗口（只读展示）
├── app.manifest                 # 管理员权限清单
├── DESIGN.md                    # UI 设计规范
├── LICENSE                      # MIT 许可证
├── ViewModels/
│   └── MainWindowViewModel.cs   # MVVM ViewModel
├── Interop/                     # Win32 P/Invoke
│   ├── Win32Input.cs            # SendInput / GetAsyncKeyState
│   ├── Win32Structs.cs          # INPUT / MOUSEINPUT 结构体
│   └── Win32Dwm.cs              # DWM 背景材质 / 深色模式属性
├── Input/                       # 输入抽象层
│   ├── IInputSimulator.cs       # 模拟接口
│   ├── IButtonStateProvider.cs  # 按键状态接口
│   ├── Win32InputSimulator.cs   # Win32 实现
│   └── Win32ButtonStateProvider.cs
├── MacroEngine/                 # 宏引擎
│   ├── MacroWorkerBase.cs       # Worker 基类
│   ├── RotationWorker.cs        # 自动旋转宏
│   ├── DoubleClickWorker.cs     # 双键宏
│   ├── MacroCoordinator.cs      # 协调器
│   └── InputLock.cs             # 全局输入锁
├── Styles/Theme.xaml            # 深色主题资源
├── docs/                        # GitHub Pages 落地页
├── tests/                       # xUnit 测试
├── app.ico                      # 应用图标
├── logo.png                     # UI 图标
└── run.bat                      # 一键构建启动
```

## 技术架构

| 模块 | 说明 |
|------|------|
| **Interop** | 封装 Win32 API |
| **Input** | 输入抽象层，便于单元测试 |
| **MacroEngine** | 宏执行引擎，管理 Worker 线程生命周期 |
| **ViewModels** | MVVM 模式，UI 与业务逻辑分离 |

**设计要点：**
- **自动提权**：启动时检测管理员权限，非管理员触发 UAC
- **线程安全**：`InputLock.SyncRoot` 全局锁确保同一时间只有一个 Worker 模拟输入
- **错误处理**：`SendInput` 失败时自动停止并上报错误
- **接口抽象**：`IInputSimulator` / `IButtonStateProvider` 支持依赖注入和测试

## 免责声明

本工具仅供学习和娱乐使用，请勿用于任何违反游戏规则或法律法规的行为。

---

**作者：AkiMacro**

# Paste_AL

> **[中文](README.zh-CN.md)** · [English](README.md)

**键盘优先的剪贴板管理器和文本片段启动器，专为 Windows 打造。**

在任何应用中按下 **Alt+V**，光标附近会弹出一个浮动面板。按数字 (1–9) 或字母 (a–z) 即可将对应的条目粘贴到之前聚焦的窗口中。

![Paste_AL 图标](Paste_AL/app.ico)

---

## 功能特性

- **Alt+V 全局热键** — 在任何程序中调出粘贴面板
- **一键粘贴** — 按 1–9 或 a–z 直接粘贴对应条目
- **系统托盘集成** — 默认隐藏，需要时从托盘图标快速访问
- **增删改条目** — 简单的对话框管理你的文本片段
- **自定义强调色** — 从内置预设中选择，或使用任意 Hex 颜色
- **开机自启** — 可选开机自启动（通过 Windows 启动文件夹快捷方式）
- **亚克力背景** — 通过 DWM API 实现现代半透明界面
- **持久化存储** — 所有条目和设置以 JSON 格式保存在 `%LOCALAPPDATA%\Paste_AL\`
- **零外部依赖** — 纯 .NET 9，无需任何 NuGet 包

---

## 快速开始

### 环境要求

- **Windows 10 或更高版本**（64 位）
- [.NET 9 运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)

### 安装

从 [Releases](https://github.com/Archibald-Lewis/Paste_AL/releases) 页面下载最新的 MSI 安装包，或从源码构建（见下方）。

### 使用

1. 启动 **Paste_AL**。它会在系统托盘中运行，不会弹出任何窗口。
2. 在任何应用中按下 **Alt+V**，光标附近会打开一个浮动面板。
3. 按下条目旁边显示的数字或字母，即可将该文本粘贴到之前使用的应用中。
4. 右键点击托盘图标可以打开**设置**或**退出**。

---

## 从源码构建

```powershell
# 克隆仓库
git clone https://github.com/Archibald-Lewis/Paste_AL.git
cd Paste_AL

# 构建主程序
dotnet build Paste_AL/Paste_AL.csproj -c Release

# （可选）构建 MSI 安装包
dotnet build Setup/Setup.csproj -c Release
```

编译后的二进制文件位于 `Paste_AL/bin/x64/Release/net9.0-windows/Paste_AL.exe`。

### 项目结构

```
Paste_AL/                  主 WPF 应用程序
├── App.xaml / .cs         应用入口点
├── MainWindow.xaml / .cs  浮动面板（Alt+V 时显示）
├── Models/
│   ├── AppSettings.cs     强调色、开机自启等设置
│   └── ClipboardEntry.cs  文本片段条目模型
├── Services/
│   ├── ClipboardService.cs   设置剪贴板文本 + 模拟粘贴 (Ctrl+V)
│   ├── HotkeyService.cs      低级键盘钩子 (WH_KEYBOARD_LL)
│   ├── StorageService.cs     JSON 持久化
│   └── TrayService.cs        通知区图标 + 右键菜单
├── Helpers/
│   └── NativeMethods.cs      P/Invoke 声明
├── Dialogs/
│   └── EntryDialog.xaml / .cs  新建/编辑条目对话框
└── Views/
    └── SettingsWindow.xaml / .cs  设置窗口
Setup/                      WiX 安装器项目
├── Setup.csproj
└── Program.cs
publish/                    已发布的 MSI 安装包
├── Package.wxs
└── Paste_AL.msi
```

---

## 技术栈

| 组件 | 技术 |
|---|---|
| 语言 | C# 12 (.NET 9) |
| UI 框架 | WPF + WinForms 互操作 (NotifyIcon) |
| 持久化 | System.Text.Json（文件存储） |
| 热键 | Win32 低级键盘钩子 (`WH_KEYBOARD_LL`) |
| 安装包 | WiX Toolset v4 (MSI) |
| 外部依赖 | **零 NuGet 包** — 全部使用 .NET 内置库 |

# WinAutoShutdown

Windows 10 / 11 定时关机小工具 —— iOS 风格界面，单文件绿色版，免安装。

![screenshot](docs/screenshot.png)

## 功能

- **单次定时**
  - 快捷卡片：10 分钟 / 20 分钟 / 30 分钟 / 1 小时，点一下立即开始倒计时
  - 指定时刻：点击小时 / 分钟数字就地展开选择，到点关机（时间已过则自动顺延到明天）
- **每日关机**
  - 每天固定时间自动关机，支持到点倒计时（立即 / 30 秒 / 60 秒 / 2 分钟）
  - 注册为 Windows 系统计划任务，**关掉主窗口也照常执行**
- **当前状态**：单次定时、每日关机、下次执行时间一目了然
- 界面无滚动条，一屏完整显示；无浏览器原生下拉框
- 完全使用 Windows 自带组件，不依赖任何第三方运行库

## 下载使用

直接下载 [`AutoShutdown.exe`](AutoShutdown.exe)，双击运行即可。单文件绿色版，可复制到任意文件夹或 U 盘。

> 系统要求：Windows 10 或 Windows 11（自带 .NET Framework 4.x 与 IE11 渲染引擎）。

### 使用提示

- **每日关机**：设定时间 → 点「保存每日设置」。设置后关闭程序，到点仍会自动关机。
- **单次定时**：点快捷卡片，或选好时刻点「开始定时」。想取消点「取消定时」（也可 `Win+R` 输入 `shutdown /a`）。
- 到点关机前会按所选倒计时先弹出系统关机提示。
- 电脑到点需处于**开机运行**状态才会触发（睡眠 / 关机不会）。
- 想查看或手动管理每日任务：`Win+R` 输入 `taskschd.msc`，任务名为 `AutoShutdown`。

## 工作原理

| 功能 | 实现 |
| --- | --- |
| 每日关机 | `schtasks /Create /TN AutoShutdown /TR "shutdown /s /t <倒计时>" /SC DAILY /ST HH:MM` |
| 单次定时 | `shutdown /s /t <秒数>`（结束时间持久化到 `HKCU\Software\AutoShutdownTool`） |
| 取消单次 | `shutdown /a` |
| 取消每日 | `schtasks /Delete /TN AutoShutdown /F` |

界面为内嵌在 exe 中的 HTML（Base64 编码），通过 WinForms `WebBrowser` 控件显示，JavaScript 用 `window.external` 调用 .NET 桥接类。

## 从源码构建

需要 .NET Framework 4.x 自带的 C# 编译器（Windows 10 / 11 默认具备，无需安装任何东西）。

双击 **`一键编译EXE.bat`**，几秒后即生成 `AutoShutdown.exe`（界面与图标均已内嵌）。

构建流程：
1. `build.ps1` 读取 `_src.html`，Base64 编码后替换 `AutoShutdown.cs` 中的 `__HTML_B64__` 占位符，生成 `_generated.cs`
2. 调用 `csc.exe` 编译 `_generated.cs`，用 `/win32icon:app.ico` 嵌入图标

## 项目结构

```
.
├─ AutoShutdown.cs       # C# 主程序（WinForms + WebBrowser + 桥接类）
├─ _src.html             # iOS 风格界面（HTML/CSS/JS，IE11 兼容）
├─ build.ps1             # 内嵌界面生成脚本
├─ 一键编译EXE.bat         # 一键构建脚本
├─ app.ico               # 应用图标（iOS 风格电源符号）
├─ AutoShutdown.exe      # 编译好的成品（单文件绿色版）
└─ docs/
   ├─ screenshot.png     # 界面截图
   └─ icon.png           # 图标预览
```

## License

[MIT](LICENSE)

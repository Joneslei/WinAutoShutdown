# WinAutoShutdown

Windows 10 / 11 定时关机工具，使用 WinForms 和内嵌 HTML 界面。

## 使用

双击 AutoShutdown.exe，按提示允许管理员权限。

- 单次定时支持快捷时长、自定义分钟和指定时刻。
- 每日关机可设置时间和到点后的等待秒数。计划保存在 Windows 任务计划程序中，关闭窗口后仍有效。
- 顶部概览显示最近一次计划和剩余时间。各分页提供对应的取消按钮。
- 请提前保存工作。Windows 的关机倒计时可能强制关闭应用。

每日任务使用当前用户的交互式登录身份，需要该用户保持登录。电脑睡眠或关机时不会按计划执行。

## 构建

需要 Windows 和 .NET Framework 4.x。双击「一键编译EXE.bat」即可生成 AutoShutdown.exe。

build.ps1 将 _src.html 嵌入 AutoShutdown.cs，编译时使用 app.ico。每日任务通过 Windows 任务计划程序 COM 接口管理。

## 许可证

MIT，见 LICENSE。

# WinAutoShutdown

Windows 10 / 11 单文件定时关机工具。通过简洁的计划概览管理单次定时和每日关机。

界面采用接近黄金比例的竖版单屏窗口，默认约 500 × 810 像素。窗口会根据屏幕可用空间等比调整，设置页面无需滚动。较小屏幕使用紧凑布局。

## 下载与运行

[下载 AutoShutdown.exe](https://github.com/Joneslei/WinAutoShutdown/raw/refs/heads/main/AutoShutdown.exe)

双击运行并在 Windows 的 UAC 提示中允许管理员权限。程序无需安装。请在关机前保存正在处理的文件。

## 使用方法

### 单次定时

1. 打开「单次定时」，选择倒计时或指定时间。
2. 倒计时支持快捷时长和自定义分钟。指定时间已过时会安排在明天。
3. 点击「开始定时」。需要取消时，点击「取消单次定时」。

### 每日关机

1. 打开「每日关机」，选择每天的时间。
2. 选择到点后立即关机或等待 30 秒、60 秒、2 分钟。
3. 点击「保存每日设置」。点击「取消每日关机」可删除计划。

时间数字支持直接输入、点击上下箭头或使用键盘方向键调整。

顶部概览显示最近一次计划和剩余时间。每日计划保存在 Windows 任务计划程序中，关闭工具窗口后仍有效。任务使用当前用户的交互式登录身份，执行时该用户需要保持登录。电脑睡眠或关机时不会按计划执行。

## 工作原理

- 单次定时使用 Windows 的 shutdown 命令。Windows 关机倒计时可能强制关闭应用。
- 每日任务通过 Windows 任务计划程序 COM 接口创建和管理，任务名为 AutoShutdown。
- 界面由 WinForms WebBrowser 显示，HTML、CSS 和 JavaScript 内嵌在 EXE 中。

## 排查问题

- 保存失败时，请查看界面显示的 Windows 错误信息，并确认已允许 UAC 授权。
- 可在「任务计划程序」中查看根目录下的 AutoShutdown 任务及其历史记录。
- 如果 Windows 已有待执行的单次关机，可先在工具中取消，或使用 shutdown /a 取消系统关机。

## 从源码构建

需要 Windows 和 .NET Framework 4.x 自带的 C# 编译器。双击「一键编译EXE.bat」生成 AutoShutdown.exe。

- AutoShutdown.cs 提供 WinForms 窗口和 Windows 接口。
- _src.html 包含界面和交互逻辑。
- build.ps1 将界面嵌入生成的 C# 文件。
- app.ico 为应用图标，包含 16 至 256 像素的多种尺寸。
- app.svg 为图标矢量设计稿，build-icon.ps1 可重新生成 ICO。

## 许可证

[MIT](LICENSE)

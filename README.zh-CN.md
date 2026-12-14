# Game Input Hub 游戏输入助手

**我连按五次 Shift 是想冲刺，Windows 却问我要不要开粘滞键。**

还有更熟悉的场面。按着 WASD 走位，输入法却在屏幕上打出了一串字母。

开打前锁定英文，想打中文时按一下 **F8**，聊完再按一下，刚才选好的开关就都恢复了。

**[下载 Windows 64 位单文件版 · 134 KiB](https://github.com/iloveyouopenai-oss/game-input-hub/releases/latest/download/GameInputHub.exe)** &nbsp; · &nbsp; [English](README.md) &nbsp; · &nbsp; [更新说明和校验值](https://github.com/iloveyouopenai-oss/game-input-hub/releases/latest) &nbsp; · &nbsp; [MIT 开源许可](LICENSE)

![游戏输入助手操作演示，先一键全开，单独关闭鼠标连点，再按 F8 暂停和恢复原来的三个开关](docs/demo-zh.gif)

## 四个功能，想用哪个就开哪个

| 遇到的问题 | 打开的开关 | 实际效果 |
| --- | --- | --- |
| 按 WASD，输入法候选框弹出来了 | **锁定英文输入** | 保持美式英语键盘布局，保留其他语言和输入法。 |
| 连按 Shift 弹出粘滞键提示 | **禁用粘滞键提示** | 临时关闭五连按快捷方式，保留 Shift 正常按键功能。 |
| 手滑按到 Win 键弹出开始菜单 | **屏蔽 Windows 键** | 屏蔽左右 Win 键及其常用组合键。 |
| 同一个操作要点几十次左键 | **鼠标侧键连点** | 默认按住任一侧键，每秒约 15 次左键。松手或切换窗口就停。 |

**只想防误触？** 开前三项就行。每次启动时四项都关闭，点“一键全开”也会开启鼠标连点。

## 第一次使用

1. 下载后双击 `GameInputHub.exe`，无需安装或注册。适用于带 .NET Framework 4.8 的 64 位 Windows。
2. 首次启动默认英文，点标题栏的 **中文** 即可切换。界面语言和游戏里的英文锁相互独立。
3. 打开需要的功能，再最小化到系统托盘。开关对所有窗口生效，切回桌面也一样。
4. 按 **F8** 暂停，打完字再按一次恢复之前的组合。“全部关闭”会清空组合。
5. 双击托盘图标回到主界面。正常关闭窗口会停止连点，还原原来的键盘布局和快捷键设置。

<details>
<summary><strong>展开查看界面、调速方法和测试区</strong></summary>

进入“设置与测试”，可以选侧键 1、侧键 2 或任一侧键，调整每秒 5–30 次，选择按住连点或按一下开关。暂停键可在 F6 至 F10 中选择，也可以关闭。

开启连点，把光标放在“连点测试区”，按住鼠标侧键。右侧数字是最近一秒收到的左键按下次数。松开后等一秒，数字应该回到零。下方的打字框可以测试输入法。

<p align="center">
  <img src="docs/hub-zh.png" width="46%" alt="游戏输入助手中文主界面">
  <img src="docs/prefs-zh.png" width="46%" alt="中文设置页、连点测试区和输入法测试框">
</p>

</details>

## 软件会改动什么

- 英文锁检查前台键盘布局，通过 Windows 文本服务切回美式英语。键盘钩子只拦截左右 Win 键。程序不会保存按键或测试框文字。
- 连点器读取标准侧键 `XButton1` 和 `XButton2` 的状态，通过 `SendInput` 发送左键事件。保留侧键原始事件，不读取游戏内存。
- 偏好设置保存在 `%LOCALAPPDATA%\GameInputHub\options.ini`。软件没有遥测和登录功能。请正常退出，强制结束进程可能导致临时设置来不及还原。

如果已在使用粘滞键辅助功能，程序会保留现有设置。部分系统快捷键仍可能生效，例如 [Xbox Game Bar 快捷键](https://learn.microsoft.com/en-us/windows/win32/dxtecharts/disabling-shortcut-keys-in-games)。鼠标驱动改键、窗口权限、游戏输入规则都可能影响效果。**开启连点前请确认游戏允许使用宏。** 三个键盘开关可以单独使用。

## 自己编译

在装有 .NET Framework 4.8 和 WPF 的 64 位 Windows 上，进入项目根目录，在 PowerShell 中运行以下命令。

```powershell
.\build.bat
.\build.bat check
```

第一条生成 `GameInputHub.exe`。第二条测试 Win 键拦截逻辑和模拟连点的速度、松手停止、切窗停止等行为，测试不会实际点击鼠标。

遇到输入法兼容问题，欢迎直接用中文[提交 Issue](https://github.com/iloveyouopenai-oss/game-input-hub/issues/new)，写明 Windows 版本、输入法和复现步骤即可。

本项目整合了 [Game Input Lock](https://github.com/iloveyouopenai-oss/game-input-lock) 和 [GTA Mouse Macro](https://github.com/iloveyouopenai-oss/gta-mouse-macro)。使用整合版前，请先退出正在运行的旧版工具。

[参与贡献](CONTRIBUTING.md) · [MIT 开源许可](LICENSE)

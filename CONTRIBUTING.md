# Contributing

Bug reports are welcome in English or Chinese. Start with the app version, Windows build, keyboard layout or IME, which switches were on, and the fewest steps that reproduce the issue. Include the app or game name if the issue is specific to one window. Remove account names and private chat text from screenshots.

For a change to input handling, run `build.bat check` and describe what you tested on Windows. Check that normal Shift still works, that switching windows ends a click sequence and that disabling all features restores the starting keyboard layout. Keep the four switches independent. If you change the UI, include both English and Simplified Chinese strings.

## 中文

欢迎直接用中文提 Issue。请写明软件版本、Windows 版本、键盘布局或输入法、开启了哪些功能，以及最短复现步骤。如果只在特定游戏或应用里出现，请写上名称。发截图前请遮住账号和聊天内容。

修改输入逻辑后，请运行 `build.bat check` 并说明实测环境。检查 Shift 能否正常使用、切换窗口后连点是否停止、全部关闭后能否恢复原输入法。请保持四个开关相互独立。修改界面时，请同步更新中英文文案。

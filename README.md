# 小工具

双击 `SmallToy.exe`，然后单击任务栏右下角的「小工具」图标，打开或收起世界时钟。图标可能收在任务栏的 **^** 菜单中。右键图标可选择工具或退出。

世界时钟默认显示北京和洛杉矶，包含当地日期、24 小制时间和 UTC 偏移，并按 Windows 时区规则处理夏令时。点击「添加地区」可以搜索系统时区，按需填写显示名称。点击时钟右侧的 **×** 可以移除。地区列表保存在 `%LOCALAPPDATA%\SmallToy\worldtime\locations.xml`。

程序使用 Windows 自带的 .NET Framework。改完源码后先从托盘退出程序，再运行 `build.cmd` 生成 `SmallToy.exe`。世界时钟的源码在 `worldtime` 里。添加其他工具时，把源码放在自己的目录，在 `Tray.cs` 调用 `AddTool` 注册窗口，并把源码目录加入 `build.cmd`。

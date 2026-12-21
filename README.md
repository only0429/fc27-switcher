# FC27 版本切换器

一个用于在同一套 FC27 安装中切换 EA 版和 Steam 版配置的 Windows 工具。打开时，窗口标题显示当前版本。界面提供「EA 版」和「Steam 版」两个按钮。

## 下载与使用

1. 从本仓库的 [Releases](https://github.com/only0429/fc27-switcher/releases/latest) 下载 Windows 压缩包并解压。
2. 退出 FC27，然后双击打开 `FC27-Switcher.exe`。
3. 点选所需版本，再从对应的 EA app 或 Steam 客户端启动游戏。

程序会自动查找已注册的游戏安装目录。如果提示找不到游戏，把切换器放到 `FC27.exe` 旁边再打开。

每次实际切换只修改 `EAStore.ini` 的 `StoreName`。上一版配置会保存在游戏目录的 `EAStore.ini.fc27-switch.bak` 中。游戏启动和访问权限由对应客户端处理。

## 从源码编译

在带有 .NET Framework 4.x C# 编译器的 Windows 上打开命令提示符，进入源码目录并运行：

```bat
build.cmd
```

编译产物位于 `dist\FC27-Switcher.exe`。

## 许可证

[MIT](LICENSE)

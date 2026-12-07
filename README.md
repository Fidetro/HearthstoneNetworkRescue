# Hearthstone Network Rescue

[简体中文](README.md) | [English](README.en-US.md)

一个独立、可审计的 Windows 工具，用于：

1. 从炉石 `GameNetLogger.log` 识别当前对局服务器；
2. 只断开与该服务器精确匹配的一条 `Hearthstone.exe` TCP 连接；
3. 可选安装或恢复经过哈希校验的 `tracert_plugin.dll` 旁路补丁。

## 重要说明

- 本项目不是 HearthSim、Blizzard Entertainment 或 Microsoft 的官方项目。
- 不向运行中的炉石进程注入代码、不读取账号凭据、不调用远程 API。
- 可选旁路补丁会在炉石关闭时替换一个游戏 DLL；必须显式点击安装，原 DLL 会先备份并校验。
- 连接重置使用 Windows 本地 `GetExtendedTcpTable` / `SetTcpEntry` API，需要管理员权限。
- 强制断线可能影响对局结果，也可能被游戏服务观察到；风险由使用者承担。
- 不修改炉石 `options.txt`、帧率、垂直同步或其他画面设置。
- 现有转储可以确认原生堆损坏，但不足以制作可信的自动修复补丁，详见 [`docs/CRASH-ANALYSIS.zh-CN.md`](docs/CRASH-ANALYSIS.zh-CN.md)。

## 安全边界

- 只枚举进程名为 `Hearthstone.exe` 的连接。
- 只考虑 `ESTABLISHED` IPv4 TCP，远端端口仅 `1119` 或 `3724`。
- 必须从炉石日志取得当前对局服务器，并与 TCP 表精确匹配。
- 必须恰好匹配一条连接；无匹配或多匹配都会拒绝执行。
- 登录/服务连接不会因为找不到对局连接而被当作备用目标。
- 每次点击断开都会重新读取日志和 TCP 表，不依赖界面缓存。
- 不提供任意进程、IP 或端口输入，不自动循环执行。

## 关于炉石闪退

分析到的 `0xc0000374` 表示炉石进程发生原生堆损坏，但三份转储只显示损坏分别在 Unity/D3D11/NVIDIA 和炉石网络诊断插件路径被发现，不能证明最初的错误写入来自哪里。

旁路补丁针对其中一次明确落在 `tracert_plugin.dll!PrepareICMPRule` 的检测路径：它保留原 DLL 的四个导出，但让 ICMP/traceroute 调用返回不可用或空结果。它是可撤销的排除实验，不是已证实的根治，也不处理 Unity/D3D11/NVIDIA 路径。

安装器只接受当前已知原 DLL SHA-256 `E85B...8434`，内置旁路 DLL SHA-256 必须为 `1A84...7C9`；游戏更新、备份缺失或任何哈希不匹配都会拒绝操作。它不修改帧率、VSync、显卡驱动、Windows 安全功能或注册表。Battle.net“扫描和修复”或游戏更新可能覆盖补丁。

## 旁路补丁安全流程

- 炉石运行时禁止安装或恢复。
- 安装前显示目标 DLL、备份绝对路径和双方 SHA-256，并要求再次确认。
- 安装前验证原 DLL，随后将其保留为 `tracert_plugin.original.dll`。
- 写入旁路 DLL 后再次校验；中途失败会尝试自动回滚。
- 恢复时同时验证旁路 DLL 和原 DLL，拒绝覆盖未知版本。
- 旁路操作和“断开当前对局连接”完全独立，不会因点击断开而自动安装。
- 旁路 C 源码与独立加载测试位于 [`native-shim`](native-shim)。

## 两种信任路径

- **信任并使用本软件：**可以使用内置旁路 DLL 的检测、安装、备份、回滚和恢复功能。该路径只支持内置哈希对应的已分析版本，哈希不匹配就拒绝安装。
- **不信任作者二进制：**不要运行本项目提供的 EXE 或 DLL。复制 [`docs/GPT-SELF-HELP-PROMPT.zh-CN.md`](docs/GPT-SELF-HELP-PROMPT.zh-CN.md) 给 GPT，让它从你的本机炉石重新验证 P/Invoke、IL、导出和哈希，再在本机编译、离线测试，并等待你确认后安装。

这两条路径不能混为一谈。内置安装器使用的是作者已经分析和构建的固定样本；零信任提示词明确要求不要直接相信这个样本。详细对照见 [`docs/PATCH-WORKFLOW-COMPLIANCE.zh-CN.md`](docs/PATCH-WORKFLOW-COMPLIANCE.zh-CN.md)。

## 构建

要求：

- Windows 10/11
- Visual Studio 2022 Build Tools 或 Visual Studio 2022
- .NET Framework 4.7.2 targeting pack

PowerShell：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

输出位于 `artifacts\release`。项目没有自动下载或安装步骤。

## 源码结构

```text
src/HearthstoneNetworkRescue/     WinForms 应用源码
assets/                           原创图标源文件
docs/                             崩溃证据和 GPT 自助排查提示词
native-shim/                      tracert 旁路 DLL 的 C 源码与测试
build.ps1                         可审计的本地构建脚本
LICENSE                           MIT License
NOTICE.md                         商标和责任说明
SECURITY.md                       安全报告说明
```

## 不想运行第三方 EXE？

这是合理选择。你可以：

- 阅读并自行构建源码；或者
- 点击软件里的“不信任？复制重建提示词”，或直接复制 [`docs/GPT-SELF-HELP-PROMPT.zh-CN.md`](docs/GPT-SELF-HELP-PROMPT.zh-CN.md) 给 GPT；它会要求从本机文件重新验证、编译、离线测试和确认安装。

## 日志与隐私

本工具的日志保存在：

```text
%LOCALAPPDATA%\HearthstoneNetworkRescue\logs
```

日志记录本地执行结果和连接端点，不会由本工具上传。公开日志前请自行检查其中的本地路径、进程 ID、IP 地址和时间信息。

## 发布签名

示例发布包没有商业代码签名证书，Windows/SmartScreen 可能显示“未知发布者”。这不是安全证明，也不代表必然有害。不愿承担这一信任风险时，请不要运行预编译 EXE；阅读源码后自行构建，或使用上述 GPT 自助方案。发布者应公开 SHA-256，便于下载者核对文件完整性。

## License

代码使用 [MIT License](LICENSE)。游戏名称和相关商标归各自权利人所有。

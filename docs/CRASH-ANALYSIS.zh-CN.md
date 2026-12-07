# 炉石闪退分析：证据与限制

## 结论先行

现有证据能确认：多次崩溃均由炉石进程中的原生堆损坏触发，Windows 异常码为 `0xc0000374`。现有转储不能确认最初是哪一段代码写坏了堆，因此本项目不能诚实地声称已经“根治”或定位到唯一责任模块。

由于证据不能确认最初写坏内存的位置，本工具不声称提供自动根治。它提供一个必须由用户显式安装、可完整恢复的 `tracert_plugin.dll` 旁路实验，但不修改帧率、VSync 或其他画面设置。

## 已观察到的证据

Windows Application Error / WER 在同一炉石版本 `37.2.3.62133` 上记录到多次相同异常：

```text
Faulting application: Hearthstone.exe
Faulting module: ntdll.dll
Exception code: 0xc0000374
```

`0xc0000374` 表示 Windows 堆管理器检测到堆损坏。`ntdll.dll` 通常是报告损坏的位置，不等同于最初写坏内存的模块。

三份完整用户态转储的异常线程分别在这些路径发现损坏：

1. `RtlAllocateHeap -> d3d11.dll -> UnityPlayer.dll`
2. `RtlAllocateHeap -> nvwgf2umx.dll (NVIDIA) -> d3d11.dll -> UnityPlayer.dll`
3. `RtlFreeHeap -> tracert_plugin.dll!PrepareICMPRule -> Mono`

这三个“发现位置”不一致，符合堆内存更早被破坏、随后在不同分配或释放动作中被系统检测到的特征。仅靠这些转储，无法反向找出第一次错误写入。

## 与断线工具、HDT 的关系

- 独立断线工具调用 Windows `SetTcpEntry` 修改系统 TCP 表，不向炉石地址空间写内存。
- 转储的炉石模块列表中没有本工具模块。
- 用户已观察到不执行拔线时也会闪退，因此“拔线是必要条件”不成立。
- HDT/HearthMirror 日志中的 `ReadProcessMemory` 失败说明当时无法继续读取炉石内存；读取失败本身不是目标进程堆被写坏的证据。

所以目前合理表述是：没有证据证明独立断线工具造成这些堆损坏；也没有足够证据完全排除显卡驱动、Unity、炉石原生插件、第三方 Overlay 或其他更早发生的写越界。

## 为什么不自动修改设置

两份转储在 Unity/D3D11/NVIDIA 分配路径发现损坏，另一份在 `tracert_plugin.dll` 路径发现损坏。发现位置不同，不能据此证明帧率、VSync、NVIDIA 驱动或网络插件是根因。

工具只对 `tracert_plugin.dll!PrepareICMPRule` 这一条检测路径提供哈希锁定的旁路实验，并刻意不做这些操作：

- 不修改旁路目标以外的炉石 DLL；
- 不关闭 Windows Exploit Protection、Defender 或堆损坏终止；
- 不注入进程；
- 不修改显卡驱动注册表；
- 不修改 `targetframerate`、`vsync` 或其他画面设置；
- 不删除缓存或用户数据；
- 不宣称关闭 HDT 就一定解决问题。

## 如何验证是否有效

一次只改变一个变量，并记录：炉石版本、显卡驱动版本、是否运行 HDT/Overlay、画面设置、崩溃时间和 WER 异常码。

建议 A/B：

1. 原设置运行足够长时间，记录基线。
2. 完全关闭炉石，安装旁路补丁；不要同时改变帧率、VSync、Overlay 或 HDT 状态。
3. 在相近模式和时长下测试，记录是否仍出现同一异常。
4. 恢复原 DLL，确认修改可逆。
5. 若仍出现 `0xc0000374`，保存新的完整转储，再单独测试 Overlay 或 HDT 等变量。

没有足够样本时，不应把“暂时没崩”写成已修复。

## 更强的根因定位

真正定位最初破坏堆的位置通常需要更早捕获，例如 Page Heap / Application Verifier、驱动与 Overlay 排除实验、或 Blizzard/Unity 私有符号。Page Heap 会显著影响性能和内存，不适合由普通工具静默开启，应由熟悉 WinDbg 的人员在专门测试环境中使用。


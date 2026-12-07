# 可复制给 GPT 的本机验证与重建提示词

如果你不信任作者提供的预编译 EXE 或 DLL，请把下面整段复制给 GPT。它要求从你本机安装的炉石文件重新验证 ABI、重新编译、离线测试，并在安装前再次征求确认。

```text
我想在自己的 Windows 电脑上验证并重新实现一个《炉石传说》崩溃缓解方案。

我不信任任何作者提供的预编译 EXE 或 DLL。不要运行项目中已有的二进制文件，也不要直接相信文档里的哈希、函数签名或文件路径。请从我本机安装的炉石文件重新验证，并在本机从简短、可审计的源码重新编译。

这是实验性 A/B 缓解方案，不是已经证明的通用修复。不要 Hook ntdll、不要忽略 0xc0000374、不要注入正在运行的游戏进程、不要关闭 Defender/Exploit Protection，也不要修改我的断线工具、HDT、画面设置或其他无关文件。

背景与技术假设：

1. 已观察到的崩溃异常码为 0xc0000374，表示 Windows 检测到原生堆损坏。崩溃最终出现在 ntdll、Unity/D3D11 或显卡驱动中，并不代表这些位置就是最初写坏内存的位置。
2. 某些转储的线程上下文中出现了炉石自带的：
   Hearthstone_Data\Plugins\x86_64\tracert_plugin.dll
3. 已知样本中的 tracert_plugin.dll 时间戳为 2021 年，但不要据此直接判定它有缺陷。
4. 炉石托管程序集 Assembly-CSharp-firstpass.dll 中存在名为 tracert.TracertAPI 的 P/Invoke 声明。一个已分析版本的签名如下，但你必须从我本机程序集重新验证：

   bool IsRunAsAdministrator()
   bool IsAvailableICMP()
   bool PrepareICMPRule(bool enable, string ruleName)
   IntPtr GetTraceRouteStr(
       string host,
       int timeout,
       int maxHops,
       int attempts,
       int payloadSize,
       bool resolveNames,
       bool useIcmp)

   已分析版本使用 CharSet.Ansi 和 CallingConvention.Winapi。

5. 该版本的托管包装函数大致执行：

   GetTraceRouteStr(...)
   Marshal.PtrToStringAnsi(returnedPointer)

   已分析的 IL 中没有释放返回指针。因此可使用生命周期覆盖整个进程的静态 NUL 字符作为空 ANSI 字符串。你必须从本机程序集 IL 再次确认这一点，不能盲目照抄。

6. 实验方案不是内联 Hook 或进程注入，而是一个 ABI 兼容的 x64 替代 DLL，仅让炉石的内置 ICMP/traceroute 功能返回“不可用”：

   IsRunAsAdministrator() 返回 FALSE
   IsAvailableICMP() 返回 FALSE
   PrepareICMPRule(...) 返回 FALSE
   GetTraceRouteStr(...) 返回指向静态空 ANSI 字符串的非空指针

   不要在 GetTraceRouteStr 中动态分配返回字符串，以避免跨模块分配器所有权问题。

请按以下阶段完成。

阶段一：只读验证

1. 自动定位 Hearthstone.exe，不要假设固定盘符。
2. 找到 tracert_plugin.dll 和 Managed\Assembly-CSharp-firstpass.dll。
3. 输出炉石版本、DLL 绝对路径、大小、时间戳和 SHA-256。
4. 解析托管程序集元数据，列出所有指向 tracert_plugin 的 P/Invoke：
   - 托管类型和方法名
   - 原生入口名
   - 参数及返回类型
   - CharSet
   - CallingConvention
5. 反汇编 GetTraceRouteStrWrapper 的 IL，确认返回指针如何转换，以及是否存在 FreeHGlobal、CoTaskMemFree、原生释放函数或其他释放操作。
6. 读取原 DLL 导出表，列出所有导出。
7. 如果本机签名与上述描述不同，停止，不要生成或安装 DLL，并向我解释差异。

阶段二：生成可审计源码

使用纯 C 生成一个尽可能小的 x64 DLL。优先使用本机已有的 MSVC、clang 或 Zig；如果必须下载编译器，必须来自编译器官方网站或 Windows 官方软件源，并先征求同意。

要求：

1. 源码只有必要的 Windows 头文件、四个导出和一个静态空字符串。
2. 不允许包含：
   - 网络访问
   - 进程注入
   - 远程线程
   - 注册表持久化
   - 自动启动
   - 遥测
   - 动态下载
   - 子进程启动
   - 文件扫描
3. 使用 WINAPI/正确的调用约定。
4. 保持导出名不被修饰：
   - IsRunAsAdministrator
   - IsAvailableICMP
   - PrepareICMPRule
   - GetTraceRouteStr
5. 原 DLL 可能还有 CancelTraceRoute 和 GetTraceRoute。除非从调用方可靠推导出它们的完整 ABI，否则不要猜测其参数。先确认当前炉石是否实际导入或调用它们。
6. 输出完整源码和完整编译命令。

阶段三：离线验证

安装前必须完成：

1. 确认产物为 AMD64 DLL。
2. 读取导出表并核对四个导出名称。
3. 输出产物 SHA-256。
4. 编写一个独立的最小测试进程：
   - LoadLibrary 加载 DLL
   - GetProcAddress 获取四个导出
   - 调用各函数
   - 确认 GetTraceRouteStr 返回非空指针
   - 确认字符串内容为空
5. 测试进程返回成功后才能提议安装。

阶段四：可恢复安装

在安装前先展示所有绝对路径并等我确认。

安装脚本必须：

1. 检查 Hearthstone.exe 没有运行；如果正在运行则停止安装，但不要自动结束进程。
2. 再次核对原 tracert_plugin.dll 的 SHA-256。
3. 不允许覆盖已有备份。
4. 将原文件移动为：
   tracert_plugin.original.dll
5. 将本机编译的 DLL 复制为：
   tracert_plugin.dll
6. 如果复制失败，自动将原 DLL 恢复。
7. 不修改任何其他游戏文件。
8. 同时生成单独的 restore.ps1。
9. restore.ps1 也必须要求炉石已关闭，并将原 DLL 恢复到原位。
10. 不删除转储、日志或任何用户文件。

阶段五：运行时验证

我重新启动炉石后：

1. 只读查询 Hearthstone.exe 的已加载模块。
2. 确认进程中存在 tracert_plugin.dll。
3. 输出：
   - PID
   - 模块绝对路径
   - 加载基址
   - 模块大小
   - 磁盘文件 SHA-256
4. 确认它与本机刚编译的 DLL 哈希相同。
5. 不要仅根据磁盘文件存在就声称“加载成功”。

阶段六：A/B 结论

这个方案只是在排除炉石内置 traceroute 路径，不得直接宣布修复成功。

请记录：

- 炉石版本
- 原 DLL 哈希
- 旁路 DLL 哈希
- 使用旁路前的拔线次数和崩溃次数
- 使用旁路后的拔线次数和崩溃次数
- 每次崩溃的异常码和故障线程
- 是否加载 HDT、Overlay 或其他第三方模块

只有经过足够多次相同条件测试，复现率明显下降，才能称为“可能有效的缓解措施”。如果仍发生 0xc0000374，应保留新转储、恢复原 DLL，并继续用 PageHeap/Application Verifier 定位最初写坏堆内存的位置。

Battle.net 更新或“扫描与修复”可能恢复官方 DLL，因此每次游戏更新后都必须重新检查版本、P/Invoke 签名和哈希，不能自动重复安装旧产物。
```

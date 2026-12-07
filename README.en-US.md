# Hearthstone Network Rescue

[简体中文](README.md) | [English](README.en-US.md)

An independent and auditable Windows utility that can:

1. identify the current Hearthstone game server from `GameNetLogger.log`;
2. close exactly one `Hearthstone.exe` TCP connection that matches that server; and
3. optionally install or restore a hash-gated `tracert_plugin.dll` bypass shim.

## Important notice

- This is not an official project of HearthSim, Blizzard Entertainment, or Microsoft.
- It does not inject code into a running Hearthstone process, read account credentials, or call a remote API.
- The optional shim replaces one game DLL while Hearthstone is closed. Installation is explicit, and the original DLL is verified and backed up first.
- Connection reset uses the local Windows `GetExtendedTcpTable` and `SetTcpEntry` APIs and therefore requires administrator privileges.
- Forcing a disconnect may affect a match result and may be observable by the game service. Use it at your own risk.
- It does not modify Hearthstone's `options.txt`, frame-rate target, VSync, or other graphics settings.
- The dumps confirm native heap corruption but do not support a trustworthy automatic fix. The evidence and limitations are documented in [`docs/CRASH-ANALYSIS.zh-CN.md`](docs/CRASH-ANALYSIS.zh-CN.md) (Chinese).

## Safety boundaries

- Only connections owned by a process named `Hearthstone.exe` are enumerated.
- Only `ESTABLISHED` IPv4 TCP connections to remote port `1119` or `3724` are considered.
- The current game server must be obtained from Hearthstone's log and match the Windows TCP table exactly.
- Exactly one connection must match. The operation is refused if there are zero or multiple matches.
- Login or service connections are never used as fallback targets when a game connection cannot be identified.
- Every click refreshes the log and TCP table instead of relying on cached UI state.
- The program accepts no arbitrary process, IP address, or port and provides no automatic disconnect loop.

## About Hearthstone crashes

The analyzed crashes consistently reported native heap corruption with exception code `0xc0000374`. The corruption was detected in different allocation and release paths involving Unity/D3D11/NVIDIA and Hearthstone's `tracert_plugin.dll`. A crash dump shows where corruption was detected, but the available dumps do not establish where the first invalid memory write occurred.

One dump detected corruption in `tracert_plugin.dll!PrepareICMPRule`. The optional shim preserves the plugin's four exports but makes the ICMP/traceroute path return unavailable or an empty result. This is a reversible isolation experiment, not a proven root-cause fix, and it does not address the Unity/D3D11/NVIDIA paths.

Installation accepts only the known original DLL SHA-256 `E85B...8434`, and the embedded shim must match `1A84...7C9`. A game update, a missing backup, or any unexpected hash causes the operation to stop. The utility does not change frame-rate settings, VSync, graphics drivers, Windows security features, or the registry. A Battle.net scan/repair or game update may overwrite the shim.

## Shim safety workflow

- Installation and restoration are blocked while Hearthstone is running.
- Before installation, the utility shows the absolute target and backup paths plus both SHA-256 values and asks for confirmation.
- The original DLL is verified and retained as `tracert_plugin.original.dll` before replacement.
- The written shim is verified again; failures attempt to roll back automatically.
- Restoration validates both files and refuses to overwrite an unknown version.
- Shim installation is independent from the connection-reset button and never runs automatically when disconnecting.
- Auditable C source and a standalone loader test are provided under [`native-shim`](native-shim).

## Two trust paths

- **Trust and use this application:** use the bundled shim detection, installation, backup, rollback, and restoration workflow. It supports only the analyzed version matched by the embedded hashes and refuses unknown versions.
- **Do not trust author-provided binaries:** do not run the supplied EXE or DLL. Copy [`docs/GPT-SELF-HELP-PROMPT.zh-CN.md`](docs/GPT-SELF-HELP-PROMPT.zh-CN.md) to GPT so it revalidates local P/Invoke metadata, wrapper IL, exports, and hashes; then compiles and tests locally before asking for installation confirmation.

These paths have different trust models. The bundled installer uses a fixed sample already analyzed and built by the author; the zero-trust prompt explicitly forbids trusting that sample. See [`docs/PATCH-WORKFLOW-COMPLIANCE.zh-CN.md`](docs/PATCH-WORKFLOW-COMPLIANCE.zh-CN.md) for the comparison.

## Build

Requirements:

- Windows 10 or Windows 11
- Visual Studio 2022 Build Tools or Visual Studio 2022
- .NET Framework 4.7.2 targeting pack

Run from PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Build output is written to `artifacts\release`. The build script does not automatically download or install software.

## Repository layout

```text
src/HearthstoneNetworkRescue/     WinForms application source
assets/                           Original icon source
docs/                             Crash evidence and GPT troubleshooting prompt
native-shim/                      C source and test for the tracert bypass shim
build.ps1                         Auditable local build script
LICENSE                           MIT License
NOTICE.md                         Trademark and liability notice
SECURITY.md                       Security reporting policy
```

## Do not want to run a third-party EXE?

That is a reasonable choice. You can:

- review the source and build it yourself; or
- click “不信任？复制重建提示词” in the application, or copy [`docs/GPT-SELF-HELP-PROMPT.zh-CN.md`](docs/GPT-SELF-HELP-PROMPT.zh-CN.md) directly. It requires local validation, compilation, offline testing, and explicit installation confirmation.

## Logs and privacy

Local logs are stored under:

```text
%LOCALAPPDATA%\HearthstoneNetworkRescue\logs
```

The utility does not upload them. Logs may contain local paths, process IDs, IP addresses, and timestamps, so review and sanitize them before publishing.

## Release signing

The example binary is not signed with a commercial code-signing certificate. Windows or SmartScreen may display an “Unknown publisher” warning. That warning is neither proof of safety nor proof of malware. If you do not accept this trust model, do not run the prebuilt executable: review and build the source yourself, or follow the GPT-assisted manual workflow. Publishers should provide a SHA-256 checksum so users can verify file integrity.

## License

The source code is released under the [MIT License](LICENSE). Game names and related trademarks belong to their respective owners.

# tracert_plugin.dll bypass shim

This directory contains the auditable native source used by the optional bypass feature.

The shim exports the same four functions consumed by Hearthstone:

- `IsRunAsAdministrator`
- `IsAvailableICMP`
- `PrepareICMPRule`
- `GetTraceRouteStr`

It reports ICMP as unavailable and returns a process-lifetime static empty ANSI string for traceroute results. It does not open sockets, start threads, inject into a process, or access user data.

The release DLL was built for `x86_64-windows-gnu` with Zig 0.17.1. Its expected SHA-256 is:

```text
1A84CE21B67CDEDF67E4C5CB305633F647759B8EA1B98FA6C5F11B157C4387C9
```

`smoke_test.c` loads a built DLL, resolves all four exports, calls them, and verifies that the traceroute result is an empty string.

This is an experimental isolation shim, not proof that the original plugin is the sole cause of every observed crash. Game updates may change the ABI or original DLL hash; the Windows utility refuses installation when the known hash no longer matches.

If you do not trust the bundled binary or the documented ABI, do not use it. Start from stage one in `docs/GPT-SELF-HELP-PROMPT.zh-CN.md`, revalidate the local managed assembly and native DLL, generate the source again, and compile and test it on that machine.

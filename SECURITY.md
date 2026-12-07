# Security Policy

## Supported version

Only the newest tagged release is supported.

## Reporting a vulnerability

Do not publish credentials, private logs, full crash dumps, or personal paths in a public issue. Report the smallest reproducible description, affected version, and sanitized logs to the project maintainer through a private channel when available.

## Privileged behavior

The executable requests administrator rights because Windows restricts `SetTcpEntry` and because the optional shim is written inside the game installation directory. The source contains no updater, telemetry, remote API, runtime process injection, arbitrary command execution, or arbitrary PID/IP/port input.

The utility does not modify Hearthstone's `options.txt`, frame-rate target, VSync, graphics drivers, or Windows security settings. The optional shim replaces only `Hearthstone_Data\Plugins\x86_64\tracert_plugin.dll` after exact SHA-256 validation, saves the original beside it, and provides a validated restore path.


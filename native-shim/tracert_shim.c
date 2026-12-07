#include <windows.h>

/*
 * Hearthstone's managed wrapper copies the returned ANSI string with
 * Marshal.PtrToStringAnsi and does not free it.  A static NUL byte is valid
 * for the process lifetime and avoids cross-allocator ownership entirely.
 */
static const char empty_ansi[] = "";

__declspec(dllexport) BOOL WINAPI IsRunAsAdministrator(void)
{
    return FALSE;
}

__declspec(dllexport) BOOL WINAPI IsAvailableICMP(void)
{
    return FALSE;
}

__declspec(dllexport) BOOL WINAPI PrepareICMPRule(BOOL enable, const char *rule_name)
{
    (void)enable;
    (void)rule_name;
    return FALSE;
}

__declspec(dllexport) const char *WINAPI GetTraceRouteStr(
    const char *host,
    int timeout_ms,
    int max_hops,
    int attempts,
    int payload_size,
    BOOL resolve_names,
    BOOL use_icmp)
{
    (void)host;
    (void)timeout_ms;
    (void)max_hops;
    (void)attempts;
    (void)payload_size;
    (void)resolve_names;
    (void)use_icmp;
    return empty_ansi;
}

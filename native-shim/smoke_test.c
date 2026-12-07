#include <windows.h>
#include <stdio.h>
#include <string.h>

typedef BOOL (WINAPI *bool0_fn)(void);
typedef BOOL (WINAPI *prepare_fn)(BOOL, const char *);
typedef const char *(WINAPI *trace_fn)(const char *, int, int, int, int, BOOL, BOOL);

int main(int argc, char **argv)
{
    if (argc != 2) return 2;
    HMODULE dll = LoadLibraryA(argv[1]);
    if (!dll) {
        fprintf(stderr, "LoadLibrary failed: %lu\n", GetLastError());
        return 3;
    }

    bool0_fn is_admin = (bool0_fn)GetProcAddress(dll, "IsRunAsAdministrator");
    bool0_fn icmp = (bool0_fn)GetProcAddress(dll, "IsAvailableICMP");
    prepare_fn prepare = (prepare_fn)GetProcAddress(dll, "PrepareICMPRule");
    trace_fn trace = (trace_fn)GetProcAddress(dll, "GetTraceRouteStr");
    if (!is_admin || !icmp || !prepare || !trace) return 4;

    const char *result = trace("127.0.0.1", 1000, 8, 1, 32, FALSE, TRUE);
    if (!result || strcmp(result, "") != 0) return 5;
    printf("admin=%d icmp=%d prepare=%d trace='%s'\n",
           is_admin(), icmp(), prepare(FALSE, "CodexSmokeTest"), result);
    FreeLibrary(dll);
    return 0;
}

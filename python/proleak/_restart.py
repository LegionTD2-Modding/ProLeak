"""Starts the game again once it has quit.

ProLeak runs this script with its own pythonw.exe when the player restarts the game from the
card of an installed ProLeak update. The arguments are the game's process id, then the game's
executable and its arguments.
"""
import os
import subprocess
import sys

SYNCHRONIZE = 0x00100000
INFINITE = 0xFFFFFFFF


def wait_for_exit(pid):
    """Return once process `pid` has ended, at once when it is already gone."""
    import ctypes
    from ctypes import wintypes

    kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel32.OpenProcess.argtypes = (wintypes.DWORD, wintypes.BOOL, wintypes.DWORD)
    kernel32.OpenProcess.restype = wintypes.HANDLE
    kernel32.WaitForSingleObject.argtypes = (wintypes.HANDLE, wintypes.DWORD)
    kernel32.WaitForSingleObject.restype = wintypes.DWORD
    kernel32.CloseHandle.argtypes = (wintypes.HANDLE,)
    handle = kernel32.OpenProcess(SYNCHRONIZE, False, pid)
    if not handle:
        return
    try:
        kernel32.WaitForSingleObject(handle, INFINITE)
    finally:
        kernel32.CloseHandle(handle)


def main(argv, wait=wait_for_exit, start=subprocess.Popen):
    """Wait for the process `argv[0]`, then start `argv[1:]` from the game's folder."""
    if len(argv) < 2 or not argv[0].isdigit():
        return 2
    wait(int(argv[0]))
    start(argv[1:], cwd=os.path.dirname(argv[1]) or None)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

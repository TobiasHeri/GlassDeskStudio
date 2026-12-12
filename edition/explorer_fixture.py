"""A private-desktop window tree implementing Explorer's desktop visibility command."""
import ctypes as ct
from ctypes import wintypes as wt
import threading

class ShellFixture:
    def __init__(self, desktop, taskbars=False, wallpaper=None):
        self.ready = threading.Event()
        self.error = None
        self.desktop = desktop
        self.taskbars = taskbars
        self.wallpaper = wallpaper
        self.bars = []
        self.thread = threading.Thread(target=self.run, daemon=True)
        self.thread.start()
        if not self.ready.wait(5):
            raise RuntimeError("Explorer fixture startup timeout")
        if self.error:
            raise self.error

    def run(self):
        u = ct.WinDLL("user32", use_last_error=True)
        k = ct.WinDLL("kernel32", use_last_error=True)
        proc = ct.WINFUNCTYPE(ct.c_ssize_t, wt.HWND, wt.UINT, wt.WPARAM, wt.LPARAM)
        class WindowClass(ct.Structure):
            _fields_ = [("style",wt.UINT),("callback",proc),("clsExtra",ct.c_int),("wndExtra",ct.c_int),
                ("instance",wt.HANDLE),("icon",wt.HANDLE),("cursor",wt.HANDLE),("background",wt.HANDLE),
                ("menu",wt.LPCWSTR),("name",wt.LPCWSTR)]
        u.DefWindowProcW.argtypes = [wt.HWND,wt.UINT,wt.WPARAM,wt.LPARAM]
        u.DefWindowProcW.restype = ct.c_ssize_t
        u.ShowWindow.argtypes = [wt.HWND,ct.c_int]
        u.IsWindowVisible.argtypes = [wt.HWND]
        u.SetThreadDesktop.argtypes = [wt.HANDLE]
        u.RegisterClassW.argtypes = [ct.POINTER(WindowClass)]
        u.CreateWindowExW.argtypes = [wt.DWORD,wt.LPCWSTR,wt.LPCWSTR,wt.DWORD,ct.c_int,ct.c_int,ct.c_int,ct.c_int,wt.HWND,wt.HANDLE,wt.HANDLE,ct.c_void_p]
        u.CreateWindowExW.restype = wt.HWND
        u.DestroyWindow.argtypes = [wt.HWND]
        u.UnregisterClassW.argtypes = [wt.LPCWSTR,wt.HANDLE]
        created=[]
        registered=[]
        k.GetModuleHandleW.restype = wt.HANDLE
        try:
            if not u.SetThreadDesktop(self.desktop): raise ct.WinError(ct.get_last_error())
            instance = k.GetModuleHandleW(None)
            @proc
            def dispatch(hwnd,msg,w,l):
                if msg == 0x111 and w == 0x7402:
                    u.ShowWindow(self.icons, 0 if u.IsWindowVisible(self.icons) else 8)
                    return 0
                return u.DefWindowProcW(hwnd,msg,w,l)
            parent = None
            for name in ("Progman","SHELLDLL_DefView","SysListView32"):
                cls = WindowClass()
                cls.instance=instance; cls.callback=dispatch; cls.name=name
                if not u.RegisterClassW(ct.byref(cls)) and ct.get_last_error()!=1410: raise ct.WinError(ct.get_last_error())
                registered.append(name)
                h = u.CreateWindowExW(0x200000 if self.wallpaper=="raised" and not parent else 0,name,name,0x10000000 | (0x40000000 if parent else 0x80000000),0,0,64,64,parent,None,instance,None)
                if not h: raise ct.WinError(ct.get_last_error())
                created.append(h)
                parent = h
            self.icons = h
            if self.wallpaper:
                cls=WindowClass()
                cls.instance=instance; cls.callback=dispatch; cls.name="WorkerW"
                if not u.RegisterClassW(ct.byref(cls)): raise ct.WinError(ct.get_last_error())
                registered.append("WorkerW")
                self.host=created[0]
                child=self.wallpaper=="raised"
                self.worker=u.CreateWindowExW(0,"WorkerW","WorkerW",0x50000000 if child else 0x90000000,0,0,5000,2000,self.host if child else None,None,instance,None)
                if not self.worker: raise ct.WinError(ct.get_last_error())
                created.append(self.worker)
                u.SetWindowPos(wt.HWND(self.worker),wt.HWND(1),0,0,0,0,19)
                self.surface=self.host if child else self.worker
            if self.taskbars:
                for name in ("Shell_TrayWnd","Shell_SecondaryTrayWnd"):
                    cls = WindowClass()
                    cls.instance=instance; cls.callback=dispatch; cls.name=name
                    if not u.RegisterClassW(ct.byref(cls)): raise ct.WinError(ct.get_last_error())
                    registered.append(name)
                    count=1 if name=="Shell_TrayWnd" else 2
                    for _ in range(count):
                        handle=u.CreateWindowExW(0,name,name,0x80000000,0,0,200,25,None,None,instance,None)
                        if not handle: raise ct.WinError(ct.get_last_error())
                        created.append(handle); self.bars.append(handle)
                for handle in self.bars[:2]: u.ShowWindow(handle,8)
            self.thread_id = k.GetCurrentThreadId()
            self.ready.set()
            msg = wt.MSG()
            while u.GetMessageW(ct.byref(msg),None,0,0) > 0:
                u.TranslateMessage(ct.byref(msg)); u.DispatchMessageW(ct.byref(msg))
        except Exception as exc:
            self.error = exc
            self.ready.set()

        finally:
            for handle in reversed(created): u.DestroyWindow(handle)
            for name in reversed(registered): u.UnregisterClassW(name,instance)

    def close(self):
        ct.windll.user32.PostThreadMessageW(self.thread_id,0x12,0,0)
        self.thread.join(3)


"""Run the release executable on a private Win32 desktop. Never switch the input desktop."""
import ctypes as ct
from ctypes import wintypes as wt
import os
from pathlib import Path
import shutil
import subprocess
import re
import csv
import hashlib
import zipfile
import argparse
import time
import uuid

user = ct.WinDLL("user32", use_last_error=True)
kernel = ct.WinDLL("kernel32", use_last_error=True)
class Startup(ct.Structure):
    _fields_ = [("cb",wt.DWORD),("reserved",wt.LPWSTR),("desktop",wt.LPWSTR),("title",wt.LPWSTR),
                *[(k,wt.DWORD) for k in ("x","y","width","height","charsX","charsY","fill","flags")],
                ("show",wt.WORD),("reserved2",wt.WORD),("bytes",ct.c_void_p),
                ("stdin",wt.HANDLE),("stdout",wt.HANDLE),("stderr",wt.HANDLE)]
class ProcessInfo(ct.Structure):
    _fields_ = [("process",wt.HANDLE),("thread",wt.HANDLE),("pid",wt.DWORD),("tid",wt.DWORD)]

def api(lib,name,ret,args):
    fn=getattr(lib,name); fn.restype=ret; fn.argtypes=args; return fn
create_desktop=api(user,"CreateDesktopW",wt.HANDLE,[wt.LPCWSTR,wt.LPCWSTR,ct.c_void_p,wt.DWORD,wt.DWORD,ct.c_void_p])
create_process=api(kernel,"CreateProcessW",wt.BOOL,[wt.LPCWSTR,wt.LPWSTR,ct.c_void_p,ct.c_void_p,wt.BOOL,wt.DWORD,ct.c_void_p,wt.LPCWSTR,ct.POINTER(Startup),ct.POINTER(ProcessInfo)])
close=api(kernel,"CloseHandle",wt.BOOL,[wt.HANDLE])
wait=api(kernel,"WaitForSingleObject",wt.DWORD,[wt.HANDLE,wt.DWORD])
code=api(kernel,"GetExitCodeProcess",wt.BOOL,[wt.HANDLE,ct.POINTER(wt.DWORD)])
terminate=api(kernel,"TerminateProcess",wt.BOOL,[wt.HANDLE,wt.UINT])
callback=ct.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
enumerate_windows=api(user,"EnumDesktopWindows",wt.BOOL,[wt.HANDLE,callback,wt.LPARAM])
get_text=api(user,"GetWindowTextW",ct.c_int,[wt.HWND,wt.LPWSTR,ct.c_int])
window_pid=api(user,"GetWindowThreadProcessId",wt.DWORD,[wt.HWND,ct.POINTER(wt.DWORD)])
visible=api(user,"IsWindowVisible",wt.BOOL,[wt.HWND])
close_desktop=api(user,"CloseDesktop",wt.BOOL,[wt.HANDLE])
options=argparse.ArgumentParser(description=__doc__)
options.add_argument("--startup-samples",type=int,default=0)
options.add_argument("--comparison-exe",type=Path)
options.add_argument("--observe",nargs="?",type=int,const=120,default=0,metavar="SECONDS")
options.add_argument("--ui-only",action="store_true",help="run the window and settings checks independently")
options.add_argument("--installed",type=Path,help="exercise the MSI test installation on this private desktop")
options.add_argument("--portable-zip",type=Path,help="use the executable and marker from a portable release archive")
options.add_argument("--gallery",type=int)
options.add_argument("--all-scenes",action="store_true")
options.add_argument("--idle-test",action="store_true",help="Three-screen rendering at 15 FPS")
options.add_argument("--monitors",action="store_true",help="Test active local styles on 1..3 screens at 30 fps")
options.add_argument("--measure",action="store_true")
options.add_argument("--scene",type=int,choices=list(range(8))+list(range(10,18)),help="measure just one scene at 30 FPS, +10 for rain")
options.add_argument("--rain-binary",type=Path,help="Alternate local RainBench build for comparison")
options.add_argument("--rain",action="store_true")
options.add_argument("--welcome",action="store_true")
options.add_argument("--with-bar",action="store_true")
options.add_argument("--login-check",action="store_true")
args=options.parse_args()
duration=args.observe
if duration and (duration<5 or duration%5): options.error("use a positive multiple of five seconds")
handles=[]
build=Path(__file__).resolve().parent.parent/"build"
run=build/("Smoke-"+uuid.uuid4().hex[:10])
run.mkdir()
exe=run/"GlassDeskStudio.exe"
if args.portable_zip:
    with zipfile.ZipFile(args.portable_zip) as archive:
        exe.write_bytes(archive.read(exe.name))
        (run/"portable.mode").write_bytes(archive.read("portable.mode"))
else:
    shutil.copy2(args.comparison_exe or build/exe.name,exe)
    (run/"portable.mode").touch()
ui=run/"UiChecks.exe"
if (build/ui.name).exists(): shutil.copy2(build/ui.name,ui)
data=run/"StudioData"
data.mkdir()
(data/"settings.ini").write_text("StartWithWindows=0\nStartupV2=1\nIconsV2=1\nHideDesktopIcons=0\nDockOn=1\nDockAsked=1\nDockTaskbar=keep\nDockShow=always\nDockReserve=0\nDockRealBlur=1\nShowFences=0\nMenuBarOn=0\nHotkey=0\nSearchHotkey=0\nPeekHotkey=0\nProfileHotkey=0\nSpotlightOn=0\nDockPinsImported=1\n",encoding="utf-8")
if args.with_bar:
    ini=data/"settings.ini"
    ini.write_text(ini.read_text(encoding="utf-8").replace("MenuBarOn=0","MenuBarOn=1")+"CheckStudioUpdates=0\n",encoding="utf-8")
deskname="GlassDeskStudioQA"+uuid.uuid4().hex
sid = wt.DWORD()
session_for_pid = api(kernel,"ProcessIdToSessionId",wt.BOOL,[wt.DWORD,ct.POINTER(wt.DWORD)])
if not session_for_pid(os.getpid(),ct.byref(sid)): raise ct.WinError(ct.get_last_error())
journal = Path(os.environ["LOCALAPPDATA"])/"GlassDesk Studio"/"Shell"/(str(sid.value)+"-"+deskname.upper().encode("utf-8").hex().upper())
desk=create_desktop(deskname,None,None,0,0x1ff,None)
if not desk: raise ct.WinError(ct.get_last_error())

def start(args, appfile=exe, hidden=False):
    s=Startup(); s.cb=ct.sizeof(s); s.desktop=deskname
    if hidden: s.flags=1; s.show=0  # STARTF_USESHOWWINDOW / SW_HIDE
    p=ProcessInfo()
    if not create_process(str(appfile),ct.create_unicode_buffer('"'+str(appfile)+'" '+args),None,None,False,0,None,str(run),ct.byref(s),ct.byref(p)):
        raise ct.WinError(ct.get_last_error())
    close(p.thread); handles.append(p.process)
    return p

def windows(p):
    result=[]
    @callback
    def visit(h,unused):
        pid=wt.DWORD(); window_pid(h,ct.byref(pid))
        if pid.value==p.pid and visible(h):
            b=ct.create_unicode_buffer(250); get_text(h,b,len(b)); result.append(b.value)
        return True
    enumerate_windows(desk,visit,0)
    return result

def expect(p,fragment,timeout=22):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        if any(fragment in t for t in windows(p)):
            print("PASS visible window:", fragment,flush=True); return
        if wait(p.process,0)==0: break
        time.sleep(0.02)
    raise RuntimeError((fragment,windows(p),str(data)))

def observe(p, seconds):
    class Memory(ct.Structure):
        _fields_=[("cb",wt.DWORD),("faults",wt.DWORD)]+[(name,ct.c_size_t) for name in
            ("peakWorkingSet","workingSet","peakPaged","paged","peakNonpaged","nonpaged","pagefile","peakPagefile","private")]
    times=api(kernel,"GetProcessTimes",wt.BOOL,[wt.HANDLE]+[ct.POINTER(wt.FILETIME)]*4)
    handles_count=api(kernel,"GetProcessHandleCount",wt.BOOL,[wt.HANDLE,ct.POINTER(wt.DWORD)])
    memory=api(ct.WinDLL("psapi"),"GetProcessMemoryInfo",wt.BOOL,[wt.HANDLE,ct.POINTER(Memory),wt.DWORD])
    gdi=api(user,"GetGuiResources",wt.DWORD,[wt.HANDLE,wt.DWORD])
    def ticks(t): return ((t.dwHighDateTime<<32)|t.dwLowDateTime)/10000000
    def sample():
        a,b,c,d=(wt.FILETIME() for k in range(4));m=Memory();m.cb=ct.sizeof(m);count=wt.DWORD()
        if not times(p.process,ct.byref(a),ct.byref(b),ct.byref(c),ct.byref(d)): raise ct.WinError(ct.get_last_error())
        if not memory(p.process,ct.byref(m),m.cb) or not handles_count(p.process,ct.byref(count)): raise ct.WinError(ct.get_last_error())
        return [time.monotonic(),ticks(c)+ticks(d),m.workingSet,m.private,count.value,gdi(p.process,0),gdi(p.process,1)]
    time.sleep(4)
    initial=sample(); rows=[]
    for index in range(seconds//5):
        time.sleep(5); now=sample()
        rows.append([round(now[0]-initial[0],3),round(now[1]-initial[1],4)]+now[2:])
    with (data/"idle.csv").open("w",newline="") as output:
        writer=csv.writer(output);writer.writerow(["wall_s","cpu_s","working_bytes","private_bytes","handles","gdi","user"]);writer.writerows(rows)
    print("Observed",rows[-1],flush=True)

def finished(p):
    if wait(p.process,12000)!=0: raise RuntimeError(("exit timeout",p.pid,windows(p)))
    status=wt.DWORD(); code(p.process,ct.byref(status))
    if status.value: raise RuntimeError(("exit status",status.value))
    return status.value


try:
    if args.welcome:
        (data/"settings.ini").rename(data/"unused-test-profile.ini")
        process=start("--welcome",ui)
        finished(process)
        print((data/"ui-checks.txt").read_text(encoding="utf-8-sig"),flush=True)
        owner=start("")
        expect(owner,"GlassDesk Dock")
        finished(start("--exit")); finished(owner)
        print("PASS profile reopened without wizard",flush=True)
        raise SystemExit(0)
    if args.rain or args.login_check:
        children=api(user,"EnumChildWindows",wt.BOOL,[wt.HWND,callback,wt.LPARAM])
        def surfaces(f):
            found=[]
            @callback
            def visit(h,l):
                b=ct.create_unicode_buffer(200); get_text(h,b,200)
                if b.value=="GlassWallpaper" and visible(h): found.append(h)
                return True
            children(f.surface,visit,0)
            return found
    if args.login_check:
        from explorer_fixture import ShellFixture
        ini=data/"settings.ini"
        original=ini.read_text(encoding="utf-8")
        seed=original+"\nCheckStudioUpdates=0\nPinsInitialized=1\nDockRunning=0\nHideWindowsTaskbar=1\n"
        fixture=ShellFixture(desk,taskbars=True,wallpaper="classic")
        try:
            if args.startup_samples:
                for n in range(args.startup_samples):
                    ini.write_text(seed+"\ndock.0=start||Start\nRain.enabled=1\n",encoding="utf-8")
                    began=time.monotonic()
                    owner=start("--startup"); expect(owner,"GlassDesk Dock")
                    first=(time.monotonic()-began)*1000
                    while time.monotonic()-began<14 and not surfaces(fixture): time.sleep(.02)
                    assert surfaces(fixture)
                    print(f"LOGIN {n+1} dock {first:.0f} ms wallpaper {(time.monotonic()-began)*1000:.0f} ms",flush=True)
                    finished(start("--exit")); finished(owner)
                raise SystemExit(0)
            ini.write_text(seed.replace("DockOn=1","DockOn=0"),encoding="utf-8")
            owner=start("--startup")
            time.sleep(1.8)
            assert wait(owner.process,0)!=0 and visible(fixture.bars[0])
            finished(start("--exit")); finished(owner)
            print("PASS disabled dock never suppresses taskbar",flush=True)
            ini.write_text(seed+"StartDefaultsApplied=1\n",encoding="utf-8")
            owner=start("--startup"); expect(owner,"GlassDesk Dock"); time.sleep(.8)
            assert visible(fixture.bars[0])
            finished(start("--exit")); finished(owner)
            print("PASS empty dock keeps Windows controls available",flush=True)
            ini.write_text(seed+"\ndock.0=start||Start\nRain.enabled=1\n",encoding="utf-8")
            (data/"session.open").write_text("2001-01-01T00:00:00.0000000Z",encoding="utf-8")
            began=time.monotonic()
            owner=start("--startup"); expect(owner,"GlassDesk Dock")
            first=(time.monotonic()-began)*1000
            end=began+12
            while time.monotonic()<end and not surfaces(fixture): time.sleep(.03)
            assert surfaces(fixture) and not visible(fixture.bars[0]), windows(owner)
            print(f"PASS saved login dock {first:.0f} ms and wallpaper {(time.monotonic()-began)*1000:.0f} ms",flush=True)
            fixture.close()
            fixture=ShellFixture(desk,taskbars=True,wallpaper="raised")
            end=time.monotonic()+10
            while time.monotonic()<end and (not surfaces(fixture) or visible(fixture.bars[0])): time.sleep(.1)
            assert surfaces(fixture) and not visible(fixture.bars[0]) and "GlassDesk Dock" in windows(owner)
            finished(start("")); expect(owner,"GlassDesk Studio")
            finished(start("--exit")); finished(owner)
            assert visible(fixture.bars[0]) and not surfaces(fixture)
            print("PASS shell recreation, second launch and clean restore",flush=True)
        finally: fixture.close()
        raise SystemExit(0)
    if args.gallery:
        rain=run/"RainBench.exe"
        shutil.copy2(build/rain.name,rain)
        print("Evidence",run,flush=True)
        job=start(f"--gallery {args.gallery}",rain)
        assert wait(job.process,45000)==0, (run/"rain.txt").read_text()
        print((run/"rain.txt").read_text(),flush=True)
        finished(job)
        raise SystemExit(0)
    if args.measure or args.monitors or args.idle_test:
        rain=run/"RainBench.exe"
        shutil.copy2(args.rain_binary or build/rain.name,rain)
        print("Evidence",run,flush=True)
        jobs=[(0,30,1),(1,30,1),(2,30,1),(2,45,1),(2,60,1),(1,30,2),(2,30,2),(3,30,1),(4,30,1),(5,30,1),(6,30,1),(7,30,1),(17,30,1),(3,15,0),(4,60,2),(4,120,0)]
        if args.idle_test:
            job=start("--idle-test",rain)
            assert wait(job.process,45000)==0
            print((run/"rain.txt").read_text().splitlines()[-1],flush=True)
            finished(job)
            raise SystemExit(0)
        if args.monitors:
            for count in (1,2,3):
                job=start(f"--monitors {count}",rain)
                assert wait(job.process,45000)==0
                print((run/"rain.txt").read_text().splitlines()[-1],flush=True)
                finished(job)
            raise SystemExit(0)
        if args.all_scenes: jobs=[(scene,30,1) for scene in range(8)]+[(3,30,2),(17,30,1)]
        elif args.scene is not None: jobs=[(args.scene,30,1)]
        elif args.rain_binary: jobs=jobs[:7]
        for scene,fps,quality in jobs:
            job=start(f"--measure {scene} {fps} {quality}",rain)
            assert wait(job.process,20000)==0
            print((run/"rain.txt").read_text().splitlines()[-1],flush=True)
            finished(job)
        raise SystemExit(0)
    if args.rain:
        from explorer_fixture import ShellFixture
        rain=run/"RainBench.exe"
        shutil.copy2(args.rain_binary or build/rain.name,rain)
        print("Evidence",data,flush=True)
        process=start("",rain)
        assert wait(process.process,55000)==0, (run/"rain.txt").read_text()
        print((run/"rain.txt").read_text(),flush=True)
        finished(process)
        for tree in ("classic","raised"):
            shell=ShellFixture(desk,wallpaper=tree)
            try:
                if tree=="classic": owner=start("--owner",rain)
                end=time.monotonic()+10
                while time.monotonic()<end and not (run/"count").exists(): time.sleep(.1)
                count=int((run/"count").read_text())
                while time.monotonic()<end and len(surfaces(shell))<count: time.sleep(.1)
                found=surfaces(shell)
                assert len(found)==count and visible(shell.icons), (tree,found)
                print("PASS",tree,len(found),"wallpaper children, icons visible",flush=True)
                if tree=="raised":
                    if duration:
                        pid=wt.DWORD(); window_pid(found[0],ct.byref(pid))
                        reader=api(kernel,"OpenProcess",wt.HANDLE,[wt.DWORD,wt.BOOL,wt.DWORD])
                        child=ProcessInfo(); child.process=reader(0x410,False,pid)
                        try: observe(child,duration)
                        finally: close(child.process)
                    for change,n in (("exclude",count-1),("span",count)):
                        (run/change).touch()
                        end=time.monotonic()+5
                        while time.monotonic()<end and len(surfaces(shell))!=n: time.sleep(.1)
                        time.sleep(.4)
                        assert len(surfaces(shell))==n,change
                        print("PASS live",change,n,flush=True)
                        (run/change).unlink()
                    (run/"disable").touch()
                    finished(owner)
                    assert not surfaces(shell) and visible(shell.icons)
                    print("PASS disable",flush=True)
                    (run/"disable").unlink()
                    owner=start("--owner",rain)
                    end=time.monotonic()+8
                    while time.monotonic()<end and len(surfaces(shell))<len(found): time.sleep(.1)
                    assert len(surfaces(shell))==len(found)
                    assert terminate(owner.process,88) and wait(owner.process,3000)==0
                    end=time.monotonic()+5
                    while time.monotonic()<end and surfaces(shell): time.sleep(.1)
                    assert not surfaces(shell) and visible(shell.icons)
                    print("PASS wallpaper cleanup after owner crash",flush=True)
                    log=(data/"studio.log").read_text(encoding="utf-8-sig")
                    assert "Lost wallpaper context" not in log and "Wallpaper swap failed" not in log,log[-850:]
                    print("PASS no stale GL context on host replacement",flush=True)
            finally: shell.close()
        raise SystemExit(0)
    if args.installed:
        installed=args.installed.resolve()
        testdir=installed.parent.parent
        if testdir.parent!=build or not testdir.name.startswith("InstallerQA-") or installed.parent.name!="Application":
            raise RuntimeError("Expected disposable installer-test.ps1 application directory")
        if hashlib.sha256(installed.read_bytes()).digest()!=hashlib.sha256(exe.read_bytes()).digest():
            raise RuntimeError("MSI test payload differs from the release")
        (installed.parent/"portable.mode").touch(exist_ok=False)
        installed_data=installed.parent/"StudioData"
        shutil.copytree(data,installed_data)
        app_process=start("--startup",installed)
        expect(app_process,"GlassDesk Dock")
        (testdir/"running.ready").write_text(str(app_process.pid),encoding="ascii")
        if wait(app_process.process,45000)!=0: raise RuntimeError("MSI did not close the installed instance")
        finished(app_process)
        if (installed_data/"session.open").exists(): raise RuntimeError("Uninstall interrupted the running application")
        print("PASS live MSI removal closed Studio cleanly",flush=True)
        raise SystemExit(0)
    if not args.ui_only:
        # Never signal the instance on the interactive desktop.
        identity=subprocess.check_output(["whoami.exe","/user","/fo","csv","/nh"])
        sid_match=re.search(rb"S-1-[0-9-]+",identity)
        if not sid_match: raise RuntimeError("Cannot determine Studio instance scope")
        open_mutex=api(kernel,"OpenMutexW",wt.HANDLE,[wt.DWORD,wt.BOOL,wt.LPCWSTR])
        running=open_mutex(0x100000,False,"Local\\GlassDeskStudio.Instance."+sid_match.group().decode("ascii")+"."+deskname.upper().encode("utf-8").hex().upper())
        if running:
            close(running)
            raise RuntimeError("Close the existing Studio instance before running the lifecycle checks")
        if ct.get_last_error()!=2: raise ct.WinError(ct.get_last_error())
        if args.startup_samples:
            ini=data/"settings.ini"
            seed=ini.read_text(encoding="utf-8").replace("ShowFences=0","ShowFences=1")
            for trial in range(args.startup_samples):
                ini.write_text(seed,encoding="utf-8")
                began=time.monotonic()
                started=start("--startup"); expect(started,"GlassDesk Dock")
                print(f"STARTUP {trial+1} {(time.monotonic()-began)*1000:.0f} ms",flush=True)
                finished(start("--exit")); finished(started)
            raise SystemExit(0)
        owner=start("--startup",hidden=True)
        expect(owner,"GlassDesk Dock")
        assert "GlassDesk Studio" not in windows(owner)
        finished(start("--settings"))
        expect(owner,"GlassDesk Studio",6)
        finished(start("--exit")); finished(owner)
        print("PASS hidden startup followed by Start menu settings request",flush=True)
        launch_time=time.monotonic()
        first=start("--startup"); expect(first,"GlassDesk Dock")
        print(f"Login to visible dock: {(time.monotonic()-launch_time)*1000:.0f} ms",flush=True)
        if duration:
            observe(first,duration)
            if args.comparison_exe:
                finished(start("--exit")); finished(first)
                print("Evidence",data,flush=True)
                raise SystemExit(0)
        second=start(""); finished(second); expect(first,"GlassDesk Studio")
        stopper=start("--exit"); finished(stopper); finished(first)
        assert not (data/"session.open").exists()
        print("PASS second instance opens settings; graceful IPC exit and marker cleanup",flush=True)
        third=start("--startup"); expect(third,"GlassDesk Dock")
        if not terminate(third.process,99): raise ct.WinError(ct.get_last_error())
        assert wait(third.process,3000)==0 and (data/"session.open").exists()
        resumed=start("--startup"); expect(resumed,"GlassDesk Dock")
        assert (data/"Crashes"/"last-interrupted-session.txt").exists()
        assert not any("Recovery" in t or "Wiederherstellung" in t for t in windows(resumed))
        finished(start("--exit")); finished(resumed)
        recovered=start("--safe")
        end=time.monotonic()+10
        while time.monotonic()<end and not any("Recovery" in t or "Wiederherstellung" in t for t in windows(recovered)): time.sleep(.1)
        assert any("Recovery" in t or "Wiederherstellung" in t for t in windows(recovered)),windows(recovered)
        finished(start("--exit")); finished(recovered)
        print("PASS hard termination resumes silently; explicit safe mode responds to uninstall IPC",flush=True)
        # Only the fixture on this private desktop receives WM_COMMAND.
        from explorer_fixture import ShellFixture
        fixture=ShellFixture(desk)
        try:
            assert not (data/"session.open").exists()
            settings=data/"settings.ini"
            config=settings.read_text(encoding="utf-8-sig")
            settings.write_text(config.replace("HideDesktopIcons=0","HideDesktopIcons=1"),encoding="utf-8")
            owner=start("--startup"); expect(owner,"GlassDesk Dock")
            end=time.monotonic()+8
            while time.monotonic()<end and visible(fixture.icons): time.sleep(.05)
            assert not visible(fixture.icons), "Fixture icons did not hide"
            assert (journal/"icons.restore").exists(), "No durable recovery record"
            assert terminate(owner.process,99) and wait(owner.process,3000)==0
            end=time.monotonic()+8
            while time.monotonic()<end and (not visible(fixture.icons) or (journal/"icons.restore").exists()): time.sleep(.05)
            assert visible(fixture.icons) and not (journal/"icons.restore").exists(), "Waiter did not restore fixture"
            print("PASS independent waiter restores fixture icons after hard kill, before any relaunch",flush=True)
            other=run/"OtherPortable"
            other.mkdir()
            alternate=other/exe.name
            shutil.copy2(exe,alternate)
            (other/"portable.mode").touch()
            # Simulate a pending record left by a different installation on this desktop.
            hide=api(user,"ShowWindowAsync",wt.BOOL,[wt.HWND,ct.c_int])
            hide(fixture.icons,0)
            end=time.monotonic()+3
            while time.monotonic()<end and visible(fixture.icons): time.sleep(.05)
            assert not visible(fixture.icons)
            (journal/"icons.restore").write_text("visible",encoding="utf-8")
            finished(start("--recover",alternate))
            assert visible(fixture.icons) and not (journal/"icons.restore").exists()
            print("PASS separate portable copy recovers the same shell journal",flush=True)
            (journal/"icons.restore").write_text("invalid",encoding="utf-8")
            finished(start("--recover",alternate))
            archived=list(journal.glob("icons.restore.*.invalid"))
            assert len(archived)==1 and visible(fixture.icons)
            archived[0].unlink()
            print("PASS malformed shell record archived without guessing prior state",flush=True)
        finally: fixture.close()
        (data/"session.open").unlink(missing_ok=True)
        startup_config=config+"\nHideWindowsTaskbar=1\nPinsInitialized=1\ndock.0=start||Start\n"
        settings.write_text(startup_config,encoding="utf-8")
        fixture=ShellFixture(desk,taskbars=True)
        hide=api(user,"ShowWindowAsync",wt.BOOL,[wt.HWND,ct.c_int])
        record=journal/"taskbars-all.restore"
        def assert_bars(expected):
            end=time.monotonic()+5
            while time.monotonic()<end and [bool(visible(h)) for h in fixture.bars]!=expected: time.sleep(.01)
            assert [bool(visible(h)) for h in fixture.bars]==expected
        try:
            owner=start("--startup"); expect(owner,"GlassDesk Dock")
            assert_bars([False,False,False])
            assert record.exists()
            for bar in fixture.bars: hide(bar,8)
            time.sleep(.8)
            assert_bars([False,False,False])
            fixture.close()
            fixture=ShellFixture(desk,taskbars=True)
            assert_bars([False,False,False])
            print("PASS taskbars stay hidden after show requests and recreated Explorer windows",flush=True)
            finished(start("--exit")); finished(owner)
            assert_bars([True,True,False])
            assert not record.exists()
            print("PASS normal exit restores each original taskbar visibility",flush=True)
            owner=start("--startup"); expect(owner,"GlassDesk Dock")
            assert_bars([False,False,False])
            assert terminate(owner.process,99) and wait(owner.process,3000)==0
            assert_bars([True,True,False])
            end=time.monotonic()+5
            while record.exists() and time.monotonic()<end: time.sleep(.03)
            assert not record.exists()
            print("PASS independent watcher restores primary and secondary taskbars after hard kill",flush=True)
            settings.write_text(config+"\nPinsInitialized=1\ndock.0=start||Start\n",encoding="utf-8")
            if (build/"UiChecks.exe").exists():
                toggle=start("--taskbar-toggle",ui); finished(toggle)
                assert_bars([True,True,False])
                assert not record.exists()
                print("PASS settings toggle restores all original visibility and clears the journal",flush=True)
        finally: fixture.close()
    if (build/"UiChecks.exe").exists():
        (data/"session.open").unlink(missing_ok=True)
        process=start("",ui)
        if wait(process.process,45000)!=0: raise RuntimeError(("UI test timeout",windows(process)))
        print((data/"ui-checks.txt").read_text(encoding="utf-8-sig"),flush=True)
        finished(process)
    print("Evidence", data)
finally:
    for handle in handles:
        if wait(handle,0)!=0: terminate(handle,88); wait(handle,3000)
        close(handle)
    close_desktop(desk)
    if journal.is_dir() and not any(journal.iterdir()): journal.rmdir()


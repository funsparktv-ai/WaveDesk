@echo off
rem Builds taskbar.dll. Needs Zig (https://ziglang.org/) on the PATH, or its full path as the first argument.
cd /d "%~dp0"
set ZIG=%~1
if "%ZIG%"=="" set ZIG=zig
"%ZIG%" c++ -target x86_64-windows-gnu -shared -Os -s -fno-exceptions -fno-rtti -o taskbar.dll taskbar.cpp taskbar.def -luser32 -lole32 -loleaut32

@echo off
chcp 65001 >nul
title Kiem thu - TrafficFineSystem
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ChayKiemThu.ps1"
echo.
pause

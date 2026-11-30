@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
title TrafficFineSystem

:menu
cls
echo ============================================
echo        TRAFFIC FINE SYSTEM
echo ============================================
echo.
echo   [1] Mo app tuong tac (menu nhap lieu)   - khuyen dung
echo   [2] Chay demo cau truc (khong tuong tac)
echo.
echo   Chien luoc cho demo:
echo     [3] Demo - Theo thu nhap        (income)
echo     [4] Demo - Nghi dinh 168        (decree168)
echo     [5] Demo - Thu nhap + rui ro    (hybrid)
echo     [6] Demo - Mo hinh Anh          (uk)
echo.
echo   [T] Chay unit test  (dotnet test)
echo   [R] Reset danh sach bien ban (tickets.json)
echo   [0] Thoat
echo.
set "strategy="
rem Xoa lua chon cu: neu chi bam Enter, set /p giu nguyen gia tri truoc (vd. R = reset).
set "choice="
set /p "choice=  Nhap lua chon roi Enter: "

if /i "%choice%"=="1" goto interactive
if /i "%choice%"=="2" set "strategy=" & goto demo
if /i "%choice%"=="3" set "strategy=income" & goto demo
if /i "%choice%"=="4" set "strategy=decree168" & goto demo
if /i "%choice%"=="5" set "strategy=hybrid" & goto demo
if /i "%choice%"=="6" set "strategy=uk" & goto demo
if /i "%choice%"=="0" goto :eof
if /i "%choice%"=="T" goto test
if /i "%choice%"=="R" goto reset

echo.
echo   Lua chon khong hop le, vui long thu lai.
timeout /t 2 >nul
goto menu

:interactive
cls
echo ============================================
echo   CHE DO TUONG TAC  (thoat: chon 0 trong menu)
echo ============================================
echo.
dotnet run --project "src\TrafficFine.App"
echo.
echo   Nhan phim bat ky de ve menu...
pause >nul
goto menu

:demo
cls
echo ============================================
if defined strategy echo   DEMO - chien luoc: %strategy%
if not defined strategy echo   DEMO mac dinh
echo ============================================
echo.
if defined strategy (
    dotnet run --project "src\TrafficFine.App" -- --demo %strategy%
) else (
    dotnet run --project "src\TrafficFine.App" -- --demo
)
echo.
echo   Nhan phim bat ky de ve menu...
pause >nul
goto menu

:test
cls
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ChayKiemThu.ps1"
echo.
echo   Nhan phim bat ky de ve menu...
pause >nul
goto menu

:reset
cls
echo   Dang reset du lieu demo (bien ban + diem GPLX)...
for %%C in (Debug Release) do (
    if exist "src\TrafficFine.App\bin\%%C\net8.0\Data\" (
        echo [] > "src\TrafficFine.App\bin\%%C\net8.0\Data\tickets.json"
        copy /y "src\TrafficFine.App\Data\citizens.json" "src\TrafficFine.App\bin\%%C\net8.0\Data\citizens.json" >nul
    )
)
echo   Da xoa bien ban va khoi phuc diem GPLX (citizens.json).
timeout /t 2 >nul
goto menu

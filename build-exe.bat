@echo off
cd /d "%~dp0"
echo.
echo ============================================
echo   NETWATCH Terminal - EXE Builder
echo ============================================
echo.

where node >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] Node.js not found.
    pause
    exit /b 1
)

echo [1/4] Installing dependencies...
call npm install
echo.

echo [2/4] TypeScript check...
call npx tsc -b
if %errorlevel% neq 0 (
    echo [ERROR] TypeScript check failed. See errors above.
    pause
    exit /b 1
)
echo TypeScript OK.
echo.

echo [3/4] Vite build...
call npx vite build
if %errorlevel% neq 0 (
    echo [ERROR] Vite build failed.
    pause
    exit /b 1
)
echo Vite build OK.
echo.

echo [4/4] Packaging EXE with electron-packager...
call npx electron-packager . "NETWATCH" --platform=win32 --arch=x64 --out=release --overwrite --ignore="^(node_modules|\.git|release|src|build-exe\.bat|tsconfig|tailwind|postcss)"
if %errorlevel% neq 0 (
    echo [ERROR] Packaging failed.
    pause
    exit /b 1
)

echo.
echo ============================================
echo   Done! EXE is in the release folder.
echo ============================================
echo.
pause

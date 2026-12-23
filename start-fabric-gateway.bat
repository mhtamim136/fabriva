@echo off
setlocal EnableExtensions EnableDelayedExpansion

set "ROOT_DIR=%~dp0"
if "%ROOT_DIR:~-1%"=="\" set "ROOT_DIR=%ROOT_DIR:~0,-1%"
set "DOCKER_BIN=%LOCALAPPDATA%\Programs\DockerDesktop\resources\bin"
set "DOCKER_EXE=%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe"
if not exist "%DOCKER_BIN%\docker.exe" (
    for /f "delims=" %%d in ('where docker 2^>nul') do (
        set "DOCKER_BIN=%%~dpd"
        goto docker_bin_found
    )
)
:docker_bin_found
set "GIT_BASH=%ProgramFiles%\Git\bin\bash.exe"
set "GATEWAY_DIR=%ROOT_DIR%\fabric-gateway"

if exist "%DOCKER_BIN%\docker.exe" (
    set "PATH=%DOCKER_BIN%;%PATH%"
)

echo ============================================================
echo   ExportDocTracker - Fabric Network + Node Gateway (5101)
echo ============================================================
echo.

echo [1/4] Checking Docker Desktop...
docker info >nul 2>&1
if not errorlevel 1 goto docker_ready

if not exist "%DOCKER_EXE%" (
    echo ERROR: Docker is not running and Docker Desktop.exe was not found.
    echo Please start Docker Desktop manually and try again.
    pause
    exit /b 1
)

echo Docker is not running. Starting Docker Desktop...
start "" "%DOCKER_EXE%"
set /a TRIES=0
:wait_docker
set /a TRIES+=1
if !TRIES! GTR 45 (
    echo ERROR: Docker did not become ready in time.
    pause
    exit /b 1
)
timeout /t 2 /nobreak >nul
docker info >nul 2>&1
if errorlevel 1 goto wait_docker

:docker_ready
echo [OK] Docker is running.
echo.

echo [2/4] Checking Hyperledger Fabric containers (exportchannel)...
set "NEED_FRESH_UP=0"
docker inspect peer0.org1.example.com >nul 2>&1 || set "NEED_FRESH_UP=1"
docker inspect peer0.org2.example.com >nul 2>&1 || set "NEED_FRESH_UP=1"
docker inspect orderer.example.com >nul 2>&1 || set "NEED_FRESH_UP=1"

if "!NEED_FRESH_UP!"=="1" goto fabric_fresh_up

set "P1_RUN=false"
set "P2_RUN=false"
set "ORD_RUN=false"
for /f %%s in ('docker inspect -f "{{.State.Running}}" peer0.org1.example.com 2^>nul') do set "P1_RUN=%%s"
for /f %%s in ('docker inspect -f "{{.State.Running}}" peer0.org2.example.com 2^>nul') do set "P2_RUN=%%s"
for /f %%s in ('docker inspect -f "{{.State.Running}}" orderer.example.com 2^>nul') do set "ORD_RUN=%%s"

set "START_STOPPED=0"
if /i not "!P1_RUN!"=="true" set "START_STOPPED=1"
if /i not "!P2_RUN!"=="true" set "START_STOPPED=1"
if /i not "!ORD_RUN!"=="true" set "START_STOPPED=1"

if "!START_STOPPED!"=="1" (
    echo Starting existing stopped Fabric containers...
    docker start orderer.example.com peer0.org1.example.com peer0.org2.example.com >nul
    if errorlevel 1 (
        echo ERROR: Failed to start existing Fabric containers.
        pause
        exit /b 1
    )
    timeout /t 3 /nobreak >nul
)
echo [OK] Fabric containers are running.
goto check_gateway_build

:fabric_fresh_up
if not exist "%GIT_BASH%" (
    echo ERROR: Git Bash not found at "%GIT_BASH%".
    pause
    exit /b 1
)
set "FABRIC_NET_WIN=%ROOT_DIR%\fabric-network\test-network"
set "FABRIC_NET_WIN=%FABRIC_NET_WIN:\=/%"
set "DOCKER_BIN_UNIX=%DOCKER_BIN:\=/%"
set "DOCKER_BIN_UNIX=/%DOCKER_BIN_UNIX::=%"
echo Bringing up Fabric test-network and creating channel 'exportchannel'...
"%GIT_BASH%" -lc "export PATH=\"%DOCKER_BIN_UNIX%:$PATH\"; cd \"$FABRIC_NET_WIN\"; ./network.sh up createChannel -c exportchannel"
if errorlevel 1 (
    echo ERROR: Failed to start Fabric network / exportchannel.
    pause
    exit /b 1
)
echo Deploying TypeScript chaincode 'export-docs'...
"%GIT_BASH%" -lc "export PATH=\"%DOCKER_BIN_UNIX%:$PATH\"; cd \"$FABRIC_NET_WIN\"; ./network.sh deployCC -c exportchannel -ccn export-docs -ccp ../chaincode/export-docs -ccl typescript -ccv 4.0 -ccs 1"
if errorlevel 1 (
    echo ERROR: Failed to deploy chaincode export-docs.
    pause
    exit /b 1
)

:check_gateway_build
echo.
if not exist "%ROOT_DIR%\fabric-network\test-network\organizations\peerOrganizations\org2.example.com\users\Bank@org2.example.com\msp\signcerts\Bank@org2.example.com-cert.pem" (
    echo Issuing role-attributed certificates for Exporter, PortAdmin, Bank, Buyer...
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%\fabric-network\scripts\issue-role-certs.ps1"
)
echo [3/4] Checking Node.js Fabric Gateway build...
if exist "%GATEWAY_DIR%\dist\index.js" goto gateway_ready

pushd "%GATEWAY_DIR%"
if not exist "node_modules" (
    echo Installing gateway npm dependencies...
    call npm.cmd install
    if errorlevel 1 (
        popd
        echo ERROR: npm install failed in fabric-gateway.
        pause
        exit /b 1
    )
)
echo Building gateway TypeScript...
call npm.cmd run build
if errorlevel 1 (
    popd
    echo ERROR: TypeScript build failed in fabric-gateway.
    pause
    exit /b 1
)
popd

:gateway_ready
echo [OK] Gateway build ready.
echo.

netstat -ano | findstr ":5101 " | findstr "LISTENING" >nul 2>&1
if not errorlevel 1 (
    echo [OK] Node.js Fabric Gateway is already listening on http://127.0.0.1:5101
    echo You can run ExportDocTrackerPlatform in Visual Studio now.
    pause
    exit /b 0
)

echo [4/4] Starting Node.js Fabric Gateway on http://127.0.0.1:5101 ...
echo Keep this window open while running ExportDocTrackerPlatform in Visual Studio!
echo Press Ctrl+C to stop the gateway.
echo.

pushd "%GATEWAY_DIR%"
node dist/index.js
set "EXIT_CODE=%ERRORLEVEL%"
popd

if not "!EXIT_CODE!"=="0" (
    echo.
    echo Gateway exited with code !EXIT_CODE!.
    pause
)
exit /b !EXIT_CODE%

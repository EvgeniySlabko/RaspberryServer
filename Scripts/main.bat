@echo off
setlocal

set HOST=admin@192.168.0.103
set REMOTE_DIR=/home/admin/raspberry-server
set TAG=raspberry-server
set IMAGE=kipelov/raspberry-pi-server

set SCRIPT_DIR=%~dp0
set ROOT_DIR=%SCRIPT_DIR%..
set COMPOSE_FILE=%ROOT_DIR%\docker-compose.yml
set ENV_FILE=%ROOT_DIR%\.env

set ACTION=%1
if "%ACTION%"=="" goto usage

set SSH_OPTS=-o StrictHostKeyChecking=no

if /I "%ACTION%"=="deploy-app" goto deploy-app
if /I "%ACTION%"=="compose-app" goto compose-app
if /I "%ACTION%"=="compose-netdata" goto compose-netdata

:usage
echo Usage: raspberry-main.bat ^<deploy^|app^|netdata^>
exit /b 1

:deploy-app
docker buildx build --platform linux/arm/v7 -t %IMAGE%:%TAG% --push "%ROOT_DIR%"
ssh %SSH_OPTS% %HOST% "mkdir -p %REMOTE_DIR%"
scp %SSH_OPTS% "%COMPOSE_FILE%" %HOST%:%REMOTE_DIR%/docker-compose.yml
scp %SSH_OPTS% "%ENV_FILE%" %HOST%:%REMOTE_DIR%/.env
ssh %SSH_OPTS% %HOST% "cd %REMOTE_DIR% && docker-compose --env-file .env pull && docker-compose --env-file .env up -d"
ssh %SSH_OPTS% %HOST% "docker image prune -a -f"
goto end

:compose-app
scp %SSH_OPTS% "%COMPOSE_FILE%" %HOST%:%REMOTE_DIR%/docker-compose.yml
scp %SSH_OPTS% "%ENV_FILE%" %HOST%:%REMOTE_DIR%/.env
ssh %SSH_OPTS% %HOST% "cd %REMOTE_DIR% && docker-compose --env-file .env up -d app"
goto end

:compose-netdata
scp %SSH_OPTS% "%COMPOSE_FILE%" %HOST%:%REMOTE_DIR%/docker-compose.yml
scp %SSH_OPTS% "%ENV_FILE%" %HOST%:%REMOTE_DIR%/.env
ssh %SSH_OPTS% %HOST% "cd %REMOTE_DIR% && docker-compose --env-file .env up -d netdata"
goto end

:end
pause

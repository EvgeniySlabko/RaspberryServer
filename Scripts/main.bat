@echo off
setlocal

set HOST=admin@192.168.0.102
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
if /I "%ACTION%"=="deploy-debug" goto deploy-debug
if /I "%ACTION%"=="compose-app" goto compose-app
if /I "%ACTION%"=="compose-netdata" goto compose-netdata
if /I "%ACTION%"=="compose-portainer" goto compose-portainer
if /I "%ACTION%"=="setup-raspberry" goto setup-raspberry

:usage
echo Usage: raspberry-main.bat ^<deploy-app^|compose-app^|compose-netdata^|compose-portainer^|setup-raspberry^>
exit /b 1

:deploy-app
docker buildx build --platform linux/arm/v7 -t %IMAGE%:%TAG% --push "%ROOT_DIR%"
ssh %SSH_OPTS% %HOST% "mkdir -p %REMOTE_DIR%"
scp %SSH_OPTS% "%COMPOSE_FILE%" %HOST%:%REMOTE_DIR%/docker-compose.yml
scp %SSH_OPTS% "%ENV_FILE%" %HOST%:%REMOTE_DIR%/.env
ssh %SSH_OPTS% %HOST% "cd %REMOTE_DIR% && docker-compose --env-file .env pull && docker-compose --env-file .env up -d"
ssh %SSH_OPTS% %HOST% "docker image prune -a -f"
goto end

:deploy-debug
docker buildx build --platform linux/arm/v7 --build-arg CONFIGURATION=Debug -t %IMAGE%:%TAG%-debug --push "%ROOT_DIR%"
ssh %SSH_OPTS% %HOST% "mkdir -p %REMOTE_DIR%"
scp %SSH_OPTS% "%COMPOSE_FILE%" %HOST%:%REMOTE_DIR%/docker-compose.yml
scp %SSH_OPTS% "%ENV_FILE%" %HOST%:%REMOTE_DIR%/.env
ssh %SSH_OPTS% %HOST% "cd %REMOTE_DIR% && docker stop raspberryserver || true && docker rm raspberryserver || true && docker pull %IMAGE%:%TAG%-debug && docker run -d --name raspberryserver --privileged -p 5028:5028 --device /dev/video0:/dev/video0 --device /dev/video1:/dev/video1 --device /dev/gpiomem:/dev/gpiomem -v /sys/class/pwm:/sys/class/pwm:rw -v /sys/class/gpio:/sys/class/gpio:rw --restart unless-stopped --env-file .env %IMAGE%:%TAG%-debug"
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

:compose-portainer
scp %SSH_OPTS% "%COMPOSE_FILE%" %HOST%:%REMOTE_DIR%/docker-compose.yml
scp %SSH_OPTS% "%ENV_FILE%" %HOST%:%REMOTE_DIR%/.env
ssh %SSH_OPTS% %HOST% "cd %REMOTE_DIR% && docker-compose --env-file .env up -d portainer"
goto end

:setup-raspberry
set KEY_FILE=%USERPROFILE%\.ssh\id_ed25519
if not exist "%KEY_FILE%" (
    echo Generating SSH key...
    ssh-keygen -t ed25519 -f "%KEY_FILE%" -N ""
)
echo Copying SSH key to Pi - enter password when prompted...
type "%KEY_FILE%.pub" | ssh %SSH_OPTS% %HOST% "mkdir -p ~/.ssh && cat >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys && chmod 700 ~/.ssh"
echo Installing Docker...
ssh %SSH_OPTS% %HOST% "curl -fsSL https://get.docker.com | sudo sh && sudo usermod -aG docker admin && sudo apt-get install -y docker-compose-plugin docker-buildx-plugin && sudo ln -sf /usr/libexec/docker/cli-plugins/docker-compose /usr/local/bin/docker-compose"
ssh %SSH_OPTS% %HOST% "curl -fsSL https://get.docker.com | sudo sh && sudo usermod -aG docker $USER && sudo apt-get install -y docker-compose-plugin docker-buildx-plugin && sudo ln -sf /usr/libexec/docker/cli-plugins/docker-compose /usr/local/bin/docker-compose && docker-compose --version"
echo Installing cloudflared...
ssh %SSH_OPTS% %HOST% "curl -fsSL https://github.com/cloudflare/cloudflared/releases/latest/download/cloudflared-linux-arm64 -o /tmp/cloudflared && sudo mv /tmp/cloudflared /usr/local/bin/cloudflared && sudo chmod +x /usr/local/bin/cloudflared"
echo Configuring boot options...
ssh %SSH_OPTS% %HOST% "grep -q 'pwm-2chan' /boot/firmware/config.txt || echo 'dtoverlay=pwm-2chan,pin=18,func=2,pin2=19,func2=2' | sudo tee -a /boot/firmware/config.txt"
ssh %SSH_OPTS% %HOST% "grep -q 'disable-bt' /boot/firmware/config.txt || echo 'dtoverlay=disable-bt' | sudo tee -a /boot/firmware/config.txt"
ssh %SSH_OPTS% %HOST% "grep -q 'dtparam=i2c_arm=on' /boot/firmware/config.txt || echo 'dtparam=i2c_arm=on' | sudo tee -a /boot/firmware/config.txt"
echo Enabling I2C module autoload...
ssh %SSH_OPTS% %HOST% "echo 'i2c-dev' | sudo tee /etc/modules-load.d/i2c-dev.conf"
echo Disabling unnecessary services...
ssh %SSH_OPTS% %HOST% "sudo systemctl disable --now bluetooth.service cups.service cups-browsed.service cups.socket cups.path ModemManager.service avahi-daemon.service 2>/dev/null; sudo systemctl set-default multi-user.target"
echo Rebooting...
ssh %SSH_OPTS% %HOST% "sudo reboot"
goto end

:end
pause

# RaspberryServer — Robot Car Control System

Remote-controlled car management system running on Raspberry Pi 4 with web interface, video streaming, and Telegram integration.

## Code Style Guidelines

- **Comments in code:** Only write comments when logic is not self-evident. Avoid unnecessary comments explaining obvious code.
- **Code language:** All code (variables, functions, comments, strings) must be in English.
- **Documentation:** This file and all technical documentation in English.
- **Commits:** Never commit code without explicit user permission.
- **Logging:** Do not add `LogDebug` or `LogInformation` calls. Only `LogWarning` and `LogError` are allowed.

## Architecture

**Backend:** C# ASP.NET Core in Docker on Raspberry Pi 4 (Linux)
**Frontend:** React + TypeScript + Material UI
**Hardware:** 4 DC motors (2 front, 2 rear), 2 servos for camera (pan + tilt), PCA9685 PWM controller
**Access:** SSH `admin@192.168.0.102` → Docker container on port 5028

## Core Features

- **Vehicle control:** movement, rotation, yaw, speed via WebSocket
- **Video stream:** MJPEG from webcam (USB/CSI) in real-time
- **Camera control:** 2× servo via PCA9685 — pan (±90°) and tilt (±90°)
- **System monitoring:** temperature, throttling, uptime on Raspberry Pi
- **Telegram:** notifications (tunnel URL sent automatically on startup)
- **Remote access:** Cloudflare Tunnel (free, no domain setup required)

## Project Structure

```
RaspberryServer/           # C# ASP.NET Core server
├── Services/              # Motor control, video, settings
├── Models/WebSocket/      # Control messages (Drive, Rotate, Tilt, SetSpeed, Yaw)
├── HostedServices/        # Background services (camera, Cloudflare, thermal)
└── Program.cs             # Configuration, routes (/stream/video, /camera/settings)

client/                    # React application
├── src/
│   ├── controller.tsx     # Joystick control and WebSocket messaging
│   ├── camera.tsx         # Video stream and servo control
│   ├── SettingsPanel.tsx  # Camera settings and system monitoring
│   └── api/               # REST client (cameraSettings, systemHealth)
└── public/index.html

docker-compose.yml         # App, Portainer (9000), Netdata (19999)
```

## Hardware Wiring

### Overview

```
┌─────────────────────────────────────────────────────┐
│                  Raspberry Pi 4                      │
│                                                      │
│  3.3V ──────────────────────────────┐               │
│  GND  ──────────────────────────────┼──┐            │
│  SDA (GPIO 2, pin 3) ───────────────┼──┼──┐         │
│  SCL (GPIO 3, pin 5) ───────────────┼──┼──┼──┐      │
│                                     │  │  │  │      │
│  GPIO 19 (PWM, pin 35) ─────────────┼──┼──┼──┼──┐   │
│                                     │  │  │  │  │   │
│  GPIO 16 ──┐ (front-left dir)       │  │  │  │  │   │
│  GPIO 26 ──┤                        │  │  │  │  │   │
│  GPIO 6  ──┤ (front-right dir)      │  │  │  │  │   │
│  GPIO 5  ──┤                        │  │  │  │  │   │
│  GPIO 23 ──┤ (rear-left dir)        │  │  │  │  │   │
│  GPIO 22 ──┤                        │  │  │  │  │   │
│  GPIO 24 ──┤ (rear-right dir)       │  │  │  │  │   │
│  GPIO 25 ──┘                        │  │  │  │  │   │
└─────────────────────────────────────┼──┼──┼──┼──┼───┘
                                      │  │  │  │  │
                              VCC GND SDA SCL  │  │
                               │   │   │   │  │  │
                         ┌─────┴───┴───┴───┴──┘  │
                         │       PCA9685          │
                         │  CH0 → Pan servo       │
                         │  CH1 → Tilt servo      │
                         │  V+  → 5V external     │
                         └────────────────────────┘
                                                  │
                              PWM (all motors) ───┘
                         ┌──────────────────────────┐
                         │   TB6612 #1 (front)      │
                         │  PWMA ─── GPIO 19        │
                         │  PWMB ─── GPIO 19        │
                         │  AIN1 ─── GPIO 16        │
                         │  AIN2 ─── GPIO 26        │
                         │  BIN1 ─── GPIO 6         │
                         │  BIN2 ─── GPIO 5         │
                         │  AO1/AO2 → front-left M  │
                         │  BO1/BO2 → front-right M │
                         └──────────────────────────┘
                         ┌──────────────────────────┐
                         │   TB6612 #2 (rear)       │
                         │  PWMA ─── GPIO 19        │
                         │  PWMB ─── GPIO 19        │
                         │  AIN1 ─── GPIO 23        │
                         │  AIN2 ─── GPIO 22        │
                         │  BIN1 ─── GPIO 24        │
                         │  BIN2 ─── GPIO 25        │
                         │  AO1/AO2 → rear-left M   │
                         │  BO1/BO2 → rear-right M  │
                         └──────────────────────────┘
```

### Raspberry Pi → PCA9685 (I2C)

| Raspberry Pi       | PCA9685 | Note                        |
|--------------------|---------|-----------------------------|
| 3.3V (pin 1)       | VCC     | Logic power                 |
| GND (pin 6)        | GND     | Common ground               |
| GPIO 2 / SDA (pin 3) | SDA   | I2C data                    |
| GPIO 3 / SCL (pin 5) | SCL   | I2C clock                   |
| 5V external supply | V+      | Servo power (separate rail) |

**PCA9685 I2C address:** 0x40 (default, all address pins to GND)

### PCA9685 → Servos

| PCA9685 Channel | Connected to   | Frequency |
|-----------------|----------------|-----------|
| Channel 0       | Pan servo      | 50 Hz     |
| Channel 1       | Tilt servo     | 50 Hz     |

Servo wiring (each servo):
- Signal (orange/yellow) → PCA9685 PWM pin
- VCC (red) → V+ (5V external, NOT from Pi)
- GND (brown/black) → Common GND

> ⚠️ Do NOT power servos from Pi 3.3V or 5V pins — they draw too much current.
> Use a separate 5V supply connected to PCA9685 V+.

### Raspberry Pi → TB6612 #1 (Front motors)

| Raspberry Pi  | TB6612 #1 | Note                     |
|---------------|-----------|--------------------------|
| GPIO 19 (PWM) | PWMA      | Front-left speed         |
| GPIO 19 (PWM) | PWMB      | Front-right speed (same) |
| GPIO 16       | AIN1      | Front-left direction     |
| GPIO 26       | AIN2      | Front-left direction     |
| GPIO 6        | BIN1      | Front-right direction    |
| GPIO 5        | BIN2      | Front-right direction    |
| 3.3V          | VCC       | Logic power              |
| 3.3V          | STBY      | Always enabled           |
| GND           | GND       | Common ground            |
| Motor supply  | VM        | 6–12V motor power        |

### Raspberry Pi → TB6612 #2 (Rear motors)

| Raspberry Pi  | TB6612 #2 | Note                    |
|---------------|-----------|-------------------------|
| GPIO 19 (PWM) | PWMA      | Rear-left speed         |
| GPIO 19 (PWM) | PWMB      | Rear-right speed (same) |
| GPIO 23       | AIN1      | Rear-left direction     |
| GPIO 22       | AIN2      | Rear-left direction     |
| GPIO 24       | BIN1      | Rear-right direction    |
| GPIO 25       | BIN2      | Rear-right direction    |
| 3.3V          | VCC       | Logic power             |
| 3.3V          | STBY      | Always enabled          |
| GND           | GND       | Common ground           |
| Motor supply  | VM        | 6–12V motor power       |

### TB6612 → Motors

| TB6612 #1 | Motor          |
|-----------|----------------|
| AO1, AO2  | Front-left M   |
| BO1, BO2  | Front-right M  |

| TB6612 #2 | Motor         |
|-----------|---------------|
| AO1, AO2  | Rear-left M   |
| BO1, BO2  | Rear-right M  |

### PWM Configuration

| Signal         | Source              | Chip/Channel    | Frequency |
|----------------|---------------------|-----------------|-----------|
| Motor speed    | Raspberry Pi sysfs  | PWM chip 0, ch1 | 1000 Hz   |
| Pan servo      | PCA9685             | Channel 0       | 50 Hz     |
| Tilt servo     | PCA9685             | Channel 1       | 50 Hz     |

> **Why not use PCA9685 for motor speed?**
> PCA9685 uses a single shared frequency for all 16 channels.
> Servos require 50 Hz; motors work best at ≥1000 Hz.
> These cannot coexist on one PCA9685 board.
> Solution: PCA9685 for servos (50 Hz), sysfs PWM for motors (1000 Hz).

### Power Supply

```
External 5V supply ──→ PCA9685 V+ ──→ Servo VCC
External 6–12V    ──→ TB6612 VM  ──→ DC motors
Raspberry Pi 5V   ──→ (Pi only, do not power motors/servos from here)
Common GND connects: Pi, PCA9685, TB6612 #1, TB6612 #2, all motors
```

### I2C Enable on Raspberry Pi

I2C must be enabled in Raspberry Pi OS:
```bash
sudo raspi-config  # → Interface Options → I2C → Enable
# or add to /boot/firmware/config.txt:
dtparam=i2c_arm=on
```

Verify PCA9685 is detected:
```bash
i2cdetect -y 1  # should show 0x40
```

## GPIO & PWM Configuration (Software)

**Motor direction pins:**

| Pin     | GPIO | TB6612      | Motor side    |
|---------|------|-------------|---------------|
| FrontIn1 | 16  | #1 AIN1     | front-left    |
| FrontIn2 | 26  | #1 AIN2     | front-left    |
| FrontIn3 | 6   | #1 BIN1     | front-right   |
| FrontIn4 | 5   | #1 BIN2     | front-right   |
| RearIn1  | 23  | #2 AIN1     | rear-left     |
| RearIn2  | 22  | #2 AIN2     | rear-left     |
| RearIn3  | 24  | #2 BIN1     | rear-right    |
| RearIn4  | 25  | #2 BIN2     | rear-right    |

All GPIO controlled via `/sys/class/gpio` (mounted in Docker).
PWM controlled via `/sys/class/pwm` (mounted in Docker).
I2C controlled via `/dev/i2c-1` (device mapped in Docker).

## Quick Start

```bash
# On Raspberry Pi
docker compose up -d --build

# App available at: http://192.168.0.102:5028
# Portainer: http://192.168.0.102:9000
# Netdata: http://192.168.0.102:19999
```

**Environment variables** (in docker-compose.yml):
- `Camera__*`: resolution, FPS, quality
- `VehicleControl__*`: GPIO pins, speed, servo angles, PCA9685 address
- `Telegram__*`: bot token and chat ID (optional)
- `Cloudflare__*`: path and port (for remote access)

## Core Services

| Service | Role |
|---------|------|
| `VehicleControlService` | GPIO/PWM for motors + PCA9685 for servos |
| `CaptureService` | Video capture from camera |
| `VideoStreamService` | MJPEG stream + WebSocket (`/stream/video`) |
| `MessageHandlerService` | WebSocket message parsing |
| `CameraSettingsService` | REST API for brightness/contrast/fps |
| `TelegramMessageService` | Notification delivery |
| `CloudflareTunnelHostedService` | Remote access via Cloudflare |

## Cloudflare Tunnel (Remote Access)

**How it works:**
1. On application startup, `cloudflared tunnel --url http://localhost:5028 --no-autoupdate` launches
2. Cloudflare automatically generates a public HTTPS URL (no domain setup needed)
3. URL is parsed from process output and sent to Telegram (if enabled)
4. Access your app from anywhere on the internet via this URL

**Configuration:**
```env
Cloudflare__Enabled=true
Cloudflare__Path=/usr/local/bin/cloudflared
Cloudflare__Port=5028
```

**Finding the public URL:**
- In container logs: `docker logs raspberryserver | grep https`
- In Telegram notification (automatic on startup)

## WebSocket Protocol

Messages from client:
```json
{ "type": "drive", "direction": "forward" }
{ "type": "rotate", "angle": 45 }
{ "type": "tilt", "angle": -30 }
{ "type": "setSpeed", "speed": 75 }
{ "type": "yaw", "direction": "left" }
```

## Docker Permissions

- `privileged: true` — GPIO/PWM access
- `devices`: `/dev/video*` (camera), `/dev/gpiomem`, `/dev/i2c-1` (PCA9685)
- `volumes`: `/sys/class/pwm`, `/sys/class/gpio`

## Deployment Scripts (Scripts/)

All scripts run on Windows and manage Raspberry Pi via SSH.

| Script | Command | Description |
|--------|---------|-------------|
| `main.bat` | `deploy-app` | Build Docker image (ARM v7), transfer to Pi, run app container via docker-compose |
| | `deploy-debug` | Build Debug image, push to Docker Hub, deploy to Pi |
| | `compose-app` | Copy docker-compose.yml and .env, run app container |
| | `compose-netdata` | Run netdata container (monitoring) |
| | `compose-portainer` | Run portainer container (Docker management) |
| | `setup-raspberry` | **Initial Pi setup:** SSH keys, Docker, cloudflared, PWM overlays, disable unnecessary services, reboot |
| `setup-raspberry.bat` | — | Shortcut for `main.bat setup-raspberry` |
| `deploy-app.bat` | — | Shortcut for `main.bat deploy-app` |
| `deploy-debug.bat` | — | Shortcut for `main.bat deploy-debug` |
| `compose-app.bat` | — | Shortcut for `main.bat compose-app` |
| `compose-portainer.bat` | — | Shortcut for `main.bat compose-portainer` |
| `compose-netdata.bat` | — | Shortcut for `main.bat compose-netdata` |

**Parameters:**
- Host: `admin@192.168.0.102`
- Remote dir: `/home/admin/raspberry-server`
- Docker image: `kipelov/raspberry-pi-server:raspberry-server`

## Links

- **SSH:** `admin@192.168.0.102`
- **App port:** 5028
- **Portainer:** 9000 (container management)
- **Netdata:** 19999 (CPU, memory, temperature monitoring)

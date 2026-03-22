# RaspberryServer — Robot Car Control System

Remote-controlled car management system running on Raspberry Pi 4 with web interface, video streaming, and Telegram integration.

## Code Style Guidelines

- **Comments in code:** Only write comments when logic is not self-evident. Avoid unnecessary comments explaining obvious code.
- **Code language:** All code (variables, functions, comments, strings) must be in English.
- **Documentation:** This file and all technical documentation in English.

## Architecture

**Backend:** C# ASP.NET Core in Docker on Raspberry Pi 4 (Linux)
**Frontend:** React + TypeScript + Material UI
**Hardware:** 4 DC motors (2 front, 2 rear), servo for camera, PWM control
**Access:** SSH `admin@192.168.0.102` → Docker container on port 5028

## Core Features

- **Vehicle control:** movement, rotation, speed via WebSocket
- **Video stream:** MJPEG from webcam (USB/CSI) in real-time
- **Camera control:** servo motor (±90°) for pan control
- **System monitoring:** temperature, throttling, uptime on Raspberry Pi
- **Telegram:** notifications (tunnel URL sent automatically on startup)
- **Remote access:** Cloudflare Tunnel (free, no domain setup required)

## Project Structure

```
RaspberryServer/           # C# ASP.NET Core server
├── Services/              # Motor control, video, settings
├── Models/WebSocket/      # Control messages (Drive, Rotate, Move, SetSpeed)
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
docs/WIRING_4MOTORS_2xL298N.md  # GPIO/PWM wiring schematic
```

## GPIO & PWM Configuration

**Motor drivers: 2× TB6612 (4 DC motors)**

**Front motors (TB6612 #1):**
- IN1/IN2: GPIO 16/23 (left motor)
- IN3/IN4: GPIO 24/25 (right motor)

**Rear motors (TB6612 #2):**
- IN1/IN2: GPIO 5/6 (left motor)
- IN3/IN4: GPIO 13/19 (right motor)

**PWM control (shared for both drivers):**
- Speed: PWM chip 0, channel 1 @ 1000 Hz
- Servo: PWM chip 0, channel 0 @ 50 Hz, angle ±90°

All GPIO controlled via `/sys/class/pwm` and `/sys/class/gpio` (mounted in Docker).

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
- `VehicleControl__*`: GPIO pins, speed, servo angles
- `Telegram__*`: bot token and chat ID (optional)
- `Cloudflare__*`: path and port (for remote access)

## Core Services

| Service | Role |
|---------|------|
| `VehicleControlService` | GPIO/PWM control for motors and servo |
| `CaptureService` | Video capture from camera |
| `VideoStreamService` | MJPEG stream transmission (`/stream/video`) |
| `MessageHandlerService` | WebSocket message parsing (Drive, SetSpeed, Rotate) |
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
{ "type": "Drive", "direction": "Forward", "speed": 50 }
{ "type": "Rotate", "angle": 45 }
{ "type": "SetSpeed", "speed": 75 }
```

## Docker Permissions

- `privileged: true` — GPIO/PWM access
- `devices`: `/dev/video*` (camera), `/dev/gpiomem`
- `volumes`: `/sys/class/pwm`, `/sys/class/gpio`

## Deployment Scripts (Scripts/)

All scripts run on Windows and manage Raspberry Pi via SSH.

| Script | Command | Description |
|--------|---------|-------------|
| `main.bat` | `deploy-app` | Build Docker image (ARM v7), transfer to Pi, run app container via docker-compose |
| | `compose-app` | Copy docker-compose.yml and .env, run app container |
| | `compose-netdata` | Run netdata container (monitoring) |
| | `compose-portainer` | Run portainer container (Docker management) |
| | `setup-raspberry` | **Initial Pi setup:** SSH keys, Docker, cloudflared, PWM overlays, disable unnecessary services, reboot |
| `setup-raspberry.bat` | — | Shortcut for `main.bat setup-raspberry` |
| `deploy-app.bat` | — | Shortcut for `main.bat deploy-app` |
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

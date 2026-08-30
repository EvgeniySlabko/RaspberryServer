# RaspberryServer — Wi-Fi Robot Car on Raspberry Pi

A remote-controlled robot car built from scratch on a Raspberry Pi 4: an ASP.NET Core backend running in Docker drives the motors and camera, while a React web client streams live video and sends control commands over WebSocket — from anywhere in the world via Cloudflare Tunnel.

<p align="center">
  <img src="docs/car.jpg" alt="The assembled robot car" width="480">
</p>

## Features

- **Real-time control** — movement, rotation, yaw, and speed via WebSocket messages
- **Live video** — MJPEG stream from a USB/CSI camera with adjustable resolution, FPS, and quality
- **Camera pan & tilt** — two servos driven by a PCA9685 PWM controller (±90° each axis)
- **Remote access** — automatic public HTTPS URL through Cloudflare Tunnel, no domain required
- **Telegram integration** — the tunnel URL and status notifications are sent to Telegram on startup
- **System monitoring** — Pi temperature, throttling, and uptime surfaced in the web UI

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | C# / ASP.NET Core (.NET), Docker on Raspberry Pi OS (Linux, ARM) |
| Frontend | React, TypeScript, Material UI |
| Transport | WebSocket (control + video), REST (settings, health) |
| Hardware | Raspberry Pi 4, 4× DC motors, 2× TB6612 drivers, PCA9685, 2× servos |
| Ops | docker-compose, Portainer, Netdata, Cloudflare Tunnel |

## How It Works

```
React client ──WebSocket──▶ ASP.NET Core server ──sysfs GPIO/PWM──▶ TB6612 ──▶ DC motors
     ▲                              │            ──I2C──▶ PCA9685 ──▶ pan/tilt servos
     └──────MJPEG video stream──────┘◀──USB/CSI camera
```

Motor speed uses the Pi's hardware PWM at 1 kHz, while servos require 50 Hz — so servos live on the PCA9685 and motors on sysfs PWM. Full wiring diagrams: [docs/WIRING_4MOTORS_2xL298N.md](docs/WIRING_4MOTORS_2xL298N.md).

## Quick Start

```bash
# on the Raspberry Pi
docker compose up -d --build
```

The web UI is served on port `5028`. Camera, GPIO pins, speed limits, Telegram, and Cloudflare Tunnel are configured through environment variables in `docker-compose.yml`.

## Deployment

`Scripts/` contains Windows batch scripts that build the ARM Docker image, transfer it to the Pi over SSH, and manage the containers — including a one-shot `setup-raspberry` script that installs Docker, cloudflared, and PWM overlays on a fresh Pi.

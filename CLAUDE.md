# RaspberryServer — Robot Car Control System

Система управления RC машинкой на Raspberry Pi 4 с веб-интерфейсом, видеопотоком и Telegram интеграцией.

## Архитектура

**Backend:** C# ASP.NET Core в Docker на Raspberry Pi 4 (Linux)
**Frontend:** React + TypeScript + Material UI
**Hardware:** 4 DC-моторов (2 спереди, 2 сзади), серво-привод для камеры, PWM управление
**Доступ:** SSH `admin@192.168.0.102` → Docker контейнер на порту 5028

## Основной функционал

- **Управление машинкой:** движение, поворот, скорость через WebSocket
- **Видеопоток:** MJPEG с веб-камеры (USB/CSI) в реальном времени
- **Управление камерой:** сервопривод (±90°) для панорамирования
- **Системный мониторинг:** температура, тротлинг, апдайм Raspberry Pi
- **Telegram:** уведомления (публичный URL туннеля отправляется автоматически)
- **Удаленный доступ:** Cloudflare Tunnel (бесплатный, без настройки домена)

## Структура проекта

```
RaspberryServer/           # C# ASP.NET Core сервер
├── Services/              # Управление моторами, видео, настройками
├── Models/WebSocket/      # Сообщения управления (Drive, Rotate, Move, SetSpeed)
├── HostedServices/        # Фоновые сервисы (камера, Cloudflare, тепло)
└── Program.cs             # Конфигурация, маршруты (/stream/video, /camera/settings)

client/                    # React приложение
├── src/
│   ├── controller.tsx     # Joystick управление и WebSocket отправка
│   ├── camera.tsx         # Видеопоток и сервопривод
│   ├── SettingsPanel.tsx  # Настройки камеры и система мониторинг
│   └── api/               # REST клиент (cameraSettings, systemHealth)
└── public/index.html

docker-compose.yml         # App, Portainer (9000), Netdata (19999)
docs/WIRING_4MOTORS_2xL298N.md  # Схема пайки GPIO/PWM
```

## GPIO & PWM конфигурация

**Моторные драйверы: 2× TB6612 (4 DC-мотора)**

**Передние моторы (TB6612 #1):**
- IN1/IN2: GPIO 16/23 (левый мотор)
- IN3/IN4: GPIO 24/25 (правый мотор)

**Задние моторы (TB6612 #2):**
- IN1/IN2: GPIO 5/6 (левый мотор)
- IN3/IN4: GPIO 13/19 (правый мотор)

**PWM управление (один для обоих драйверов):**
- Скорость: PWM chip 0, channel 1 @ 1000 Hz
- Сервопривод: PWM chip 0, channel 0 @ 50 Hz, угол ±90°

Все GPIO контролируются через `/sys/class/pwm` и `/sys/class/gpio` (маунтится в Docker).

## Запуск

```bash
# На Raspberry Pi
docker compose up -d --build

# App доступен на: http://192.168.0.102:5028
# Portainer: http://192.168.0.102:9000
# Netdata: http://192.168.0.102:19999
```

**Переменные окружения** (в docker-compose.yml):
- `Camera__*`: разрешение, FPS, качество
- `VehicleControl__*`: GPIO пины, скорость, углы серво
- `Telegram__*`: токен и chat ID (опционально)
- `Cloudflare__*`: путь и порт (для удаленного доступа)

## Главные сервисы

| Сервис | Роль |
|--------|------|
| `VehicleControlService` | Управление GPIO/PWM для моторов и серво |
| `CaptureService` | Захват видео с камеры |
| `VideoStreamService` | MJPEG трансляция (`/stream/video`) |
| `MessageHandlerService` | Парсинг WebSocket команд (Drive, SetSpeed, Rotate) |
| `CameraSettingsService` | REST API для brightness/contrast/fps |
| `TelegramMessageService` | Отправка уведомлений |
| `CloudflareTunnelHostedService` | Удаленный доступ через Cloudflare |

## Cloudflare Tunnel (удаленный доступ)

**Как работает:**
1. При старте приложения запускается `cloudflared tunnel --url http://localhost:5028 --no-autoupdate`
2. Cloudflare автоматически генерирует публичный HTTPS URL (без настройки домена)
3. URL парсится из вывода процесса и отправляется в Telegram (если включен)
4. Доступ к приложению из любой сети интернета через этот URL

**Конфигурация:**
```env
Cloudflare__Enabled=true
Cloudflare__Path=/usr/local/bin/cloudflared  # путь к бинарнику (устанавливается в setup-raspberry)
Cloudflare__Port=5028                         # локальный порт приложения
```

**Где найти публичный URL:**
- В логах контейнера: `docker logs raspberryserver | grep https`
- В Telegram уведомлении (автоматически при старте)

## WebSocket протокол

Сообщения от клиента:
```json
{ "type": "Drive", "direction": "Forward", "speed": 50 }
{ "type": "Rotate", "angle": 45 }
{ "type": "SetSpeed", "speed": 75 }
```

## Docker ограничения

- `privileged: true` — доступ к GPIO/PWM
- `devices`: `/dev/video*` (камера), `/dev/gpiomem`
- `volumes`: `/sys/class/pwm`, `/sys/class/gpio`

## Скрипты развертывания (Scripts/)

Все скрипты запускаются с Windows и управляют Raspberry Pi через SSH.

| Скрипт | Команда | Описание |
|--------|---------|---------|
| `main.bat` | `deploy-app` | Собрать Docker образ (ARM v7), отправить на Pi, запустить контейнер app через docker-compose |
| | `compose-app` | Только скопировать docker-compose.yml и .env, запустить контейнер app |
| | `compose-netdata` | Запустить контейнер netdata (мониторинг) |
| | `compose-portainer` | Запустить контейнер portainer (управление Docker) |
| | `setup-raspberry` | **Первоначальная настройка Pi:** SSH ключи, Docker, cloudflared, PWM оверлеи, отключениененужных сервисов, перезагрузка |
| `setup-raspberry.bat` | — | Ярлык для `main.bat setup-raspberry` |
| `deploy-app.bat` | — | Ярлык для `main.bat deploy-app` |
| `compose-app.bat` | — | Ярлык для `main.bat compose-app` |
| `compose-portainer.bat` | — | Ярлык для `main.bat compose-portainer` |
| `compose-netdata.bat` | — | Ярлык для `main.bat compose-netdata` |

**Параметры:**
- Host: `admin@192.168.0.102`
- Remote dir: `/home/admin/raspberry-server`
- Docker image: `kipelov/raspberry-pi-server:raspberry-server`

## Ссылки

- **SSH:** `admin@192.168.0.102`
- **App port:** 5028
- **Portainer:** 9000 (управление контейнерами)
- **Netdata:** 19999 (мониторинг CPU, памяти, температуры)

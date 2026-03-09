# Wiring: 4 motors, 2× L298N, 1 speed PWM, 1 camera servo

## Overview

- **2× L298N**: one drives front left + front right motors, the other drives rear left + rear right.
- **Speed**: all ENA/ENB (enable) inputs of both boards are tied together and driven by **one PWM** from the Raspberry Pi.
- **Direction**: 8 GPIO pins — 4 for front L298N (IN1, IN2, IN3, IN4), 4 for rear L298N (IN1, IN2, IN3, IN4).
- **Camera**: 1 servo on PWM (unchanged).

## L298N pinout (per board)

| L298N pin | Function        | Connects to RPi      |
|-----------|-----------------|----------------------|
| IN1       | Motor 1 dir A   | GPIO (see table)     |
| IN2       | Motor 1 dir B   | GPIO                 |
| IN3       | Motor 2 dir A   | GPIO                 |
| IN4       | Motor 2 dir B   | GPIO                 |
| ENA       | Enable channel 1| **Common speed PWM** |
| ENB       | Enable channel 2| **Common speed PWM** |
| +12V, GND | Power           | External PSU + GND to Pi |

**Important:** Connect ENA and ENB of **both** boards to the **same** PWM output (and optionally add a jumper on each L298N so ENA/ENB are enabled). So one Pi PWM pin → both boards’ enable pins.

## Raspberry Pi GPIO (BCM)

Pins are chosen so that **4 pins for front** and **4 pins for rear** are in two compact groups.

| Function           | BCM GPIO | Physical pin | Note        |
|--------------------|----------|--------------|-------------|
| **Front L298N**    |          |              |             |
| Front IN1          | 22       | 15           | Front left  |
| Front IN2          | 23       | 16           | Front left  |
| Front IN3          | 24       | 18           | Front right |
| Front IN4          | 25       | 22           | Front right |
| **Rear L298N**     |          |              |             |
| Rear IN1           | 5        | 29           | Rear left   |
| Rear IN2           | 6        | 31           | Rear left   |
| Rear IN3           | 13       | 33           | Rear right  |
| Rear IN4           | 19       | 35           | Rear right  |
| **Speed (PWM)**    | 12       | 32           | Hardware PWM|
| **Camera servo**   | (PWM)    | (config)     | e.g. GPIO18 |

Physical pins 15–16–18–22 and 29–31–33–35 are two compact groups on the 40-pin header.

## Wiring diagram (text)

```
                    Raspberry Pi 40-pin header
                    (only used pins shown)

  [Front L298N]          [Rear L298N]         [PWM]
  IN1 ← GPIO 22 (pin 15)   IN1 ← GPIO  5 (pin 29)
  IN2 ← GPIO 23 (pin 16)   IN2 ← GPIO  6 (pin 31)
  IN3 ← GPIO 24 (pin 18)   IN3 ← GPIO 13 (pin 33)
  IN4 ← GPIO 25 (pin 22)   IN4 ← GPIO 19 (pin 35)

  ENA ──────────────────────────────────────────┐
  ENB (both boards) ────────────────────────────┼── GPIO 12 (pin 32) PWM
  (same for second L298N) ─────────────────────┘

  GND (both L298N) ───────────────────────────── Pi GND (e.g. pin 6, 9, 14, 20, 25, 30, 34, 39)
```

## Motor direction logic (per channel)

| IN1 | IN2 | Motor 1      | IN3 | IN4 | Motor 2      |
|-----|-----|--------------|-----|-----|---------------|
| 1   | 0   | Forward      | 1   | 0   | Forward       |
| 0   | 1   | Backward     | 0   | 1   | Backward      |
| 0   | 0   | Stop         | 0   | 0   | Stop          |

- **Forward:** all IN1=1, IN2=0, IN3=1, IN4=0 on both boards.
- **Backward:** all IN1=0, IN2=1, IN3=0, IN4=1 on both boards.
- **Turn right:** left side forward (IN1=1, IN2=0), right side backward (IN3=0, IN4=1).
- **Turn left:** left side backward (IN1=0, IN2=1), right side forward (IN3=1, IN4=0).
- **Stop:** speed = 0 (PWM duty 0); direction pins can be 0,0.

## Power

- **L298N:** 12 V (or motor voltage) and GND from external PSU. Do **not** power motors from the Pi.
- **Pi:** 5 V from USB or official PSU. GND must be common with L298N GND.
- **Servo:** 5 V (from Pi or external) and GND; signal to Pi PWM pin.

## Summary table (for config)

| Option / Pin  | BCM | Role                    |
|---------------|-----|-------------------------|
| GpioFrontIn1  | 22  | Front left  (IN1)       |
| GpioFrontIn2  | 23  | Front left  (IN2)       |
| GpioFrontIn3  | 24  | Front right (IN3)       |
| GpioFrontIn4  | 25  | Front right (IN4)       |
| GpioRearIn1   | 5   | Rear left   (IN1)       |
| GpioRearIn2   | 6   | Rear left   (IN2)       |
| GpioRearIn3   | 13  | Rear right  (IN3)       |
| GpioRearIn4   | 19  | Rear right  (IN4)       |
| Speed         | PWM | PwmChip/PwmChannel      |
| Camera        | PWM | ServoPwmChip/ServoPwmChannel |

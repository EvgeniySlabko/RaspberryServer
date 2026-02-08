import { useEffect, useRef, useState } from 'react';
import {
  Box,
  Checkbox,
  FormControlLabel,
  IconButton,
  Paper,
  Slider,
  Stack,
  StackProps,
  Typography,
} from '@mui/material';
import ArrowUpward from '@mui/icons-material/ArrowUpward';
import ArrowDownward from '@mui/icons-material/ArrowDownward';
import ArrowBack from '@mui/icons-material/ArrowBack';
import ArrowForward from '@mui/icons-material/ArrowForward';
import { config } from './config';
import type { Direction, MoveMessage, RotateMessage } from './types/messages';

export default function Controller({ ...props }: StackProps) {
  const wsRef = useRef<WebSocket | null>(null);
  const [angle, setAngle] = useState(0);
  const [gyroEnabled, setGyroEnabled] = useState(false);

  useEffect(() => {
    const ws = new WebSocket(config.wsUrl);
    wsRef.current = ws;
    return () => {
      ws.close();
      wsRef.current = null;
    };
  }, []);

  const sendCommand = (direction: Direction) => {
    if (wsRef.current?.readyState === WebSocket.OPEN) {
      const message: MoveMessage = { type: 'move', direction };
      wsRef.current.send(JSON.stringify(message));
    }
  };

  const sendAngle = (value: number) => {
    if (wsRef.current?.readyState === WebSocket.OPEN) {
      const message: RotateMessage = { type: 'rotate', angle: value };
      wsRef.current.send(JSON.stringify(message));
    }
  };

  const applyAngle = (value: number) => {
    const rounded = Math.round(value / 5) * 5;
    setAngle(rounded);
    sendAngle(rounded);
  };

  const handleAngleChange = (_: unknown, value: number) => {
    applyAngle(value);
  };

  const handleGyroToggle = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const next = event.target.checked;
    if (!next) {
      setGyroEnabled(false);
      return;
    }

    const deviceOrientationEvent =
      typeof DeviceOrientationEvent === 'undefined' ? undefined : DeviceOrientationEvent;
    if (!deviceOrientationEvent) {
      setGyroEnabled(false);
      return;
    }

    const requestPermission = (deviceOrientationEvent as unknown as {
      requestPermission?: () => Promise<'granted' | 'denied'>;
    }).requestPermission;

    if (requestPermission) {
      const result = await requestPermission();
      if (result !== 'granted') return;
    }

    setGyroEnabled(true);
  };

  useEffect(() => {
    if (!gyroEnabled) return;

    const onOrientation = (event: DeviceOrientationEvent) => {
      const gamma = (event.gamma ?? 0) * -2;
      const clamped = Math.max(-45, Math.min(45, gamma));
      const mapped = (clamped / 45) * 90;
      applyAngle(mapped);
    };

    window.addEventListener('deviceorientation', onOrientation);
    return () => window.removeEventListener('deviceorientation', onOrientation);
  }, [gyroEnabled]);

  return (
    <Stack {...props} direction="column">
      <Paper elevation={2}>
        <Stack alignItems="center" spacing={1}>
          <IconButton
            color="primary"
            size="large"
            sx={{ m: 0 }}
            onClick={() => sendCommand('forward')}
            aria-label="Forward"
          >
            <ArrowUpward fontSize="large" />
          </IconButton>
          <Stack direction="row" spacing={0.5} alignItems="center">
            <IconButton
              color="primary"
              size="large"
              onClick={() => sendCommand('left')}
              aria-label="Left"
            >
              <ArrowBack fontSize="large" />
            </IconButton>
            <Box sx={{ width: 48, height: 48 }} />
            <IconButton
              color="primary"
              size="large"
              onClick={() => sendCommand('right')}
              aria-label="Right"
            >
              <ArrowForward fontSize="large" />
            </IconButton>
          </Stack>
          <IconButton
            color="primary"
            size="large"
            onClick={() => sendCommand('backward')}
            aria-label="Backward"
          >
            <ArrowDownward fontSize="large" />
          </IconButton>
          <FormControlLabel
            sx={{ px: 1 }}
            control={<Checkbox checked={gyroEnabled} onChange={handleGyroToggle} />}
            label="Gyro control"
          />
          <Box sx={{ width: 180, px: 1, pb: 1 }}>
            <Typography variant="caption" color="text.secondary">
              Servo angle
            </Typography>
            <Slider
              value={angle}
              min={-90}
              max={90}
              step={5}
              valueLabelDisplay="auto"
              onChange={handleAngleChange}
            />
          </Box>
        </Stack>
      </Paper>
    </Stack>
  );
}

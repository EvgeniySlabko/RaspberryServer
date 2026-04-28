import { useCallback, useEffect, useRef, useState } from 'react';
import { Box, IconButton, Paper, Slider, Typography, useMediaQuery } from '@mui/material';
import ArrowUpwardIcon from '@mui/icons-material/ArrowUpward';
import ArrowDownwardIcon from '@mui/icons-material/ArrowDownward';
import RotateLeftIcon from '@mui/icons-material/RotateLeft';
import RotateRightIcon from '@mui/icons-material/RotateRight';
import VideocamIcon from '@mui/icons-material/Videocam';
import FilterCenterFocusIcon from '@mui/icons-material/FilterCenterFocus';
import SpeedIcon from '@mui/icons-material/Speed';
import HeightIcon from '@mui/icons-material/Height';
import { config } from './config';
import TurnLeftIcon from '@mui/icons-material/TurnLeft';
import TurnRightIcon from '@mui/icons-material/TurnRight';
import type { CameraTiltMessage, DriveDirection, DriveMessage, RotateMessage, SetSpeedMessage, YawDirection, YawMessage } from './types/messages';

const BTN = 60;

const btnSx = {
  width: BTN,
  height: BTN,
  borderRadius: '16px',
  bgcolor: 'background.paper',
  border: '1px solid',
  borderColor: 'divider',
  color: 'text.primary',
  boxShadow: 2,
  '&:active, &.pressed': {
    bgcolor: 'primary.dark',
    color: '#fff',
    borderColor: 'primary.dark',
    transform: 'scale(.92)',
    boxShadow: '0 0 16px rgba(66,165,245,.35)',
  },
};

export default function Controller() {
  const wsRef = useRef<WebSocket | null>(null);
  const [cameraAngle, setCameraAngle] = useState(0);
  const [cameraTilt, setCameraTilt] = useState(0);
  const [speed, setSpeed] = useState(30);
  const landscape = useMediaQuery('(orientation: landscape)');

  useEffect(() => {
    const ws = new WebSocket(config.wsUrl);
    wsRef.current = ws;
    return () => { ws.close(); wsRef.current = null; };
  }, []);

  const send = useCallback((msg: object) => {
    if (wsRef.current?.readyState === WebSocket.OPEN)
      wsRef.current.send(JSON.stringify(msg));
  }, []);

  const sendDrive = useCallback((direction: DriveDirection) => {
    send({ type: 'drive', direction } satisfies DriveMessage);
  }, [send]);

  const sendCamera = useCallback((angle: number) => {
    send({ type: 'rotate', angle } satisfies RotateMessage);
  }, [send]);

  const sendSpeed = useCallback((value: number) => {
    send({ type: 'setSpeed', speed: value } satisfies SetSpeedMessage);
  }, [send]);

  const sendYaw = useCallback((direction: YawDirection) => {
    send({ type: 'yaw', direction } satisfies YawMessage);
  }, [send]);

  const sendTilt = useCallback((angle: number) => {
    send({ type: 'tilt', angle } satisfies CameraTiltMessage);
  }, [send]);

  const handleCameraChange = (_: unknown, v: number | number[]) => {
    const angle = v as number;
    setCameraAngle(angle);
    sendCamera(angle);
  };

  const handleCenterCamera = () => {
    setCameraAngle(0);
    sendCamera(0);
  };

  const handleTiltChange = (_: unknown, v: number | number[]) => {
    const angle = v as number;
    setCameraTilt(angle);
    sendTilt(angle);
  };

  const handleCenterTilt = () => {
    setCameraTilt(0);
    sendTilt(0);
  };

  const handleSpeedChange = (_: unknown, v: number | number[]) => {
    const val = v as number;
    setSpeed(val);
    sendSpeed(val);
  };

  const driveHandlers = (dir: DriveDirection) => ({
    onPointerDown: () => sendDrive(dir),
    onPointerUp: () => sendDrive('stop'),
    onPointerLeave: () => sendDrive('stop'),
    onPointerCancel: () => sendDrive('stop'),
  });

  const cameraStrip = (
    <Paper elevation={1} sx={{ display: 'flex', alignItems: 'center', gap: 1, px: 1.5, py: 0.5, borderRadius: 2 }}>
      <VideocamIcon sx={{ color: 'secondary.main', fontSize: 20 }} />
      <Slider
        value={cameraAngle}
        min={-90}
        max={90}
        onChange={handleCameraChange}
        color="secondary"
        size="small"
        sx={{ flex: 1, mx: 1 }}
      />
      <Typography variant="caption" sx={{ color: 'secondary.main', minWidth: 32, textAlign: 'center', fontVariantNumeric: 'tabular-nums' }}>
        {cameraAngle}°
      </Typography>
      <IconButton size="small" onClick={handleCenterCamera} sx={{ color: 'secondary.main' }}>
        <FilterCenterFocusIcon fontSize="small" />
      </IconButton>
    </Paper>
  );

  const tiltStrip = (
    <Paper elevation={1} sx={{ display: 'flex', alignItems: 'center', gap: 1, px: 1.5, py: 0.5, borderRadius: 2 }}>
      <HeightIcon sx={{ color: 'secondary.main', fontSize: 20 }} />
      <Slider
        value={cameraTilt}
        min={-90}
        max={90}
        onChange={handleTiltChange}
        color="secondary"
        size="small"
        sx={{ flex: 1, mx: 1 }}
      />
      <Typography variant="caption" sx={{ color: 'secondary.main', minWidth: 32, textAlign: 'center', fontVariantNumeric: 'tabular-nums' }}>
        {cameraTilt}°
      </Typography>
      <IconButton size="small" onClick={handleCenterTilt} sx={{ color: 'secondary.main' }}>
        <FilterCenterFocusIcon fontSize="small" />
      </IconButton>
    </Paper>
  );

  const speedStrip = (
    <Paper elevation={1} sx={{ display: 'flex', alignItems: 'center', gap: 1, px: 1.5, py: 0.5, borderRadius: 2 }}>
      <SpeedIcon sx={{ color: 'primary.main', fontSize: 20 }} />
      <Slider
        value={speed}
        min={10}
        max={100}
        step={5}
        onChange={handleSpeedChange}
        size="small"
        sx={{ flex: 1, mx: 1 }}
      />
      <Typography variant="caption" sx={{ color: 'primary.main', minWidth: 36, textAlign: 'right', fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>
        {speed}%
      </Typography>
    </Paper>
  );

  const driveButtons = (
    <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 0.5 }}>
      <Typography variant="overline" color="text.disabled" sx={{ letterSpacing: 1.5, fontSize: 10 }}>Drive</Typography>
      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.75 }}>
        <IconButton sx={btnSx} {...driveHandlers('forward')}><ArrowUpwardIcon /></IconButton>
        <IconButton sx={btnSx} {...driveHandlers('backward')}><ArrowDownwardIcon /></IconButton>
      </Box>
    </Box>
  );

  const rotateButtons = (
    <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 0.5 }}>
      <Typography variant="overline" color="text.disabled" sx={{ letterSpacing: 1.5, fontSize: 10 }}>Rotate</Typography>
      <Box sx={{ display: 'flex', gap: 1 }}>
        <IconButton sx={btnSx} {...driveHandlers('left')}><RotateLeftIcon /></IconButton>
        <IconButton sx={btnSx} {...driveHandlers('right')}><RotateRightIcon /></IconButton>
      </Box>
    </Box>
  );

  const yawButtons = (
    <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 0.5 }}>
      <Typography variant="overline" color="text.disabled" sx={{ letterSpacing: 1.5, fontSize: 10 }}>Yaw</Typography>
      <Box sx={{ display: 'flex', gap: 1 }}>
        <IconButton
          sx={btnSx}
          onPointerDown={() => sendYaw('left')}
          onPointerUp={() => sendDrive('stop')}
          onPointerLeave={() => sendDrive('stop')}
          onPointerCancel={() => sendDrive('stop')}
        >
          <TurnLeftIcon />
        </IconButton>
        <IconButton
          sx={btnSx}
          onPointerDown={() => sendYaw('right')}
          onPointerUp={() => sendDrive('stop')}
          onPointerLeave={() => sendDrive('stop')}
          onPointerCancel={() => sendDrive('stop')}
        >
          <TurnRightIcon />
        </IconButton>
      </Box>
    </Box>
  );

  if (landscape) {
    return (
      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
        {cameraStrip}
        {tiltStrip}
        {speedStrip}
        <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', px: 4 }}>
          {driveButtons}
          {rotateButtons}
        </Box>
      </Box>
    );
  }

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
      {cameraStrip}
      {tiltStrip}
      {speedStrip}
      <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-around', py: 1 }}>
        {driveButtons}
        {rotateButtons}
      </Box>
    </Box>
  );
}

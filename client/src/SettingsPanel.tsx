import { useEffect, useState } from 'react';
import {
  Box,
  Chip,
  Drawer,
  IconButton,
  Paper,
  Slider,
  Typography,
} from '@mui/material';
import SettingsIcon from '@mui/icons-material/Settings';
import CloseIcon from '@mui/icons-material/Close';
import HighQualityIcon from '@mui/icons-material/HighQuality';
import SpeedIcon from '@mui/icons-material/Speed';
import MonitorHeartIcon from '@mui/icons-material/MonitorHeart';
import ThermostatIcon from '@mui/icons-material/Thermostat';
import BoltIcon from '@mui/icons-material/Bolt';
import TimerIcon from '@mui/icons-material/Timer';
import WarningAmberIcon from '@mui/icons-material/WarningAmber';
import { getCameraSettings, putCameraSettings, getSystemHealth, parseThrottled, type SystemHealthDto } from './api';

const DRAWER_WIDTH = 280;
const QUALITY_MIN = 1;
const QUALITY_MAX = 80;
const FPS_MIN = 1;
const FPS_MAX = 30;
const HEALTH_POLL_MS = 3000;

function formatUptime(seconds: number): string {
  const h = Math.floor(seconds / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  const s = Math.floor(seconds % 60);
  return h > 0 ? `${h}h ${m}m ${s}s` : m > 0 ? `${m}m ${s}s` : `${s}s`;
}

export default function SettingsPanel() {
  const [open, setOpen] = useState(false);
  const [quality, setQuality] = useState(20);
  const [fps, setFps] = useState(20);
  const [health, setHealth] = useState<SystemHealthDto | null>(null);

  useEffect(() => {
    if (!open) return;
    getCameraSettings().then(data => {
      setQuality(data.quality ?? 20);
      setFps(data.fps ?? 20);
    });
    const poll = () => getSystemHealth().then(setHealth).catch(() => {});
    poll();
    const id = setInterval(poll, HEALTH_POLL_MS);
    return () => clearInterval(id);
  }, [open]);

  const handleQualityChange = (_: unknown, value: number | number[]) => {
    const v = value as number;
    setQuality(v);
    putCameraSettings(v, fps);
  };

  const handleFpsChange = (_: unknown, value: number | number[]) => {
    const v = value as number;
    setFps(v);
    putCameraSettings(quality, v);
  };

  const throttle = health ? parseThrottled(health.throttled) : null;
  const tempMatch = health?.temperature.match(/([\d.]+)/);
  const tempC = tempMatch ? parseFloat(tempMatch[1]) : null;

  return (
    <>
      <Drawer
        variant="temporary"
        anchor="left"
        open={open}
        onClose={() => setOpen(false)}
        sx={{
          '& .MuiDrawer-paper': {
            width: DRAWER_WIDTH,
            bgcolor: 'background.default',
            borderRight: '1px solid',
            borderColor: 'divider',
          },
        }}
      >
        <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', px: 2, py: 1.5 }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
            <SettingsIcon sx={{ color: 'primary.main', fontSize: 20 }} />
            <Typography variant="subtitle1" fontWeight={600}>Settings</Typography>
          </Box>
          <IconButton size="small" onClick={() => setOpen(false)} sx={{ color: 'text.secondary' }}>
            <CloseIcon fontSize="small" />
          </IconButton>
        </Box>

        <Box sx={{ px: 2, pb: 3, display: 'flex', flexDirection: 'column', gap: 2, overflowY: 'auto' }}>
          {/* Camera */}
          <Paper elevation={1} sx={{ p: 2, borderRadius: 2 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1.5 }}>
              <HighQualityIcon sx={{ color: 'secondary.main', fontSize: 18 }} />
              <Typography variant="body2" color="text.secondary">Video quality</Typography>
              <Typography variant="body2" sx={{ ml: 'auto', color: 'secondary.main', fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>
                {quality}%
              </Typography>
            </Box>
            <Slider
              value={quality}
              min={QUALITY_MIN}
              max={QUALITY_MAX}
              valueLabelDisplay="auto"
              valueLabelFormat={(v) => `${v}%`}
              onChange={handleQualityChange}
              color="secondary"
              size="small"
            />
          </Paper>

          <Paper elevation={1} sx={{ p: 2, borderRadius: 2 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1.5 }}>
              <SpeedIcon sx={{ color: 'primary.main', fontSize: 18 }} />
              <Typography variant="body2" color="text.secondary">FPS</Typography>
              <Typography variant="body2" sx={{ ml: 'auto', color: 'primary.main', fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>
                {fps}
              </Typography>
            </Box>
            <Slider
              value={fps}
              min={FPS_MIN}
              max={FPS_MAX}
              valueLabelDisplay="auto"
              valueLabelFormat={(v) => `${v}`}
              onChange={handleFpsChange}
              size="small"
            />
          </Paper>

          {/* System Health */}
          <Paper elevation={1} sx={{ p: 2, borderRadius: 2 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1.5 }}>
              <MonitorHeartIcon sx={{ color: 'info.main', fontSize: 18 }} />
              <Typography variant="body2" color="text.secondary">System Health</Typography>
            </Box>

            {health ? (
              <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <HealthRow
                  icon={<ThermostatIcon sx={{ fontSize: 16 }} />}
                  label="CPU Temp"
                  value={tempC != null ? `${tempC.toFixed(1)}°C` : '—'}
                  color={tempC != null && tempC > 70 ? 'error.main' : tempC != null && tempC > 55 ? 'warning.main' : 'success.main'}
                />
                <HealthRow
                  icon={<TimerIcon sx={{ fontSize: 16 }} />}
                  label="Uptime"
                  value={formatUptime(health.uptimeSeconds)}
                  color="text.secondary"
                />
                <HealthRow
                  icon={<BoltIcon sx={{ fontSize: 16 }} />}
                  label="Undervoltage"
                  value={health.undervoltageCount > 0 ? `${health.undervoltageCount} events` : 'None'}
                  color={health.undervoltageCount > 0 ? 'error.main' : 'success.main'}
                />

                {throttle && (
                  <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, mt: 0.5 }}>
                    {throttle.undervoltageNow && <Chip label="Under-voltage!" size="small" color="error" icon={<WarningAmberIcon />} />}
                    {throttle.throttledNow && <Chip label="Throttled!" size="small" color="error" icon={<WarningAmberIcon />} />}
                    {throttle.cappedNow && <Chip label="Freq capped" size="small" color="warning" icon={<WarningAmberIcon />} />}
                    {!throttle.undervoltageNow && !throttle.throttledNow && !throttle.cappedNow && (
                      <Chip label="Power OK" size="small" color="success" />
                    )}
                    {throttle.undervoltageOccurred && !throttle.undervoltageNow && (
                      <Chip label="UV occurred" size="small" color="warning" variant="outlined" />
                    )}
                    {throttle.throttledOccurred && !throttle.throttledNow && (
                      <Chip label="Was throttled" size="small" color="warning" variant="outlined" />
                    )}
                  </Box>
                )}
              </Box>
            ) : (
              <Typography variant="caption" color="text.disabled">Loading...</Typography>
            )}
          </Paper>
        </Box>
      </Drawer>

      {!open && (
        <IconButton
          onClick={() => setOpen(true)}
          sx={{
            position: 'fixed',
            left: 8,
            top: 8,
            zIndex: (t) => t.zIndex.drawer + 1,
            bgcolor: 'background.paper',
            border: '1px solid',
            borderColor: 'divider',
            boxShadow: 2,
            '&:hover': { bgcolor: 'action.hover' },
          }}
        >
          <SettingsIcon sx={{ fontSize: 20 }} />
        </IconButton>
      )}
    </>
  );
}

function HealthRow({ icon, label, value, color }: { icon: React.ReactNode; label: string; value: string; color: string }) {
  return (
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
      <Box sx={{ color: 'text.disabled', display: 'flex' }}>{icon}</Box>
      <Typography variant="caption" color="text.secondary" sx={{ flex: 1 }}>{label}</Typography>
      <Typography variant="caption" sx={{ color, fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>{value}</Typography>
    </Box>
  );
}

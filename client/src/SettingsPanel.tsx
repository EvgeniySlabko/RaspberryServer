import { useCallback, useEffect, useState } from 'react';
import {
  Drawer,
  IconButton,
  Slider,
  Stack,
  Typography,
} from '@mui/material';
import ChevronLeft from '@mui/icons-material/ChevronLeft';
import ChevronRight from '@mui/icons-material/ChevronRight';
import { getCameraSettings, putCameraSettings } from './api';

const DRAWER_WIDTH = 240;
const QUALITY_MIN = 1;
const QUALITY_MAX = 80;
const FPS_MIN = 1;
const FPS_MAX = 30;

export default function SettingsPanel() {
  const [open, setOpen] = useState(false);
  const [quality, setQuality] = useState(20);
  const [fps, setFps] = useState(20);

  const loadSettings = async () => {
    const data = await getCameraSettings();
    setQuality(data.quality ?? 20);
    setFps(data.fps ?? 20);
  };

  useEffect(() => {
    if (open) loadSettings();
  }, [open]);

  const handleQualityChange = (_: unknown, value: number) => {
    setQuality(value);
    putCameraSettings(value, fps).then();
  };

  const handleFpsChange = (_: unknown, value: number) => {
    setFps(value);
    putCameraSettings(quality, value).then();
  };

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
            boxSizing: 'border-box',
            
          },
        }}
      >
        <Stack direction="row" alignItems="center" justifyContent="flex-end" sx={{ p: 1 }}>
          <IconButton onClick={() => setOpen(false)} aria-label="Close panel">
            <ChevronLeft />
          </IconButton>
        </Stack>
        <Stack spacing={2} sx={{ px: 2, pb: 2 }}>
          <Typography variant="subtitle2" color="text.secondary">
            Video quality
          </Typography>
          <Slider
            value={quality}
            min={QUALITY_MIN}
            max={QUALITY_MAX}
            valueLabelDisplay="auto"
            valueLabelFormat={(v) => `${v}%`}
            onChange={handleQualityChange}
            marks={[
              { value: QUALITY_MIN, label: QUALITY_MIN },
              { value: QUALITY_MAX, label: QUALITY_MAX },
            ]}
          />
          <Typography variant="subtitle2" color="text.secondary" pt={2}>
            FPS
          </Typography>
          <Slider
            value={fps}
            min={FPS_MIN}
            max={FPS_MAX}
            valueLabelDisplay="auto"
            valueLabelFormat={(v) => `${v}`}
            onChange={handleFpsChange}
            marks={[
              { value: FPS_MIN, label: FPS_MIN },
              { value: FPS_MAX, label: FPS_MAX },
            ]}
          />
        </Stack>
      </Drawer>
      {!open && (
        <IconButton
          onClick={() => setOpen(true)}
          aria-label="Open settings panel"
          sx={{ position: 'fixed', left: 0, top: 0, zIndex: (t) => t.zIndex.drawer + 1 }}
        >
          <ChevronRight />
        </IconButton>
      )}
    </>
  );
}

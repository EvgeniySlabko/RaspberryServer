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
const QUALITY_MAX = 100;
const PUT_DEBOUNCE_MS = 300;

export default function SettingsPanel() {
  const [open, setOpen] = useState(false);
  const [quality, setQuality] = useState(20);
  const [putTimeout, setPutTimeout] = useState<ReturnType<typeof setTimeout> | null>(null);

  const loadSettings = useCallback(async () => {
    try {
      const data = await getCameraSettings();
      setQuality(data.quality ?? 20);
    } catch {
      // keep default
    }
  }, []);

  useEffect(() => {
    if (open) loadSettings();
  }, [open, loadSettings]);

  const putQuality = useCallback((value: number) => {
    if (putTimeout) clearTimeout(putTimeout);
    const t = setTimeout(async () => {
      try {
        await putCameraSettings(value);
      } catch {
      }
      setPutTimeout(null);
    }, PUT_DEBOUNCE_MS);
    setPutTimeout(t);
  }, [putTimeout]);

  const handleQualityChange = useCallback(
    (_: unknown, value: number | number[]) => {
      const v = typeof value === 'number' ? value : value[0];
      setQuality(v);
      putQuality(v);
    },
    [putQuality]
  );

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
              { value: QUALITY_MIN, label: '1' },
              { value: QUALITY_MAX, label: '100' },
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

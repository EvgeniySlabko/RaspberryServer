import { Box } from '@mui/material';
import Camera from './camera';
import Controller from './controller';
import SettingsPanel from './SettingsPanel';

export default function App() {
  return (
    <>
      <SettingsPanel />
      <Box sx={{
        height: '100dvh',
        width: '100%',
        display: 'flex',
        flexDirection: 'column',
        overflow: 'hidden',
        p: 1,
        gap: 1,
      }}>
        <Box sx={{ flex: '1 1 0', minHeight: 0, minWidth: 0 }}>
          <Camera />
        </Box>
        <Box sx={{ flexShrink: 0 }}>
          <Controller />
        </Box>
      </Box>
    </>
  );
}

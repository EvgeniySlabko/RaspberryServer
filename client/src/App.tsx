import { Container, Stack, Typography } from '@mui/material';
import Camera from './camera';
import Controller from './controller';
import SettingsPanel from './SettingsPanel';

function App() {
  return (
    <>
      <SettingsPanel />
      <Container maxWidth="md">
        <Stack direction="column" spacing={2}>
          <Typography textAlign="center" variant="h5" component="h1">
            Cat tracker
          </Typography>
          <Camera />
          <Controller />
        </Stack>
      </Container>
    </>
  );
}

export default App;

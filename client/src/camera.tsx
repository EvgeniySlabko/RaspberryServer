import { useState } from 'react';
import { Box, CircularProgress, Paper, Stack, StackProps, Typography } from '@mui/material';
import { config } from './config';

export default function Camera({ ...props }: StackProps) {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(false);

  const streamUrl = config.streamUrl;

  return (
    <Stack {...props} direction="column" spacing={2}>
      <Paper
        elevation={2}
        sx={{
          overflow: 'hidden',
          aspectRatio: '4/3',
          maxWidth: '100%',
          mx: 'auto',
          bgcolor: 'grey.900',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          position: 'relative',
        }}
      >
        {error && (
          <Typography
            color="error"
            sx={{
              position: 'absolute',
              p: 2,
              textAlign: 'center',
              zIndex: 1,
            }}
          >
            Failed to connect to video stream. Check that the API is running ({config.apiUrl}) and the camera is available.
          </Typography>
        )}
        {loading && !error && (
          <CircularProgress
            sx={{ position: 'absolute', zIndex: 1 }}
            color="primary"
          />
        )}
        <Box
          component="img"
          src={streamUrl}
          onLoad={() => {
            setLoading(false);
            setError(false);
          }}
          onError={() => {
            setLoading(false);
            setError(true);
          }}
          sx={{
            maxWidth: '100%',
            maxHeight: '100%',
            objectFit: 'contain',
            display: error ? 'none' : 'block',
          }}
        />
      </Paper>
    </Stack>
  );
}

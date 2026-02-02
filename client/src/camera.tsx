import { useEffect, useState } from 'react';
import { Box, CircularProgress, Paper, Stack, StackProps, Typography } from '@mui/material';
import { config } from './config';

const RETRY_DELAY_MS = 2000;
const RETRY_INTERVAL_MS = 5000;
const WATCHDOG_INTERVAL_MS = 30000;

export default function Camera({ ...props }: StackProps) {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(false);
  const [retryKey, setRetryKey] = useState(0);

  const streamUrl = config.streamUrl + (retryKey > 0 ? `?t=${retryKey}` : '');

  const doRetry = () => {
    setError(false);
    setLoading(true);
    setRetryKey((k) => k + 1);
  };

  useEffect(() => {
    if (!error) return;
    const firstRetry = window.setTimeout(doRetry, RETRY_DELAY_MS);
    const interval = window.setInterval(doRetry, RETRY_INTERVAL_MS);
    return () => {
      window.clearTimeout(firstRetry);
      window.clearInterval(interval);
    };
  }, [error]);

  useEffect(() => {
    if (loading || error) return;
    const watchdog = window.setInterval(() => {
      setLoading(true);
      setRetryKey((k) => k + 1);
    }, WATCHDOG_INTERVAL_MS);
    return () => window.clearInterval(watchdog);
  }, [loading, error]);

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
            Video signal lost. Reconnecting automatically…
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
          key={retryKey}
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

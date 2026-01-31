import { useEffect, useRef } from 'react';
import {
  Box,
  IconButton,
  Paper,
  Stack,
  StackProps,
} from '@mui/material';
import ArrowUpward from '@mui/icons-material/ArrowUpward';
import ArrowDownward from '@mui/icons-material/ArrowDownward';
import ArrowBack from '@mui/icons-material/ArrowBack';
import ArrowForward from '@mui/icons-material/ArrowForward';
import { config } from './config';

const COMMANDS = {
  forward: 'forward',
  backward: 'backward',
  left: 'left',
  right: 'right',
} as const;

export default function Controller({ ...props }: StackProps) {
  const wsRef = useRef<WebSocket | null>(null);

  useEffect(() => {
    const ws = new WebSocket(config.wsUrl);
    wsRef.current = ws;
    return () => {
      ws.close();
      wsRef.current = null;
    };
  }, []);

  const sendCommand = (command: string) => {
    if (wsRef.current?.readyState === WebSocket.OPEN) {
      wsRef.current.send(JSON.stringify({ command }));
    }
  };

  return (
    <Stack {...props} direction="column">
      <Paper elevation={2}>
        <Stack alignItems="center" spacing={0.5}>
          <IconButton
            color="primary"
            size="large"
            sx={{ m: 0 }}
            onClick={() => sendCommand(COMMANDS.forward)}
            aria-label="Forward"
          >
            <ArrowUpward fontSize="large" />
          </IconButton>
          <Stack direction="row" spacing={0.5} alignItems="center">
            <IconButton
              color="primary"
              size="large"
              onClick={() => sendCommand(COMMANDS.left)}
              aria-label="Left"
            >
              <ArrowBack fontSize="large" />
            </IconButton>
            <Box sx={{ width: 48, height: 48 }} />
            <IconButton
              color="primary"
              size="large"
              onClick={() => sendCommand(COMMANDS.right)}
              aria-label="Right"
            >
              <ArrowForward fontSize="large" />
            </IconButton>
          </Stack>
          <IconButton
            color="primary"
            size="large"
            onClick={() => sendCommand(COMMANDS.backward)}
            aria-label="Backward"
          >
            <ArrowDownward fontSize="large" />
          </IconButton>
        </Stack>
      </Paper>
    </Stack>
  );
}

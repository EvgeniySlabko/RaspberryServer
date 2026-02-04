export type MessageType = 'move' | 'rotate';

export type Direction = 'forward' | 'backward' | 'left' | 'right';

export interface MessageBase {
  type: MessageType;
}

export interface MoveMessage extends MessageBase {
  type: 'move';
  direction: Direction;
}

export interface RotateMessage extends MessageBase {
  type: 'rotate';
  angle: number;
}

export type ControlMessage = MoveMessage | RotateMessage;

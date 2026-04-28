export type MessageType = 'move' | 'rotate' | 'setSpeed' | 'setSteer' | 'drive' | 'yaw' | 'tilt';

export type Direction = 'forward' | 'backward' | 'left' | 'right';
export type DriveDirection = 'stop' | 'forward' | 'backward' | 'left' | 'right';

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

export interface SetSpeedMessage extends MessageBase {
  type: 'setSpeed';
  speed: number;
}

export interface SetSteerMessage extends MessageBase {
  type: 'setSteer';
  turnSpeed: number;
}

export interface DriveMessage extends MessageBase {
  type: 'drive';
  direction: DriveDirection;
}

export type YawDirection = 'left' | 'right';

export interface YawMessage extends MessageBase {
  type: 'yaw';
  direction: YawDirection;
}

export interface CameraTiltMessage extends MessageBase {
  type: 'tilt';
  angle: number;
}

export type ControlMessage = MoveMessage | RotateMessage | SetSpeedMessage | SetSteerMessage | DriveMessage | YawMessage | CameraTiltMessage;

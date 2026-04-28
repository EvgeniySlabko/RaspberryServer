namespace RaspberryServer.Models.WebSocket.Messages;

public enum MessageType
{
    Move,
    Rotate,
    SetSpeed,
    SetSteer,
    Drive,
    Yaw,
    Tilt
}
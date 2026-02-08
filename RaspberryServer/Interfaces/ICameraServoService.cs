namespace RaspberryServer.Interfaces;

public interface ICameraServoService
{
    void MoveRight();
    void MoveLeft();
    void Center();
    void SetAngle(int angle);
}

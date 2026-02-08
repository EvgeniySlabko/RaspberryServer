using OpenCvSharp;

namespace RaspberryServer.Interfaces;

public interface ICaptureService
{
    /// <summary>
    /// Reads a frame into the given Mat. Must be used instead of capture.Read() so all reads are serialized (VideoCapture is not thread-safe).
    /// Returns false if capture is null or read failed.
    /// </summary>
    bool ReadFrame(Mat mat);
}

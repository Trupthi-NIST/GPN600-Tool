namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// Read-only view of the key state held by DeviceManager. Lets a module check
    /// prerequisites (e.g. "is Kwp loaded?") without exposing the private key material.
    /// Implemented by DeviceManager.
    /// </summary>
    public interface IReadOnlyKeyState
    {
        bool HasKe { get; }
        bool HasKwa { get; }
        bool HasKwp { get; }
        bool HasEncryptedPinBlock { get; }
    }
}

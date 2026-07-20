namespace ChisakiPet.App.Desktop;

public sealed record MonitorWorkArea(
    string DeviceName,
    double Left,
    double Top,
    double Width,
    double Height,
    bool IsPrimary,
    double DpiScale = 1.0);

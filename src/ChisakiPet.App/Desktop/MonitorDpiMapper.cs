namespace ChisakiPet.App.Desktop;

public static class MonitorDpiMapper
{
    public static double ToDip(int physicalPixels, uint dpi) => physicalPixels * 96d / dpi;
}

public static class PhysicalMonitorMapper
{
    public static MonitorWorkArea Create(string name, double left, double top, double width, double height, bool primary, double dpiScale) =>
        new(name, left, top, width, height, primary, dpiScale);
}

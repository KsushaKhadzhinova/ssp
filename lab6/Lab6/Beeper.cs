namespace IoTDeviceSimulator;

// Гудок: Console.Beep работает только в Windows, поэтому всегда дублируем текстом
public static class Beeper
{
    public static void Beep(int times, string reason)
    {
        for (int i = 0; i < times; i++)
        {
            try { if (OperatingSystem.IsWindows()) Console.Beep(1000, 200); } catch { /* нет динамика */ }
            Thread.Sleep(120);
        }
        Console.WriteLine($"🔔 ГУДОК x{times}: {reason}");
    }
}

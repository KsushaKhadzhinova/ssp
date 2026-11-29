namespace IoTDeviceSimulator;

// Данные одного измерения (как в методичке): температура, влажность, время и метаданные среды
public class SensorData
{
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public DateTime Timestamp { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

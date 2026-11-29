namespace IoTDeviceSimulator;

// Простой датчик из первой части методички (Задание 1): базовая температура + шум + внешние факторы
public class SimpleSensor
{
    private readonly Random _random = new();
    private readonly double _baseTemperature = 22.0;
    private readonly double _noiseAmplitude = 3.0;
    public bool DoorOpen, AcOn, HeaterOn;
    public int PeopleCount;

    public SensorData ReadData()
    {
        double noise = (_random.NextDouble() * 2 - 1) * _noiseAmplitude;      // шум
        double temperature = _baseTemperature + noise;
        double humidity = 60 + (temperature - _baseTemperature) * 2 + (_random.NextDouble() * 2 - 1) * 5; // корреляция T<->H
        if (DoorOpen) temperature += 3.0;
        if (AcOn) temperature -= 2.0;
        if (HeaterOn) temperature += 4.0;
        temperature += PeopleCount * 0.5;
        return new SensorData
        {
            Temperature = Math.Round(temperature, 2),
            Humidity = Math.Round(humidity, 1),
            Timestamp = DateTime.UtcNow,
            Metadata = new() { ["doorOpen"] = DoorOpen, ["acOn"] = AcOn, ["heaterOn"] = HeaterOn, ["peopleCount"] = PeopleCount }
        };
    }
}

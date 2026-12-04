namespace IoTDeviceSimulator;

// Симулятор датчика из Задания 3 методички + новый параметр среды: освещение (пункт 3 списка ЗАДАНИЕ)
public class EnvironmentAwareSensor
{
    private readonly Random _random = new();   // генератор шума
    private double _temperature = 22.0;   // текущая температура (состояние сохраняется между чтениями)
    private double _humidity = 60.0;   // текущая влажность
    private DateTime _lastUpdate = DateTime.UtcNow;   // время прошлого чтения

    // Внешние факторы
    private bool _isDoorOpen = false;
    private bool _isHeaterOn = false;
    private bool _isAirConditionerOn = false;
    private bool _isLightOn = false;          // НОВОЕ: освещение
    private int _peopleCount = 0;

    // Для автоматического режима: подменяет "шаг времени" (минуты за одно чтение)
    public double? FixedDeltaMinutes { get; set; }

    public SensorData ReadData()   // одно измерение
    {
        var now = DateTime.UtcNow;   // текущее время
        double deltaMinutes = FixedDeltaMinutes ?? (now - _lastUpdate).TotalMinutes;   // сколько минут прошло (или подменное значение)
        _lastUpdate = now;   // запомнить время
        if (deltaMinutes > 5) deltaMinutes = 0.1;   // ограничиваем дельту при паузах

        double tempChange = 0.0, humidityChange = 0.0;   // накопители изменений за этот шаг

        // 1. Открытая дверь: тянем к уличной температуре
        if (_isDoorOpen)
        {
            double outsideTemp = 15.0 + (_random.NextDouble() * 2 - 1) * 3.0;
            tempChange += (outsideTemp - _temperature) * 0.02 * deltaMinutes;
            humidityChange += (40 - _humidity) * 0.01 * deltaMinutes;
        }
        // Обогреватель
        if (_isHeaterOn) { tempChange += 2.0 * deltaMinutes; humidityChange -= 0.5 * deltaMinutes; }
        // Кондиционер
        if (_isAirConditionerOn) { tempChange -= 1.5 * deltaMinutes; humidityChange += 0.3 * deltaMinutes; }
        // НОВОЕ: освещение немного греет и сушит воздух
        if (_isLightOn) { tempChange += 0.3 * deltaMinutes; humidityChange -= 0.1 * deltaMinutes; }
        // Люди
        tempChange += _peopleCount * 0.08 * deltaMinutes;
        humidityChange += _peopleCount * 0.05 * deltaMinutes;

        // 2. Дрейф к комнатной температуре, если воздействий нет
        if (!_isDoorOpen && !_isHeaterOn && !_isAirConditionerOn && !_isLightOn && _peopleCount == 0)
        {
            tempChange += (22.0 - _temperature) * 0.005 * deltaMinutes;
            humidityChange += (60.0 - _humidity) * 0.003 * deltaMinutes;
        }

        // 3. Суточные колебания (синусоида)
        double dailyCycle = 5.0 * Math.Sin(2 * Math.PI * (now.Hour + now.Minute / 60.0) / 24.0);
        tempChange += (dailyCycle - (_temperature - 22)) * 0.001 * deltaMinutes;

        // 4. Случайный шум
        double noise = (_random.NextDouble() * 2 - 1) * 0.3;
        tempChange += noise * deltaMinutes;
        humidityChange += (_random.NextDouble() * 2 - 1) * 0.2 * deltaMinutes;

        // 5-6. Применяем и ограничиваем
        _temperature += tempChange;   // применить изменение температуры
        _humidity += humidityChange;   // применить изменение влажности
        _temperature = Math.Clamp(_temperature, -10, 45);   // не выходить за -10..45
        _humidity = Math.Clamp(_humidity, 15, 95);   // не выходить за 15..95

        return new SensorData   // результат измерения
        {
            Temperature = Math.Round(_temperature, 2),
            Humidity = Math.Round(_humidity, 1),
            Timestamp = now,
            Metadata = new()
            {
                ["isDoorOpen"] = _isDoorOpen,
                ["isHeaterOn"] = _isHeaterOn,
                ["isAirConditionerOn"] = _isAirConditionerOn,
                ["isLightOn"] = _isLightOn,
                ["peopleCount"] = _peopleCount,
                ["deltaMinutes"] = Math.Round(deltaMinutes, 2)
            }
        };
    }

    // Методы управления средой
    public void OpenDoor() { _isDoorOpen = true; Console.WriteLine("🚪 Дверь ОТКРЫТА"); }
    public void CloseDoor() { _isDoorOpen = false; Console.WriteLine("🚪 Дверь ЗАКРЫТА"); }
    public void TurnOnHeater() { _isHeaterOn = true; Console.WriteLine("🔥 Обогреватель ВКЛЮЧЕН"); }
    public void TurnOffHeater() { _isHeaterOn = false; Console.WriteLine("🔥 Обогреватель ВЫКЛЮЧЕН"); }
    public void TurnOnAC() { _isAirConditionerOn = true; Console.WriteLine("❄️ Кондиционер ВКЛЮЧЕН"); }
    public void TurnOffAC() { _isAirConditionerOn = false; Console.WriteLine("❄️ Кондиционер ВЫКЛЮЧЕН"); }
    public void TurnOnLight() { _isLightOn = true; Console.WriteLine("💡 Свет ВКЛЮЧЕН"); }
    public void TurnOffLight() { _isLightOn = false; Console.WriteLine("💡 Свет ВЫКЛЮЧЕН"); }
    public void AddPerson() { _peopleCount++; Console.WriteLine($"🧑 Добавлен человек. Всего: {_peopleCount}"); }
    public void RemovePerson() { if (_peopleCount > 0) _peopleCount--; Console.WriteLine($"🧑 Удален человек. Всего: {_peopleCount}"); }
}

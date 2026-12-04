using System.Globalization;   // CultureInfo: числа с точкой независимо от языка системы
using System.Text.Json;   // JSON: сериализация и разбор

namespace IoTDeviceSimulator;   // общее пространство имён проекта

// Лабораторная работа 6. IoT-симулятор датчика + MQTT.
// Режимы: task1 | mqtt | sim [auto] | extra [auto]
class Program   // точка входа программы
{
    private const string MQTT_BROKER = "test.mosquitto.org";   // публичный тестовый брокер (методичка)
    private const int MQTT_PORT = 1883;                         // 1883 - без TLS
    private const string DEVICE_ID = "simulated_device_001";
    // Уникальный топик, чтобы не смешиваться с чужими сообщениями на публичном брокере
    private static readonly string MQTT_TOPIC = "iot/devices/simulated/" + Guid.NewGuid().ToString("N")[..8] + "/data";

    private static readonly JsonSerializerOptions _json = new() { WriteIndented = false, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };   // настройки JSON: в одну строку, имена в camelCase
    private static readonly string OutDir = Path.Combine(AppContext.BaseDirectory, "out");   // папка результатов рядом с exe

    static async Task Main(string[] args)   // async: внутри можно ждать операции сети через await
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Directory.CreateDirectory(OutDir);   // создать папку, если её нет
        string mode = args.Length > 0 ? args[0] : "sim";   // первое слово после -- это режим; по умолчанию sim
        bool auto = args.Contains("auto");   // есть ли слово auto (работа без ввода)
        switch (mode)
        {
            case "task1": Task1(); break;
            case "mqtt": await Task2(auto); break;
            case "sim": await Task3(auto); break;
            case "extra": await Extra(auto); break;
            default: Console.WriteLine("Режимы: task1 | mqtt | sim [auto] | extra [auto]"); break;
        }
    }

    // ---------------- Задание 1: строка состояния -> текстовый файл ----------------
    static void Task1()
    {
        Console.WriteLine("=== Задание 1: сохранить строку состояния в файл ===");
        var sensor = new SimpleSensor();   // объект простого датчика
        string file = Path.Combine(OutDir, "sensor_line.txt");
        File.WriteAllText(file, "");   // очистить файл перед записью
        for (int i = 0; i < 5; i++)   // пять измерений
        {
            var d = sensor.ReadData();   // снять показания
            // Эта строка - то, что отправляется на облачный сервер
            string line = $"[{d.Timestamp:HH:mm:ss}] Температура: {d.Temperature:F1}°C, Влажность: {d.Humidity}%";
            File.AppendAllText(file, line + Environment.NewLine);   // дописать строку в конец файла
            Console.WriteLine(line);
            if (i == 2) sensor.PeopleCount = 3;   // люди повышают температуру
        }
        Console.WriteLine($"Сохранено в {file}");
    }

    // ---------------- Задание 2: базовый MQTT-клиент (код методички) ----------------
    static async Task Task2(bool auto)
    {
        Console.WriteLine("🌡️ MQTT Client Test (v3.x)");
        Console.WriteLine("============================");
        string dllPath = Path.Combine(AppContext.BaseDirectory, "MQTTnet.dll");
        Console.WriteLine(File.Exists(dllPath) ? $"✅ DLL найдена: {dllPath}" : $"❌ DLL НЕ найдена: {dllPath}");

        var mqtt = new MqttHelper();   // наша обёртка над MQTT-клиентом
        mqtt.Received += msg => Console.WriteLine($"📩 Получено: {msg}");   // подписка на событие: что делать с пришедшим сообщением
        if (!await mqtt.ConnectAsync("broker.hivemq.com", 1883, "TestClient_" + Guid.NewGuid().ToString()[..6])) return;   // подключиться; не вышло - выйти
        Console.WriteLine("🔗 Соединение установлено");
        string topic = "test/topic/" + Guid.NewGuid().ToString("N")[..6];
        await mqtt.SubscribeAsync(topic);   // подписаться на топик
        Console.WriteLine($"📬 Подписались на {topic}");
        // Эксперимент 1: отправляем несколько сообщений и наблюдаем обмен
        for (int i = 1; i <= 3; i++)
        {
            await mqtt.PublishAsync(topic, $"Hello from MQTTnet 3.x! #{i} {DateTime.Now:HH:mm:ss}");   // отправить сообщение в топик
            Console.WriteLine("📤 Сообщение отправлено");
            await Task.Delay(500);   // пауза 0,5 с без блокировки потока
        }
        if (auto) await Task.Delay(1500);
        else { Console.WriteLine("\nНажмите Enter для выхода..."); Console.ReadLine(); }
        await mqtt.DisconnectAsync();   // отключиться от брокера
        Console.WriteLine("🔌 Отключено");
    }

    // ---------------- Задание 3 + ЗАДАНИЕ 1-4 ----------------
    static async Task Task3(bool auto)
    {
        Console.WriteLine("🌡️ IoT Simulator v1.0");
        Console.WriteLine("========================================");
        if (!auto)
        {
            Console.WriteLine("Управление средой: door | heater | ac | light | add | remove | status | exit");
        }
        var sensor = new EnvironmentAwareSensor();
        if (auto) sensor.FixedDeltaMinutes = 0.6;      // ускоренное "время" в авто-режиме

        var points = new List<double>();                // ЗАДАНИЕ 4: 20 точек, полученных ОТ СЕРВЕРА
        var times = new List<string>();
        var mqtt = new MqttHelper();   // наша обёртка над MQTT-клиентом
        bool connected = await mqtt.ConnectAsync(MQTT_BROKER, MQTT_PORT, DEVICE_ID + "_" + Guid.NewGuid().ToString("N")[..4]);
        if (connected)
        {
            mqtt.Received += json =>   // подписка на событие: что делать с пришедшим сообщением
            {
                lock (points)   // обработчик работает в другом потоке - защищаем список
                {
                    if (points.Count >= 20) return;   // нужно ровно 20 точек
                    using var doc = JsonDocument.Parse(json);   // разобрать полученный JSON
                    points.Add(doc.RootElement.GetProperty("temperature").GetDouble());   // взять поле temperature
                    times.Add(DateTime.Parse(doc.RootElement.GetProperty("timestamp").GetString()!, CultureInfo.InvariantCulture,   // взять время и перевести в местное
                        DateTimeStyles.AdjustToUniversal).ToLocalTime().ToString("HH:mm:ss"));
                }
            };
            await mqtt.SubscribeAsync(MQTT_TOPIC);   // подписаться на СВОЙ топик, чтобы получить данные обратно от сервера
        }

        if (!auto) _ = Task.Run(() => ProcessCommands(sensor));   // команды с клавиатуры читаются параллельно основному циклу

        string logFile = Path.Combine(OutDir, "sensor_data.log");     // ЗАДАНИЕ 2: вывод данных в файл
        File.WriteAllText(logFile, "");
        bool belowAlerted = false;                                    // ЗАДАНИЕ 1: гудок при T < 22
        int cycle = 0, sent = 0, errors = 0, statCycles = 0;   // счётчики: цикл, отправлено, ошибки, циклы для статистики
        var lastStatsTime = DateTime.UtcNow;   // когда последний раз печатали статистику

        while (true)   // бесконечный цикл
        {
            try
            {
                // Если соединение было и пропало - попытка переподключения (как в методичке)
                if (mqtt.Client != null && !mqtt.Client.IsConnected)
                {
                    Console.WriteLine("⚠️ MQTT не подключен. Попытка переподключения...");
                    try { await mqtt.ReconnectAsync(); } catch { /* игнорируем ошибки переподключения */ }
                }
                if (auto) RunScript(sensor, cycle);
                var s = sensor.ReadData();   // новое измерение
                var telemetry = new   // анонимный объект с данными для отправки
                {
                    deviceId = DEVICE_ID,
                    temperature = s.Temperature,
                    humidity = s.Humidity,
                    timestamp = s.Timestamp.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    metadata = s.Metadata
                };
                string jsonPayload = JsonSerializer.Serialize(telemetry, _json);   // объект -> строка JSON

                if (connected && await mqtt.PublishAsync(MQTT_TOPIC, jsonPayload)) sent++;   // отправить; при успехе увеличить счётчик
                else if (connected) errors++;   // связь есть, но отправка не удалась
                else // автономный режим: "сервером" считаем локальную копию
                {
                    lock (points) if (points.Count < 20) { points.Add(s.Temperature); times.Add(s.Timestamp.ToLocalTime().ToString("HH:mm:ss")); }   // обработчик работает в другом потоке - защищаем список
                }

                // ЗАДАНИЕ 1: как только температура падает ниже 22 - гудок (один раз на пересечение)
                if (s.Temperature < 22.0 && !belowAlerted) { Beeper.Beep(1, $"температура {s.Temperature:F1}°C ниже 22"); belowAlerted = true; }
                else if (s.Temperature >= 22.0) belowAlerted = false;   // температура вернулась выше порога - гудок снова разрешён

                // Консольный вывод + запись в файл
                string line = $"[{DateTime.Now:HH:mm:ss}] T={s.Temperature:F1}°C H={s.Humidity:F1}% " +
                              $"люди={s.Metadata!["peopleCount"]} дверь={(((bool)s.Metadata["isDoorOpen"]) ? "откр" : "закр")} " +
                              $"обогр={(((bool)s.Metadata["isHeaterOn"]) ? "вкл" : "выкл")} конд={(((bool)s.Metadata["isAirConditionerOn"]) ? "вкл" : "выкл")} " +
                              $"свет={(((bool)s.Metadata["isLightOn"]) ? "вкл" : "выкл")}";
                Console.Write($"📊 [{DateTime.Now:HH:mm:ss}] "); DrawTemperatureChart(s.Temperature);
                Console.WriteLine(" " + line);
                File.AppendAllText(logFile, line + Environment.NewLine);

                // Статистика каждые 30 секунд (как в методичке)
                if ((DateTime.UtcNow - lastStatsTime).TotalSeconds >= 30)
                {
                    Console.WriteLine($"\n📈 Статистика за 30 сек: Отправлено {sent} сообщений, ошибок: {errors}, циклов: {statCycles}\n");
                    sent = 0; errors = 0; statCycles = 0; lastStatsTime = DateTime.UtcNow;
                }
                statCycles++;
                cycle++;
                int have; lock (points) have = points.Count;   // обработчик работает в другом потоке - защищаем список
                if (have >= 20 && auto) break;   // в авто-режиме заканчиваем после 20 точек
                await Task.Delay(auto ? 350 : 2000);   // пауза между измерениями
            }
            catch (Exception ex)   // любая ошибка не останавливает симулятор
            {
                Console.WriteLine($"❌ Критическая ошибка: {ex.Message}");
                errors++;
                await Task.Delay(1000);
            }
        }

        // ЗАДАНИЕ 4: 20 точек -> файл и график
        lock (points)   // обработчик работает в другом потоке - защищаем список
        {
            File.WriteAllLines(Path.Combine(OutDir, "points20.csv"),
                new[] { "n;time;temperature" }.Concat(points.Select((p, i) => $"{i + 1};{times[i]};{p.ToString("F2", CultureInfo.InvariantCulture)}")));
            Chart.SaveSvg(Path.Combine(OutDir, "chart20.svg"), points, times, "IoT: температура (20 точек, полученных от сервера)");
        }
        Console.WriteLine($"\n📈 Отправлено: {sent}, ошибок: {errors}. Файлы: points20.csv, chart20.svg, sensor_data.log в {OutDir}");
        await mqtt.DisconnectAsync();   // отключиться от брокера
    }

    // Сценарий внешних воздействий для авто-режима (имитация команд пользователя)
    static void RunScript(EnvironmentAwareSensor s, int cycle)
    {
        switch (cycle)
        {
            case 2: s.OpenDoor(); break;
            case 5: s.CloseDoor(); s.TurnOnAC(); break;       // кондиционер -> температура упадёт ниже 22
            case 11: s.TurnOffAC(); s.TurnOnHeater(); break;
            case 15: s.TurnOnLight(); s.AddPerson(); break;
            case 18: s.TurnOffHeater(); break;
        }
    }

    static void DrawTemperatureChart(double temperature, double min = -10, double max = 40)   // полоска-индикатор температуры в консоли
    {
        int width = 40;
        int position = Math.Clamp((int)((temperature - min) / (max - min) * width), 0, width);   // позиция маркера 0..40
        Console.Write("[");
        Console.Write(new string('░', position));
        Console.ForegroundColor = temperature switch   // цвет зависит от температуры (switch-выражение)
        {
            > 30 => ConsoleColor.Red, > 25 => ConsoleColor.Yellow, > 15 => ConsoleColor.Green, > 5 => ConsoleColor.Cyan, _ => ConsoleColor.Blue
        };
        Console.Write("█");
        Console.ResetColor();   // вернуть обычный цвет
        Console.Write(new string('░', width - position));
        Console.WriteLine($"] {temperature:F1}°C");
    }

    static void ProcessCommands(EnvironmentAwareSensor sensor)   // разбор команд пользователя
    {
        while (true)   // бесконечный цикл
        {
            var input = Console.ReadLine()?.ToLower().Trim();   // прочитать команду, в нижний регистр, без пробелов
            if (string.IsNullOrEmpty(input)) continue;
            switch (input)
            {
                case "door": Console.Write("open/close: "); if (Console.ReadLine()?.Trim() == "open") sensor.OpenDoor(); else sensor.CloseDoor(); break;
                case "heater": Console.Write("on/off: "); if (Console.ReadLine()?.Trim() == "on") sensor.TurnOnHeater(); else sensor.TurnOffHeater(); break;
                case "ac": Console.Write("on/off: "); if (Console.ReadLine()?.Trim() == "on") sensor.TurnOnAC(); else sensor.TurnOffAC(); break;
                case "light": Console.Write("on/off: "); if (Console.ReadLine()?.Trim() == "on") sensor.TurnOnLight(); else sensor.TurnOffLight(); break;
                case "add": sensor.AddPerson(); break;
                case "remove": sensor.RemovePerson(); break;
                case "status":
                    var d = sensor.ReadData();   // снять показания
                    Console.WriteLine($"T={d.Temperature:F1}°C H={d.Humidity:F1}% люди={d.Metadata!["peopleCount"]}");
                    break;
                case "exit": Environment.Exit(0); break;   // завершить программу
                default: Console.WriteLine("Команды: door, heater, ac, light, add, remove, status, exit"); break;
            }
        }
    }

    // ---------------- ДОП. задание преподавателя ----------------
    // Температура в комнате 0..15 °C. Каждый входящий человек = 1 гудок, температура падает на 1 °C.
    // Когда температура достигает 10 °C - 2 гудка. Когда зашёл 15-й человек - тоже 2 гудка. + график температуры.
    static async Task Extra(bool auto)
    {
        Console.WriteLine("=== ДОП: комната 0..15 °C, вход людей, гудки, график ===");
        var rnd = new Random(1);   // зерно 1: одинаковые числа каждый запуск
        double temp = 15.0;   // старт - верх диапазона 0..15
        int people = 0;
        bool tenAlerted = false;   // двойной гудок на 10 градусах - только один раз
        var points = new List<double> { temp };
        var labels = new List<string> { "старт" };

        var mqtt = new MqttHelper();   // наша обёртка над MQTT-клиентом
        string topic = "iot/room/" + Guid.NewGuid().ToString("N")[..8];
        bool connected = await mqtt.ConnectAsync(MQTT_BROKER, MQTT_PORT, "room_" + Guid.NewGuid().ToString("N")[..4]);

        while (people < 15)   // пока не зашли 15 человек
        {
            if (!auto) { Console.Write("Enter - зайдёт следующий человек..."); Console.ReadLine(); }
            people++;   // зашёл ещё один
            temp = Math.Clamp(Math.Round(temp - 1.0 + (rnd.NextDouble() * 0.2 - 0.1), 2), 0, 15);   // падает на ~1 °C
            points.Add(temp); labels.Add($"{people} чел.");   // точка для графика
            Console.WriteLine($"🧑 Зашёл человек №{people}. Температура: {temp:F1}°C");
            Beeper.Beep(1, $"вошёл человек №{people}");   // один гудок на каждого вошедшего
            if (connected) await mqtt.PublishAsync(topic, JsonSerializer.Serialize(new { people, temperature = temp }, _json));
            if (temp <= 10.0 && !tenAlerted) { tenAlerted = true; Beeper.Beep(2, $"температура достигла {temp:F1}°C (порог 10)"); }   // порог 10 градусов - два гудка
            if (people == 15) Beeper.Beep(2, "зашёл 15-й человек");   // 15-й человек - два гудка
            await Task.Delay(auto ? 150 : 100);
        }

        File.WriteAllLines(Path.Combine(OutDir, "extra_temps.csv"),
            new[] { "step;temperature" }.Concat(points.Select((p, i) => $"{i};{p.ToString("F2", CultureInfo.InvariantCulture)}")));
        Chart.SaveSvg(Path.Combine(OutDir, "extra_chart.svg"), points, labels, "ДОП: температура в комнате при входе людей", 0, 15, markLine: 10);   // график с осью 0..15 и линией 10
        Console.WriteLine($"📈 График: {Path.Combine(OutDir, "extra_chart.svg")}");
        await mqtt.DisconnectAsync();   // отключиться от брокера
    }
}

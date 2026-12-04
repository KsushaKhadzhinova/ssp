using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Connecting;
using MQTTnet.Client.Disconnecting;
using MQTTnet.Client.Options;
using MQTTnet.Client.Publishing;
using MQTTnet.Client.Receiving;
using MQTTnet.Protocol;
using System.Text;

namespace IoTDeviceSimulator;

// Обёртка над MQTTnet 3.x: подключение, подписка и публикация (код из Заданий 2 и 3 методички)
public class MqttHelper
{
    public IMqttClient? Client;   // сам MQTT-клиент (? - может быть null)
    private IMqttClientOptions? _options;       // сохраняем параметры для переподключения
    public event Action<string>? Received;      // вызывается при получении сообщения от брокера

    public async Task<bool> ConnectAsync(string broker, int port, string clientId)
    {
        try
        {
            var factory = new MqttFactory();   // фабрика создаёт клиентов
            Client = factory.CreateMqttClient();   // новый клиент
            var options = new MqttClientOptionsBuilder()
                .WithTcpServer(broker, port)   // адрес и порт брокера
                .WithClientId(clientId)   // уникальное имя клиента на брокере
                .WithCleanSession()   // не хранить сессию после отключения
                .WithKeepAlivePeriod(TimeSpan.FromSeconds(60))   // Keep Alive: как часто клиент "пингует" брокер
                .Build();   // собрать объект настроек/сообщения

            _options = options;
            Client.ConnectedHandler = new MqttClientConnectedHandlerDelegate(e =>
                Console.WriteLine($"✅ Подключено к MQTT брокеру: {broker}"));
            Client.DisconnectedHandler = new MqttClientDisconnectedHandlerDelegate(e =>
                Console.WriteLine($"⚠️ Отключено от MQTT. Причина: {e.Reason}"));
            Client.ApplicationMessageReceivedHandler = new MqttApplicationMessageReceivedHandlerDelegate(e =>
                Received?.Invoke(Encoding.UTF8.GetString(e.ApplicationMessage.Payload)));

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));   // ждать подключения не дольше 10 секунд
            await Client.ConnectAsync(options, cts.Token);   // подключение
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка подключения к MQTT: {ex.Message}");
            Console.WriteLine("⚠️ Приложение продолжит работу в автономном режиме");
            Client = null;
            return false;
        }
    }

    // Переподключение (в MQTTnet 3.1.7 нет ReconnectAsync у интерфейса - повторно вызываем ConnectAsync)
    public Task ReconnectAsync() => Client!.ConnectAsync(_options!);

    public Task SubscribeAsync(string topic) =>
        Client!.SubscribeAsync(topic, MqttQualityOfServiceLevel.AtLeastOnce);   // QoS 1

    public async Task<bool> PublishAsync(string topic, string payload)
    {
        if (Client == null || !Client.IsConnected) return false;
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)   // в какой топик
            .WithPayload(Encoding.UTF8.GetBytes(payload))   // содержимое сообщения в байтах UTF-8
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)   // QoS 1: минимум один раз
            .WithRetainFlag(false)   // брокер не сохраняет последнее сообщение
            .Build();   // собрать объект настроек/сообщения
        var result = await Client.PublishAsync(message);   // отправка
        return result.ReasonCode == MqttClientPublishReasonCode.Success;
    }

    public async Task DisconnectAsync()
    {
        if (Client != null && Client.IsConnected) await Client.DisconnectAsync();
    }
}

// ТЕОРИЯ (подробно): производитель-потребитель.
// Производители кладут элементы в ограниченный буфер, потребители забирают. Нужно соблюдать три правила:
// не добавлять в полный буфер, не брать из пустого, не разрушать буфер при одновременном доступе.
// Решение: два семафора (свободные места и готовые элементы) и lock вокруг самого буфера.

namespace Lab5;

// Producer-Consumer: SemaphoreSlim (свободные/занятые места) + Mutex (доступ к буферу)
// Теория: ограниченный буфер: SemaphoreSlim считает свободные места и элементы, lock защищает критическую секцию.
public static class ProducerConsumer
{
    // Общий буфер (ограниченная очередь)
    private static Queue<int> _buffer = new Queue<int>();
    private static SemaphoreSlim _emptySlots = null!;
    private static SemaphoreSlim _filledSlots = null!;
    // Мьютекс для защиты доступа к буферу
    private static Mutex _mutex = new Mutex();
    // Флаг остановки потоков
    private static bool _isRunning = true;

    public static void Run(int bufferSize, int producers, int consumers)
    {
        _buffer = new Queue<int>();
        _emptySlots = new SemaphoreSlim(bufferSize, bufferSize);
        _filledSlots = new SemaphoreSlim(0, bufferSize);
        _isRunning = true;

        Console.WriteLine($"=== Producer-Consumer with Semaphore (буфер {bufferSize}, производителей {producers}, потребителей {consumers}) ===\n");

        var tasks = new List<Task>();
        for (int i = 1; i <= producers; i++) { int id = i; tasks.Add(Task.Run(() => Producer(id))); }
        for (int i = 1; i <= consumers; i++) { int id = i; tasks.Add(Task.Run(() => Consumer(id))); }

        // Работаем 5 секунд
        Thread.Sleep(5000);
        _isRunning = false;

        // Ждем завершения всех задач
        Task.WaitAll(tasks.ToArray());
        Console.WriteLine("\nВсе потоки завершены.");
    }

    // Метод производителя
    static async Task Producer(int id)
    {
        Random rand = new Random(id);
        while (_isRunning)
        {
            // Ждем, пока освободится место в буфере (тайм-аут 500 мс, чтобы после остановки поток мог выйти)
            if (!await _emptySlots.WaitAsync(500)) continue;
            // Захватываем мьютекс для безопасной работы с буфером
            _mutex.WaitOne();
            try
            {
                int item = rand.Next(1, 100);
                _buffer.Enqueue(item);
                Console.WriteLine($"[Producer {id}] Добавлен элемент: {item}. В буфере: {_buffer.Count} элементов.");
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
            // Увеличиваем счетчик занятых мест
            _filledSlots.Release();
            // Имитация времени на производство
            await Task.Delay(rand.Next(200, 600));
        }
        Console.WriteLine($"[Producer {id}] Завершен.");
    }

    // Метод потребителя
    static async Task Consumer(int id)
    {
        Random rand = new Random(id + 10);
        while (_isRunning)
        {
            // Ждем, пока появится хотя бы один элемент в буфере (с тайм-аутом по той же причине)
            if (!await _filledSlots.WaitAsync(500)) continue;
            // Захватываем мьютекс
            _mutex.WaitOne();
            int item;
            try
            {
                item = _buffer.Dequeue();
                Console.WriteLine($"[Consumer {id}] Извлечен элемент: {item}. В буфере: {_buffer.Count} элементов.");
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
            // Увеличиваем счетчик свободных мест
            _emptySlots.Release();
            // Имитация обработки данных
            await Task.Delay(rand.Next(300, 800));
        }
        Console.WriteLine($"[Consumer {id}] Завершен.");
    }
}

// Усложненное задание: в буфере хранятся объекты с полями (DataItem)
public class DataItem
{
    public int Id;
    public string Payload = "";
}

// Теория: то же с элементами-объектами DataItem.
public static class ProducerConsumerItems
{
    private static Queue<DataItem> _buffer = new Queue<DataItem>();
    private const int BufferSize = 5;
    private static SemaphoreSlim _emptySlots = new SemaphoreSlim(BufferSize, BufferSize);
    private static SemaphoreSlim _filledSlots = new SemaphoreSlim(0, BufferSize);
    private static Mutex _mutex = new Mutex();
    private static bool _isRunning = true;
    private static int _nextId = 0;

    public static void Run()
    {
        Console.WriteLine("=== Producer-Consumer: буфер хранит объекты DataItem ===\n");
        Task producer1 = Task.Run(() => Producer(1));
        Task producer2 = Task.Run(() => Producer(2));
        Task consumer1 = Task.Run(() => Consumer(1));
        Task consumer2 = Task.Run(() => Consumer(2));
        Task consumer3 = Task.Run(() => Consumer(3));

        Thread.Sleep(5000);
        _isRunning = false;
        Task.WaitAll(producer1, producer2, consumer1, consumer2, consumer3);
        Console.WriteLine("\nВсе потоки завершены.");
    }

    static async Task Producer(int id)
    {
        Random rand = new Random(id);
        while (_isRunning)
        {
            if (!await _emptySlots.WaitAsync(500)) continue;
            _mutex.WaitOne();
            try
            {
                var item = new DataItem { Id = Interlocked.Increment(ref _nextId), Payload = $"данные от производителя {id}" };
                _buffer.Enqueue(item);
                Console.WriteLine($"[Producer {id}] Добавлен DataItem {{ Id = {item.Id}, Payload = \"{item.Payload}\" }}. В буфере: {_buffer.Count}.");
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
            _filledSlots.Release();
            await Task.Delay(rand.Next(200, 600));
        }
        Console.WriteLine($"[Producer {id}] Завершен.");
    }

    static async Task Consumer(int id)
    {
        Random rand = new Random(id + 10);
        while (_isRunning)
        {
            if (!await _filledSlots.WaitAsync(500)) continue;
            _mutex.WaitOne();
            DataItem item;
            try
            {
                item = _buffer.Dequeue();
                Console.WriteLine($"[Consumer {id}] Извлечен DataItem {{ Id = {item.Id}, Payload = \"{item.Payload}\" }}. В буфере: {_buffer.Count}.");
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
            _emptySlots.Release();
            await Task.Delay(rand.Next(300, 800));
        }
        Console.WriteLine($"[Consumer {id}] Завершен.");
    }
}

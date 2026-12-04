// ТЕОРИЯ (подробно): параллельное программирование.
// Task - единица асинхронной работы поверх пула потоков. Parallel.For/ForEach делят итерации между ядрами, PLINQ - то же для запросов LINQ.
// Параллелизм выигрывает на тяжёлых независимых вычислениях; на коротких задачах накладные расходы могут сделать его медленнее.
// async/await освобождает поток на время ожидания ввода-вывода.

using System.Collections.Concurrent;   // пространство имён с Partitioner (разделитель данных) и потокобезопасными коллекциями
using System.Diagnostics;   // здесь лежит Stopwatch - секундомер

namespace Lab5;   // пространство имён проекта

// Часть 2: TPL, PLINQ, разделение данных
// Теория: часть 2: Task, Parallel.For/ForEach, PLINQ и async/await; параллелизм окупается на тяжёлых вычислениях.
public static class Part2   // static - объект класса не создаётся, методы вызываются через имя класса
{
    public static void Task1()   // Задание 1: сравнение последовательного и параллельных циклов
    {
        Console.WriteLine("=== ЗАДАНИЕ 1: ПАРАЛЛЕЛЬНЫЕ ЦИКЛЫ ===\n");   // заголовок; \n - пустая строка

        // Создание большого массива данных
        const int N = 10000000;   // N = 10 миллионов; const - значение нельзя изменить
        double[] data = new double[N];   // массив из N дробных чисел (куча)
        Random rand = new Random();   // генератор случайных чисел

        // Инициализация данных
        for (int i = 0; i < N; i++)   // обычный цикл заполнения массива
        {
            data[i] = rand.NextDouble() * 1000;   // NextDouble даёт [0;1), умножаем -> [0;1000)
        }

        // --- Последовательный цикл ---
        Stopwatch sw = Stopwatch.StartNew();   // запускаем секундомер
        double sumSeq = 0;   // накопитель суммы
        for (int i = 0; i < N; i++)   // последовательный цикл: один поток
        {
            sumSeq += Math.Sqrt(Math.Log(data[i] + 1));   // тяжёлая операция: ln(x+1), затем корень; +1 чтобы не было ln(0)
        }
        sw.Stop();   // останавливаем секундомер
        Console.WriteLine($"Последовательно: {sw.ElapsedMilliseconds} мс, Результат: {sumSeq:F2}");   // F2 - два знака после запятой

        // --- Параллельный цикл (Parallel.For) ---
        sw.Restart();   // сброс и новый старт секундомера
        double sumPar = 0;   // общая переменная для всех потоков
        object lockObj = new object();   // объект-замок для lock
        Parallel.For(0, N, i =>   // Parallel.For делит индексы 0..N-1 между потоками пула; i => - лямбда, тело итерации
        {
            double value = Math.Sqrt(Math.Log(data[i] + 1));   // вычисление вне замка - выполняется параллельно
            lock (lockObj)   // lock: внутрь блока одновременно входит только один поток
            {
                sumPar += value;   // критическая секция: без lock была бы гонка данных
            }
        });
        sw.Stop();
        Console.WriteLine($"Параллельно (с блокировкой): {sw.ElapsedMilliseconds} мс, Результат: {sumPar:F2}");   // параллельная версия с замком обычно МЕДЛЕННЕЕ: 10 млн захватов замка

        // --- Параллельный цикл с локальными для потока переменными (оптимизированный) ---
        sw.Restart();
        double sumParLocal = 0;   // итоговая сумма
        Parallel.For(0, N,   // перегрузка Parallel.For с локальными переменными потока
            () => 0.0, // Локальный инициализатор
            (i, state, local) => local + Math.Sqrt(Math.Log(data[i] + 1)), // Тело
            local => { lock (lockObj) { sumParLocal += local; } } // Агрегатор
        );
        sw.Stop();
        Console.WriteLine($"Параллельно (локальные переменные): {sw.ElapsedMilliseconds} мс, Результат: {sumParLocal:F2}");

        Console.WriteLine("\n=== Задание 1 Выполнено ===\n");
    }

    public static void Task2()   // Задание 2: Parallel.For/ForEach, отмена, локальные переменные, интерактивный поиск
    {
        Console.WriteLine("=== ЗАДАНИЕ 2: ПАРАЛЛЕЛЬНАЯ ОБРАБОТКА ДАННЫХ ===\n");

        // Генерация данных
        const int N = 10_000_000;   // _ в числе - только для читаемости
        int[] numbers = new int[N];   // массив целых
        Random rand = new Random();
        for (int i = 0; i < N; i++) numbers[i] = rand.Next(1, 1000);   // случайные числа 1..999 (верхняя граница не включается)

        // 1. Трансформация (Parallel.For)
        Console.WriteLine("--- Трансформация данных ---");
        double[] transformed = new double[N];   // результат трансформации
        Stopwatch sw = Stopwatch.StartNew();
        Parallel.For(0, N, i => transformed[i] = Math.Sqrt(Math.Pow(numbers[i], 2) + 1));   // каждая итерация пишет в СВОЮ ячейку - синхронизация не нужна; Pow(x,2) - квадрат
        sw.Stop();
        Console.WriteLine($"Время: {sw.ElapsedMilliseconds} мс");
        Console.WriteLine($"Пример: {transformed[0]:F2}, {transformed[1000]:F2}, {transformed[5000]:F2}\n");   // три примера значений по индексам 0, 1000, 5000

        // 2. Фильтрация (Parallel.ForEach с локальными переменными)
        Console.WriteLine("--- Фильтрация (>500 и кратные 7) ---");
        List<int> filtered = new List<int>();   // общий список; List не потокобезопасен
        object listLock = new object();   // замок для объединения списков
        var ranges = Enumerable.Range(0, N).Select(i => numbers[i]);   // ленивая последовательность значений массива (ничего не вычисляется до обхода)
        sw.Restart();
        Parallel.ForEach(ranges,   // Parallel.ForEach по элементам коллекции
            () => new List<int>(),   // localInit: у каждого потока свой пустой список
            (val, state, local) =>   // val - элемент, state - управление циклом, local - список потока
            {
                if (val > 500 && val % 7 == 0) local.Add(val);   // условие: больше 500 и делится на 7 без остатка (%)
                return local;   // возвращаем список потока для следующей итерации
            },
            local => { lock (listLock) filtered.AddRange(local); }   // localFinally: под замком переносим всё в общий список (AddRange)
        );
        sw.Stop();
        Console.WriteLine($"Найдено: {filtered.Count}, Время: {sw.ElapsedMilliseconds} мс");
        Console.WriteLine($"Примеры: {string.Join(", ", filtered.Take(5))}\n");   // Take(5) - первые пять; Join соединяет через запятую

            // 3. Поиск с отменой
        Console.WriteLine("--- Поиск с отменой ---");
        int[] targets = { 777, 999, 123 };   // три искомых числа
        bool[] found = new bool[targets.Length];   // флаги: найдено ли каждое
        int[] positions = new int[targets.Length];   // позиции найденных
        CancellationTokenSource cts = new CancellationTokenSource();   // источник токена отмены
        sw.Restart();
        try   // try: отмена выбрасывает исключение
        {
            Parallel.For(0, N, new ParallelOptions { CancellationToken = cts.Token }, (i, state) =>   // ParallelOptions передаёт токен; (i, state) - state позволяет прервать цикл
            {
                for (int j = 0; j < targets.Length; j++)   // проверяем все три цели
                {
                    if (!found[j] && numbers[i] == targets[j])   // первая проверка без замка (быстрая)
                    {
                        lock (found)   // замок на массиве found
                        {
                            if (!found[j])   // повторная проверка под замком (double-checked locking): другой поток мог успеть
                            {
                                found[j] = true;   // отмечаем находку
                                positions[j] = i;   // запоминаем позицию
                                Console.WriteLine($"✅ Найдено {targets[j]} на позиции {i}");
                                if (found.All(f => f)) { cts.Cancel(); state.Break(); return; }   // All - все ли true; Cancel отменяет цикл, Break просит не начинать итерации дальше i
                            }
                        }
                    }
                }
            });
        }
        catch (OperationCanceledException) { Console.WriteLine("✅ Все найдено!"); }   // перехват отмены: это ожидаемый, а не аварийный выход
        sw.Stop();
        Console.WriteLine($"Время поиска: {sw.ElapsedMilliseconds} мс\n");

        // 4. Сравнение производительности
        Console.WriteLine("--- Сравнение: блокировка vs локальные ---");
        long sumLock = 0, sumLocal = 0;   // long - 64-битные суммы
        object lockObj = new object();   // замок

        // С блокировкой
        sw.Restart();
        Parallel.For(0, N, i => { lock (lockObj) sumLock += numbers[i] * numbers[i]; });   // замок на каждой итерации - плохой вариант
        sw.Stop();
        Console.WriteLine($"С блокировкой: {sw.ElapsedMilliseconds} мс");

        // С локальными переменными
        sw.Restart();
        Parallel.For(0, N,   // хороший вариант: локальные суммы
            () => 0L,   // 0L - ноль типа long
            (i, state, local) => local + numbers[i] * numbers[i],   // копим в локальной сумме потока
            local => { lock (lockObj) sumLocal += local; }   // один замок на поток
        );
        sw.Stop();
        Console.WriteLine($"С локальными: {sw.ElapsedMilliseconds} мс");
        Console.WriteLine($"Результаты: {sumLock:N0} = {sumLocal:N0}\n");   // N0 - разделители разрядов; суммы должны совпасть

        // 5. Интерактивный поиск
        Console.WriteLine("=== Интерактивный поиск ===");
        Console.WriteLine("Введите число (или 'exit'):");
        while (true)   // бесконечный цикл ввода
        {
            Console.Write("> ");   // приглашение без перевода строки
            string? input = Console.ReadLine();   // string? - может быть null (конец ввода)
            if (input == null || input.ToLower() == "exit") break;   // выход по exit или концу ввода
            if (int.TryParse(input, out int search))   // TryParse: true, если введено целое число; результат в search
            {
                bool foundVal = false;   // нашли ли
                int pos = -1;   // позиция
                Parallel.For(0, N, (i, state) =>   // параллельный поиск
                {
                    if (numbers[i] == search) { pos = i; foundVal = true; state.Break(); }   // записать позицию и прервать: Break гарантирует, что все меньшие индексы будут проверены. Замечание: pos может остаться НЕ первым вхождением, т.к. запись без синхронизации
                });
                Console.WriteLine(foundVal ? $"✅ Найдено на позиции {pos}" : "❌ Не найдено");   // тернарный оператор: найдено или нет
            }
        }

        Console.WriteLine("\n=== Задание 2 Выполнено ===");
    }

    public static void Task3()   // Задание 3: LINQ против PLINQ
    {
        Console.WriteLine("=== ЗАДАНИЕ 3: PLINQ АНАЛИЗ ДАННЫХ ===\n");

        // Генерация большого набора данных
        const int N = 10000000;
        Random rand = new Random();
        var data = Enumerable.Range(0, N)   // создаём 10 млн чисел
            .Select(i => rand.NextDouble() * 1000)   // для каждого индекса - случайное число
            .ToList();   // ToList материализует список в памяти

        // --- Последовательный LINQ ---
        Stopwatch sw = Stopwatch.StartNew();
        var seqResult = data   // обычный LINQ (один поток)
            .Where(x => x > 500)   // Where - фильтр: только > 500
            .Select(x => Math.Sqrt(x))   // Select - преобразование: корень
            .Average();   // Average - агрегация: среднее
        sw.Stop();
        Console.WriteLine($"Последовательный LINQ: {sw.ElapsedMilliseconds} мс, Результат: {seqResult:F4}");

        // --- PLINQ (базовый) ---
        sw.Restart();
        var plinqResult = data   // PLINQ
            .AsParallel()   // AsParallel включает параллельное выполнение запроса
            .Where(x => x > 500)
            .Select(x => Math.Sqrt(x))
            .Average();
        sw.Stop();
        Console.WriteLine($"PLINQ (по умолчанию): {sw.ElapsedMilliseconds} мс, Результат: {plinqResult:F4}");

        // --- PLINQ со степенью параллелизма ---
        sw.Restart();
        var plinqResult2 = data
            .AsParallel()
            .WithDegreeOfParallelism(4)   // WithDegreeOfParallelism(4) - не более 4 задач
            .Where(x => x > 500)
            .Select(x => Math.Sqrt(x))
            .Average();
        sw.Stop();
        Console.WriteLine($"PLINQ (степень=4): {sw.ElapsedMilliseconds} мс, Результат: {plinqResult2:F4}");

        // --- PLINQ с сохранением порядка ---
        sw.Restart();
        var plinqOrdered = data
            .AsParallel()
            .AsOrdered()   // AsOrdered - сохранить исходный порядок (дороже)
            .Where(x => x > 500)
            .Select(x => x * 2)   // умножаем на 2
            .Take(5)   // первые 5 результатов
            .ToList();   // запускает запрос и собирает список
        sw.Stop();
        Console.WriteLine($"PLINQ (упорядоченный): {sw.ElapsedMilliseconds} мс");
        Console.WriteLine($"Первые 5 результатов: {string.Join(", ", plinqOrdered)}");

        Console.WriteLine("\n=== Задание 3 Выполнено ===\n");
    }

    public static void Task4()   // Задание 4: способы разделения данных и агрегации
    {
        Console.WriteLine("=== ЗАДАНИЕ 4: РАЗДЕЛЕНИЕ ДАННЫХ ===\n");

        const int N = 10000000;
        int[] data = new int[N];
        Random rand = new Random();
        for (int i = 0; i < N; i++)
        {
            data[i] = rand.Next(1, 100);   // числа 1..99
        }

        // --- Разделение на диапазоны (по умолчанию) ---
        Stopwatch sw = Stopwatch.StartNew();
        long sumRange = 0;
        Parallel.For(0, N, i =>   // Parallel.For по индексам
        {
            Interlocked.Add(ref sumRange, data[i]);   // Interlocked.Add - атомарное сложение без lock; но 10 млн атомарных операций дороги
        });
        sw.Stop();
        Console.WriteLine($"Разделение на диапазоны: {sw.ElapsedMilliseconds} мс, Сумма: {sumRange}");

        // --- Пользовательское разделение с Partitioner ---
        sw.Restart();
        long sumCustom = 0;
        var partitioner = Partitioner.Create(0, N, 100000);   // Partitioner.Create(0, N, 100000): диапазоны по 100 000 индексов
        Parallel.ForEach(partitioner, range =>   // один вызов делегата на целый диапазон
        {
            long localSum = 0;   // локальная сумма диапазона
            for (int i = range.Item1; i < range.Item2; i++)   // обычный быстрый цикл внутри диапазона; Item1 - начало, Item2 - конец (не включительно)
            {
                localSum += data[i];
            }
            Interlocked.Add(ref sumCustom, localSum);   // атомарно добавляем сумму диапазона (всего 100 раз)
        });
        sw.Stop();
        Console.WriteLine($"Пользовательское разделение: {sw.ElapsedMilliseconds} мс, Сумма: {sumCustom}");

        // --- Локальная для потока агрегация ---
        sw.Restart();
        long sumLocal = 0;
        Parallel.For(0, N,   // локальная агрегация
            () => 0L,
            (i, state, local) => local + data[i],   // тело без синхронизации
            local => Interlocked.Add(ref sumLocal, local)   // слияние атомарным сложением
        );
        sw.Stop();
        Console.WriteLine($"Локальная агрегация: {sw.ElapsedMilliseconds} мс, Сумма: {sumLocal}");

        Console.WriteLine("\n=== Задание 4 Выполнено ===\n");
    }

    // Симуляция функции обработки пикселя
    static double ProcessPixel(double pixel)   // имитация фильтра изображения: обработка одного пикселя
    {
        // Сложное вычисление, имитирующее фильтр изображения
        return Math.Sqrt(Math.Abs(Math.Sin(pixel) * Math.Cos(pixel) * 1000));   // |sin*cos*1000| под корнем - нагрузка на процессор
    }

    public static void Task5()   // Задание 5: обработка «изображения» четырьмя способами
    {
        Console.WriteLine("=== ЗАДАНИЕ 5: ПАРАЛЛЕЛЬНАЯ ОБРАБОТКА ИЗОБРАЖЕНИЙ ===\n");

        // Симуляция изображения как двумерного массива
        const int width = 2000;   // ширина
        const int height = 2000;   // высота -> 4 миллиона пикселей
        double[,] image = new double[height, width];   // двумерный массив [строка, столбец]
        double[,] result = new double[height, width];   // результат
        Random rand = new Random();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image[y, x] = rand.NextDouble();   // случайная яркость
            }
        }

        // --- Последовательная обработка ---
        Stopwatch sw = Stopwatch.StartNew();
        for (int y = 0; y < height; y++)   // последовательно: по строкам
        {
            for (int x = 0; x < width; x++)   // по столбцам
            {
                result[y, x] = ProcessPixel(image[y, x]);   // обработка пикселя
            }
        }
        sw.Stop();
        Console.WriteLine($"Последовательно: {sw.ElapsedMilliseconds} мс");

        // --- Параллельная обработка (по строкам) ---
        sw.Restart();
        Parallel.For(0, height, y =>   // параллелим только внешний цикл (по строкам)
        {
            for (int x = 0; x < width; x++)   // внутренний цикл обычный
            {
                result[y, x] = ProcessPixel(image[y, x]);
            }
        });
        sw.Stop();
        Console.WriteLine($"Параллельно (по строкам): {sw.ElapsedMilliseconds} мс");

        // --- Параллельная обработка с разделением ---
        sw.Restart();
        var partitioner = Partitioner.Create(0, height, 100);   // блоки по 100 строк
        Parallel.ForEach(partitioner, range =>   // по блокам
        {
            for (int y = range.Item1; y < range.Item2; y++)   // строки блока
            {
                for (int x = 0; x < width; x++)
                {
                    result[y, x] = ProcessPixel(image[y, x]);
                }
            }
        });
        sw.Stop();
        Console.WriteLine($"Параллельно (с разделением): {sw.ElapsedMilliseconds} мс");

        // --- Обработка с помощью PLINQ ---
        sw.Restart();
        var pixels = Enumerable.Range(0, height * width)   // все индексы пикселей одним рядом
            .AsParallel()   // параллельно
            .Select(i => ProcessPixel(image[i / width, i % width]))   // i / width - номер строки, i % width - номер столбца
            .ToArray();   // в массив; порядок элементов у ToArray не гарантирован без AsOrdered
        sw.Stop();
        Console.WriteLine($"PLINQ: {sw.ElapsedMilliseconds} мс");

        Console.WriteLine("\n=== Задание 5 Выполнено ===\n");
    }
}

// Вариант 2: параллельная фильтрация коллекций (PLINQ, пользовательские условия)
// Теория: вариантная задача: параллельная фильтрация данных по условию.
public static class Variant2   // ваш индивидуальный вариант 2
{
    // Условие, затратное по времени: проверка числа на простоту делением
    static bool IsPrime(int n)   // проверка простоты числа
    {
        if (n < 2) return false;   // 0, 1 и отрицательные - не простые
        for (int d = 2; (long)d * d <= n; d++)   // делители до корня из n; (long) защищает от переполнения
            if (n % d == 0) return false;   // нашёлся делитель - составное
        return true;   // делителей нет - простое
    }

    static readonly (string Name, Func<int, bool> Condition)[] Conditions =   // массив пар (название, условие); Func<int,bool> - делегат «число -> да/нет»
    {
        ("значение > 500000 и кратно 7", x => x > 500000 && x % 7 == 0),   // пользовательское условие 1 (лёгкое)
        ("значение простое", IsPrime),   // пользовательское условие 2 (тяжёлое) - здесь параллелизм выгоден
    };

    public static void Run()
    {
        Console.WriteLine("=== ВАРИАНТ 2: ПАРАЛЛЕЛЬНАЯ ФИЛЬТРАЦИЯ КОЛЛЕКЦИЙ ===\n");

        const int N = 2000000;
        Random rand = new Random(42);   // seed 42 - одинаковые данные при каждом запуске
        List<int> data = Enumerable.Range(0, N).Select(i => rand.Next(1, 1000000)).ToList();   // 2 000 000 чисел
        Console.WriteLine($"Коллекция: {N} чисел от 1 до 999999\n");

        foreach (var (name, condition) in Conditions)   // для каждого условия (разбор кортежа на name и condition)
        {
            Console.WriteLine($"--- Условие: {name} ---");
            Filter(data, condition);   // сравниваем четыре способа фильтрации
            Console.WriteLine();
        }

        Console.WriteLine("=== Вариант 2 Выполнен ===");
    }

    static void Filter(List<int> data, Func<int, bool> condition)   // метод фильтрации с замерами
    {
        // Последовательный LINQ
        Stopwatch sw = Stopwatch.StartNew();
        List<int> seq = data.Where(condition).ToList();   // обычный LINQ
        sw.Stop();
        Console.WriteLine($"LINQ:                     {sw.ElapsedMilliseconds,5} мс, найдено {seq.Count}");   // ,5 - ширина поля 5 символов

        // PLINQ: порядок результатов не гарантируется
        sw.Restart();
        List<int> plinq = data.AsParallel().Where(condition).ToList();   // PLINQ без сохранения порядка
        sw.Stop();
        Console.WriteLine($"PLINQ:                    {sw.ElapsedMilliseconds,5} мс, найдено {plinq.Count}");

        // PLINQ с сохранением порядка исходной коллекции
        sw.Restart();
        List<int> ordered = data.AsParallel().AsOrdered().Where(condition).ToList();   // PLINQ с сохранением порядка
        sw.Stop();
        Console.WriteLine($"PLINQ (AsOrdered):        {sw.ElapsedMilliseconds,5} мс, найдено {ordered.Count}");

        // Parallel.ForEach с локальными списками потоков
        sw.Restart();
        List<int> merged = new List<int>();   // общий результат
        object mergeLock = new object();   // замок слияния
        Parallel.ForEach(data,   // Parallel.ForEach с локальными списками
            () => new List<int>(),   // свой список у каждого потока
            (value, state, local) => { if (condition(value)) local.Add(value); return local; },   // подходит под условие - в свой список
            local => { lock (mergeLock) merged.AddRange(local); });   // слияние под замком
        sw.Stop();
        Console.WriteLine($"Parallel.ForEach:         {sw.ElapsedMilliseconds,5} мс, найдено {merged.Count}");

        Console.WriteLine($"Результаты LINQ и PLINQ (AsOrdered) совпадают: {seq.SequenceEqual(ordered)}");   // SequenceEqual - те же элементы в том же порядке
        Console.WriteLine($"Первые 5: {string.Join(", ", ordered.Take(5))}");   // первые пять найденных
    }
}

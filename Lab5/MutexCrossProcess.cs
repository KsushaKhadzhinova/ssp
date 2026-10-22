// ТЕОРИЯ (подробно): Mutex между процессами.
// Именованный Mutex виден всей операционной системе, поэтому второй запущенный экземпляр программы не получит его, пока первый не отпустит.
// Так делают защиту от двойного запуска. В отличие от lock, Mutex работает между процессами, но дороже.

namespace Lab5;

// Теория: именованный Mutex работает между процессами: второй экземпляр не получит его, пока первый не отпустит.
public static class MutexCrossProcess
{
    // Именованный Mutex для синхронизации между процессами
    public static void Run()
    {
        using (Mutex mutex = new Mutex(false, "Global\\MyAppMutex"))
        {
            Console.WriteLine("Попытка захвата глобального мьютекса...");
            if (mutex.WaitOne(TimeSpan.FromSeconds(3)))
            {
                try
                {
                    Console.WriteLine("Мьютекс захвачен. Программа выполняется.");
                    Console.WriteLine("Нажмите Enter для освобождения мьютекса...");
                    if (!Console.IsInputRedirected) Console.ReadLine(); else Thread.Sleep(10000);
                }
                finally
                {
                    mutex.ReleaseMutex();
                    Console.WriteLine("Мьютекс освобожден.");
                }
            }
            else
            {
                Console.WriteLine("Не удалось захватить мьютекс (возможно, уже запущен другой экземпляр).");
            }
        }
    }
}

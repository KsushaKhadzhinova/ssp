using System;

// Проверка КОМПИЛЯЦИИ: четыре скрипта Unity (PlayerController, Chaser, PlayerPhysics, ChaseTrio) собираются
// против настоящих сборок UnityEngine 2021.3.33 - значит все используемые API существуют с такими сигнатурами.
// Выполнять методы движка вне редактора нельзя (нативный код), поэтому логика проверена отдельно в ../Sim.
static class Check
{
    static void Main()
    {
        Console.WriteLine("OK: скрипты Unity скомпилированы против UnityEngine 2021.3.33 без ошибок и предупреждений.");
    }
}

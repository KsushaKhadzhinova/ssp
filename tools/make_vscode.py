"""Создаёт .vscode/tasks.json и launch.json в папках лаб, чтобы запускать режимы в VS Code кнопкой Run (F5)."""
import json, os

ROOT = "E:/ssp"
# лаба -> (проект, имя dll, режимы [(название, аргументы)])
DOTNET = {
    "lab6": ("Lab6", "Lab6", [("task1: строка в файл", ["task1"]), ("mqtt: клиент", ["mqtt", "auto"]),
                              ("sim: датчик (авто)", ["sim", "auto"]), ("sim: датчик (вручную)", ["sim"]),
                              ("extra: доп. задание (авто)", ["extra", "auto"]), ("extra: доп. задание (Enter)", ["extra"])]),
    "lab8": ("Lab8", "Lab8", [("simple 5: факториал", ["simple", "5"]), ("client: REST клиент", ["client"]),
                              ("demo: агенты", ["demo"]), ("main: задания A-D", ["main"])]),
    "lab9": ("Lab9", "Lab9", [("variant: вариант 3 (болезни)", ["variant"]), ("sentiment: пример", ["sentiment"]),
                              ("sample: образец data.csv", ["sample"])]),
    "lab11": ("Lab11", "Lab11", [("ml: цифры ML.NET", ["ml"]), ("bayes: наивный Байес", ["bayes"]), ("nn: нейросеть SGD/Adam", ["nn", "."])]),
}


def write(folder, name, obj):
    d = os.path.join(ROOT, folder, ".vscode")
    os.makedirs(d, exist_ok=True)
    with open(os.path.join(d, name), "w", encoding="utf-8") as f:
        json.dump(obj, f, ensure_ascii=False, indent=2)


for lab, (proj, dll, modes) in DOTNET.items():
    write(lab, "tasks.json", {"version": "2.0.0", "tasks": [{
        "label": "build", "type": "process", "command": "dotnet",
        "args": ["build", f"${{workspaceFolder}}/{proj}/{proj}.csproj", "-c", "Debug"],
        "group": {"kind": "build", "isDefault": True}, "problemMatcher": "$msCompile"}]})
    write(lab, "launch.json", {"version": "0.2.0", "configurations": [{
        "name": title, "type": "coreclr", "request": "launch", "preLaunchTask": "build",
        "program": f"${{workspaceFolder}}/{proj}/bin/Debug/net10.0/{dll}.dll", "args": args,
        "cwd": f"${{workspaceFolder}}/{proj}/bin/Debug/net10.0", "console": "integratedTerminal", "stopAtEntry": False}
        for title, args in modes]})

# lab10: проверка логики (Sim) и компиляции Unity-скриптов (Check)
write("lab10", "tasks.json", {"version": "2.0.0", "tasks": [
    {"label": "build-sim", "type": "process", "command": "dotnet", "args": ["build", "${workspaceFolder}/Sim/Sim.csproj"], "problemMatcher": "$msCompile"},
    {"label": "build-check", "type": "process", "command": "dotnet", "args": ["build", "${workspaceFolder}/Check/Check.csproj"], "problemMatcher": "$msCompile"}]})
write("lab10", "launch.json", {"version": "0.2.0", "configurations": [
    {"name": "Sim: преследователь (задание 2)", "type": "coreclr", "request": "launch", "preLaunchTask": "build-sim",
     "program": "${workspaceFolder}/Sim/bin/Debug/net10.0/Sim.dll", "args": ["chaser"], "cwd": "${workspaceFolder}/Sim", "console": "integratedTerminal"},
    {"name": "Sim: три объекта (доп.)", "type": "coreclr", "request": "launch", "preLaunchTask": "build-sim",
     "program": "${workspaceFolder}/Sim/bin/Debug/net10.0/Sim.dll", "args": ["trio", "${workspaceFolder}/out"], "cwd": "${workspaceFolder}/Sim", "console": "integratedTerminal"},
    {"name": "Check: компиляция скриптов Unity", "type": "coreclr", "request": "launch", "preLaunchTask": "build-check",
     "program": "${workspaceFolder}/Check/bin/Debug/net10.0/Check.dll", "cwd": "${workspaceFolder}/Check", "console": "integratedTerminal"}]})

# lab7: тесты контракта (npm); labweb: сборка/запуск Tomcat + проверка сокета
write("lab7", "tasks.json", {"version": "2.0.0", "tasks": [
    {"label": "npm install", "type": "shell", "command": "npm install", "options": {"cwd": "${workspaceFolder}/Lab7"}},
    {"label": "hardhat test", "type": "shell", "command": "npx hardhat test", "options": {"cwd": "${workspaceFolder}/Lab7"},
     "dependsOn": "npm install", "group": {"kind": "test", "isDefault": True}}]})
write("labweb", "tasks.json", {"version": "2.0.0", "tasks": [
    {"label": "Собрать и развернуть (без запуска)", "type": "shell",
     "command": "powershell -NoProfile -File tools/build-and-run.ps1 -TomcatHome C:/apache-tomcat-9.0.111 -JdkHome \"$env:JAVA_HOME\" -NoStart"},
    {"label": "Проверка веб-сокета (Node)", "type": "shell", "command": "node tools/ws-test.js"}]})
print("ok")

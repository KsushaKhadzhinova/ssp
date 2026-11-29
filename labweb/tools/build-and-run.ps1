# Лабораторная работа 11. Сборка и запуск: веб-сервис TranslateService (Jersey) + веб-сокет (ChatAnnotation) на Tomcat 9.
# Заменяет ручные шаги NetBeans (Clean and Build -> копирование war -> правка server.xml -> startup.bat).
#
# Пример:  powershell -File build-and-run.ps1 -TomcatHome C:\apache-tomcat-9.0.111 -JdkHome "C:\Program Files\Java\jdk-19"
param(
    [string]$TomcatHome = "C:\apache-tomcat-9.0.111",
    [string]$JdkHome = $env:JAVA_HOME,
    [int]$Port = 8079,                 # порт из методички (server.xml)
    [switch]$NoStart                   # только собрать и развернуть
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root "build"
if (-not $JdkHome) { throw "Укажите -JdkHome (папка JDK 17+)" }
$javac = Join-Path $JdkHome "bin\javac.exe"; $jar = Join-Path $JdkHome "bin\jar.exe"
New-Item -ItemType Directory -Force $build | Out-Null

# 1. Библиотека Jersey (в NetBeans она встроенная; здесь берём готовый пакет jaxrs-ri с Maven Central)
$jersey = Join-Path $build "jersey"
if (-not (Test-Path $jersey)) {
    $zip = Join-Path $build "jaxrs-ri.zip"
    Invoke-WebRequest "https://repo1.maven.org/maven2/org/glassfish/jersey/bundles/jaxrs-ri/2.35/jaxrs-ri-2.35.zip" -OutFile $zip
    Expand-Archive $zip $jersey -Force
}
$libs = (Get-ChildItem (Join-Path $jersey "jaxrs-ri") -Recurse -Filter *.jar)

# 2. Компиляция веб-сервиса и сборка TranslateService.war
#    --release 11: сканер классов Jersey 2.35 не читает class-файлы новее Java 17 (иначе "Unsupported class file major version")
$cls = Join-Path $build "ts\WEB-INF\classes"
New-Item -ItemType Directory -Force $cls, (Join-Path $build "ts\WEB-INF\lib") | Out-Null
& $javac --release 11 -encoding UTF-8 -cp ($libs.FullName -join ";") -d $cls (Join-Path $root "TranslateService\src\com\example\service\TranslateResource.java")
$libs | Copy-Item -Destination (Join-Path $build "ts\WEB-INF\lib") -Force
Copy-Item (Join-Path $root "TranslateService\WebContent\WEB-INF\web.xml") (Join-Path $build "ts\WEB-INF\web.xml") -Force
$war = Join-Path $build "TranslateService.war"
Remove-Item $war -ErrorAction SilentlyContinue
& $jar cf $war -C (Join-Path $build "ts") .
Copy-Item $war (Join-Path $TomcatHome "webapps\TranslateService.war") -Force

# 3. Веб-сокет: компиляция ChatAnnotation.class и размещение в webapps\examples (как в методичке)
$ex = Join-Path $TomcatHome "webapps\examples"
$exCls = Join-Path $ex "WEB-INF\classes"
& $javac --release 11 -encoding UTF-8 -cp (Join-Path $TomcatHome "lib\*") -d $exCls (Join-Path $root "WebSocket\src\websocket\chat\ChatAnnotation.java")
Copy-Item (Join-Path $root "WebSocket\web\chat.xhtml") (Join-Path $ex "websocket\chat.xhtml") -Force

# 4. Порт в server.xml (8080 -> $Port)
$sx = Join-Path $TomcatHome "conf\server.xml"
$text = Get-Content $sx -Raw
$text = $text -replace 'port="8080"', "port=`"$Port`""
Set-Content $sx $text -Encoding UTF8

if ($NoStart) { Write-Host "Развёрнуто. Запуск: catalina.bat start"; exit 0 }

# 5. Запуск Tomcat
$env:JAVA_HOME = $JdkHome; $env:CATALINA_HOME = $TomcatHome
& (Join-Path $TomcatHome "bin\startup.bat")
Write-Host "Веб-сервис: http://localhost:$Port/TranslateService/api/translate?text=привет"
Write-Host "Веб-сокет:  http://localhost:$Port/examples/websocket/chat.xhtml"
Write-Host "Остановка:  $TomcatHome\bin\shutdown.bat"

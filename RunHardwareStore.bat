@echo off
echo Запуск Hardware Store...
echo.

REM Определяем путь к приложению
set APP_EXE=HardwareStore.exe

REM Проверяем существование файла
if exist "%APP_EXE%" (
    echo Запуск приложения...
    start "" "%APP_EXE%"
    echo Приложение запущено. Открывается в браузере...
    timeout /t 3 /nobreak >nul
    start http://localhost:5000
) else (
    echo Ошибка: Файл %APP_EXE% не найден!
    echo Сначала соберите проект в Visual Studio.
    pause
)
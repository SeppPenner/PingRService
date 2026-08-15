cd src\PingRService
if exist publish rmdir /s /q publish
dotnet publish -c Release --output publish/ -r win-x64 --no-self-contained
@ECHO.Build successful. Press any key to exit.
pause
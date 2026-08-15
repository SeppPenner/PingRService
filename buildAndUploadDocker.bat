cd src\PingRService
if exist publish rmdir /s /q publish
dotnet publish -c Release --output publish/ -r linux-x64 --no-self-contained
docker build --tag sepppenner/pingrservice:1.0.7 -f Dockerfile .
docker login -u sepppenner -p "%DOCKERHUB_CLI_TOKEN%"
docker push sepppenner/pingrservice:1.0.7
@ECHO.Build successful. Press any key to exit.
pause
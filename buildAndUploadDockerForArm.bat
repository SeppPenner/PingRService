cd src\PingRService
if exist publish rmdir /s /q publish
dotnet publish -c Release --output publish/ -r linux-arm --no-self-contained
docker build --tag sepppenner/pingrservice-arm:1.0.8 -f Dockerfile.armv7 .
docker login -u sepppenner -p "%DOCKERHUB_CLI_TOKEN%"
docker push sepppenner/pingrservice-arm:1.0.8
@ECHO.Build successful. Press any key to exit.
pause
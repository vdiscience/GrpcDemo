# Running the Application

## Option 1: Using dotnet CLI (Recommended for Development)

### Terminal 1 - Start the Server
```bash
cd GrpcServer
dotnet run
```

Wait for the message: "gRPC Server starting on port 5001"

### Terminal 2 - Run the Client
```bash
cd GrpcClient
dotnet run
```

## Option 2: Using Visual Studio

1. Right-click on the solution in Solution Explorer
2. Select "Set Startup Projects..."
3. Choose "Multiple startup projects"
4. Set both `GrpcServer` and `GrpcClient` to "Start"
5. Make sure `GrpcServer` is listed before `GrpcClient`
6. Click OK
7. Press F5 to run

## Option 3: Using Docker

### Build and Run Server
```bash
docker-compose up --build
```

### Run Client (in another terminal)
```bash
cd GrpcClient
dotnet run
```

## Option 4: Using VS Code

Create `.vscode/launch.json`:

```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "Launch Server",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build-server",
      "program": "${workspaceFolder}/GrpcServer/bin/Debug/net10.0/GrpcServer.dll",
      "args": [],
      "cwd": "${workspaceFolder}/GrpcServer",
      "stopAtEntry": false,
      "serverReadyAction": {
        "action": "openExternally",
        "pattern": "\\bNow listening on:\\s+(https?://\\S+)"
      },
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    {
      "name": "Launch Client",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build-client",
      "program": "${workspaceFolder}/GrpcClient/bin/Debug/net10.0/GrpcClient.dll",
      "args": [],
      "cwd": "${workspaceFolder}/GrpcClient",
      "console": "internalConsole",
      "stopAtEntry": false
    }
  ],
  "compounds": [
    {
      "name": "Server/Client",
      "configurations": ["Launch Server", "Launch Client"],
      "stopAll": true
    }
  ]
}
```

Create `.vscode/tasks.json`:

```json
{
  "version": "2.0.0",
  "tasks": [
    {
      "label": "build-server",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/GrpcServer/GrpcServer.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build-client",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/GrpcClient/GrpcClient.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    }
  ]
}
```

Then press F5 and select "Server/Client" compound configuration.

## Testing with grpcurl

If you have grpcurl installed:

```bash
# List services
grpcurl -plaintext localhost:5001 list

# List methods for CustomerService
grpcurl -plaintext localhost:5001 list customers.CustomerService

# Create a customer
grpcurl -plaintext -d '{"first_name":"John","last_name":"Doe","email":"john@example.com","phone":"+1234567890"}' localhost:5001 customers.CustomerService/CreateCustomer
```

## Troubleshooting

### Port Already in Use
If port 5001 is in use, modify `Program.cs` in GrpcServer to use a different port.

### Connection Refused
Make sure the server is running before starting the client.

### Proto File Changes
If you modify .proto files, rebuild the GrpcContracts project:
```bash
cd GrpcContracts
dotnet build
```

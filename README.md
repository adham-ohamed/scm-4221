# \# SCM-4221 — Retail Microservices

# 

# \## Assignment

# 

# \- Student assignment number: 4221

# \- Project: Retail

# \- Namespace: scm-4221

# \- Business rule: Resource 4221-R1 must retain at least 2 units.

# 

# \## Initial resources

# 

# | Resource | Capacity |

# |---|---:|

# | 4221-R1 | 4241 |

# | 4221-R2 | 4246 |

# | 4221-R3 | 4251 |

# 

# \## Architecture

# 

# \- OrderService owns orders and exposes REST, SOAP and WebSocket endpoints.

# \- InventoryService owns inventory and exposes gRPC.

# \- OrderService communicates with InventoryService through gRPC.

# \- Data is stored in memory and resets when services restart.

# 

# \## Dependencies

# 

# \- .NET SDK 11.0.101

# \- CoreWCF.Http 1.9.2

# \- Google.Protobuf 3.37.1

# \- Grpc.Net.Client 2.85.0

# \- Grpc.Tools 2.86.0

# \- Grpc.AspNetCore 2.64.0

# \- Swashbuckle.AspNetCore 11.0.1

# \- Docker Desktop

# \- Kubernetes via kind

# \- kubectl

# \- Git and PowerShell

# 

# \## Build

# 

# Run commands from the repository root.

# 

# ```powershell

# dotnet build

# ```

# 

# \## Local services

# 

# Start InventoryService in one terminal.

# 

# ```powershell

# dotnet run --project .\\InventoryService --no-launch-profile

# ```

# 

# Start OrderService in another terminal.

# 

# ```powershell

# dotnet run --project .\\OrderService --no-launch-profile --urls http://localhost:5101

# ```

# 

# \## API endpoints

# 

# \- Swagger: http://localhost:5101/swagger

# \- REST orders: http://localhost:5101/orders

# \- SOAP WSDL: http://localhost:5101/Availability.svc?wsdl

# \- WebSocket: ws://localhost:5101/ws

# \- Inventory gRPC: localhost:5102

# 

# REST operations

# 

# \- POST /orders

# \- GET /orders/{id}

# \- PUT /orders/{id}

# \- DELETE /orders/{id}

# 

# The gRPC contract is in InventoryService/Protos/inventory.proto.

# 

# \## WebSocket client

# 

# ```powershell

# dotnet run --project .\\SocketClient

# ```

# 

# The client subscribes to resource 4221-R1 and displays order events.

# 

# \## Functional tests

# 

# With both local services running:

# 

# ```powershell

# .\\test-business.ps1

# ```

# 

# The test checks the Retail minimum, unchanged inventory after rejection,

# order creation, reading, updating and cancellation.

# 

# \## Docker

# 

# ```powershell

# docker build -t order-4221:v1 -f .\\OrderService\\Dockerfile .

# docker build -t inventory-4221:v1 -f .\\InventoryService\\Dockerfile .

# ```

# 

# \## Kubernetes

# 

# Create a local cluster if it does not already exist.

# 

# ```powershell

# kind create cluster --name scm-4221

# kubectl create namespace scm-4221

# kind load docker-image order-4221:v1 --name scm-4221

# kind load docker-image inventory-4221:v1 --name scm-4221

# kubectl apply -f .\\kubernetes

# kubectl get pods -n scm-4221

# kubectl get services -n scm-4221

# ```

# 

# To test the deployed OrderService:

# 

# ```powershell

# kubectl port-forward -n scm-4221 service/order 5101:8080

# ```

# 

# Run `.\\test-business.ps1` in another terminal.

# 

# \## Automated build, test and deployment

# 

# The local automation script builds and tests the committed source,

# creates version-tagged Docker images, loads them into kind and deploys

# them to Kubernetes.

# 

# Before running, stop local services and port forwarding on ports 5101

# and 5102. Docker Desktop and the kind cluster must be running.

# 

# ```powershell

# .\\build-test-deploy.ps1

# ```

# 

# The script uses the current Git commit and records its output in logs/.

# 

# \## Evidence

# 

# The logs/ directory contains functional test results, Docker and

# Kubernetes output, rollout evidence and the successful pipeline log.

# 

# \## External components

# 

# \- .NET project templates and ASP.NET Core

# \- CoreWCF

# \- gRPC and Protocol Buffers

# \- Swashbuckle

# \- Docker and Kubernetes

# 

# \## Known limitations

# 

# \- Storage is in memory.

# \- The successful automation run used the local PowerShell script.

# \- API security requirements and their test evidence remain incomplete.

# \- The build reports a dependency warning.


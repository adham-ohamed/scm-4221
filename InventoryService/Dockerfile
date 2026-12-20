FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY . .
RUN dotnet publish InventoryService/InventoryService.csproj \
    -c Release -o /app/InventoryService

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app/InventoryService

COPY --from=build /app/InventoryService .
COPY assignment-config.json /app/assignment-config.json

EXPOSE 5102

ENTRYPOINT ["dotnet", "InventoryService.dll"]
# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["src/Ticket.Client/Ticket.Client.csproj", "src/Ticket.Client/"]

RUN dotnet restore "src/Ticket.Client/Ticket.Client.csproj"

COPY . .

WORKDIR /src/src/Ticket.Client

RUN dotnet publish "Ticket.Client.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Giai đoạn 2: Chạy ứng dụng
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "Ticket.Client.dll"]
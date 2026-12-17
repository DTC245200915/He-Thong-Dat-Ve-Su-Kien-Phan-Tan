# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["src/Booking.Worker/Booking.Worker.csproj", "src/Booking.Worker/"]

RUN dotnet restore "src/Booking.Worker/Booking.Worker.csproj"

COPY . .

WORKDIR /src/src/Booking.Worker

RUN dotnet publish "Booking.Worker.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Giai đoạn 2: Chạy ứng dụng
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

USER root

# Cài đặt thư viện hỗ trợ GSSAPI cho PostgreSQL
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "Booking.Worker.dll"]
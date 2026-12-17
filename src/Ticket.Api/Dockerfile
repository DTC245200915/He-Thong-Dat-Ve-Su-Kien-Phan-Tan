# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["src/Ticket.Api/Ticket.Api.csproj", "src/Ticket.Api/"]

RUN dotnet restore "src/Ticket.Api/Ticket.Api.csproj"

COPY . .

WORKDIR /src/src/Ticket.Api

RUN dotnet publish "Ticket.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Giai đoạn 2: Chạy ứng dụng
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

USER root

# Cài đặt thư viện hỗ trợ GSSAPI cho PostgreSQL
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "Ticket.Api.dll"]
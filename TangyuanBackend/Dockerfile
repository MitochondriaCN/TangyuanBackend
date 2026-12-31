FROM mcr.microsoft.com/dotnet/aspnet:11.0-preview AS base
RUN mkdir -p /data/images && chown $APP_UID /data/images
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:11.0-preview AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["TangyuanBackend/TangyuanBackend.csproj", "TangyuanBackend/"]
RUN dotnet restore "TangyuanBackend/TangyuanBackend.csproj"
COPY . .
WORKDIR "/src/TangyuanBackend"
RUN dotnet build "./TangyuanBackend.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./TangyuanBackend.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TangyuanBackend.dll"]

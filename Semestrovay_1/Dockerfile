# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Semestrovay.sln ./
COPY Semestrovay/Semestrovay.csproj Semestrovay/
COPY Semestrovay.Framework/Semestrovay.Framework.csproj Semestrovay.Framework/
COPY Semestrovay.ORM/Semestrovay.ORM.csproj Semestrovay.ORM/
RUN dotnet restore Semestrovay.sln

COPY . .
RUN dotnet publish Semestrovay/Semestrovay.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV RUNNING_IN_DOCKER=true \
    SERVER_HOST=* \
    SERVER_PORT=4242 \
    USE_DATABASE=true

EXPOSE 4242
ENTRYPOINT ["dotnet", "Semestrovay.dll"]

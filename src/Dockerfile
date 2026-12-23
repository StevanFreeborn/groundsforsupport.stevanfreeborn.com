FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH=arm64
WORKDIR /src

RUN apt-get update && \
    apt-get install -y curl && \
    curl -fsSL https://deb.nodesource.com/setup_current.x | bash - && \
    apt-get install -y nodejs

COPY ["GroundsForSupport.Server/GroundsForSupport.Server.csproj", "GroundsForSupport.Server/"]
RUN ARCH=$([ "$TARGETARCH" = "amd64" ] && echo "x64" || echo "$TARGETARCH") && \
    dotnet restore "GroundsForSupport.Server/GroundsForSupport.Server.csproj" -r "linux-$ARCH"

ARG VITE_STRIPE_API_KEY
ENV VITE_STRIPE_API_KEY=$VITE_STRIPE_API_KEY
COPY . .
WORKDIR "/src/GroundsForSupport.Server"
RUN ARCH=$([ "$TARGETARCH" = "amd64" ] && echo "x64" || echo "$TARGETARCH") && \
    dotnet publish "GroundsForSupport.Server.csproj" -c Release -r "linux-$ARCH" --no-self-contained --no-restore -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "GroundsForSupport.Server.dll"]

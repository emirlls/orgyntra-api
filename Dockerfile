# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so packages are restored again only when one of them changes.
COPY common.props ./
COPY src/Orgyntra.Domain.Shared/*.csproj src/Orgyntra.Domain.Shared/
COPY src/Orgyntra.Domain/*.csproj src/Orgyntra.Domain/
COPY src/Orgyntra.Application.Contracts/*.csproj src/Orgyntra.Application.Contracts/
COPY src/Orgyntra.Application/*.csproj src/Orgyntra.Application/
COPY src/Orgyntra.EntityFrameworkCore/*.csproj src/Orgyntra.EntityFrameworkCore/
COPY src/Orgyntra.HttpApi/*.csproj src/Orgyntra.HttpApi/
COPY host/Orgyntra.HttpApi.Host/*.csproj host/Orgyntra.HttpApi.Host/
RUN dotnet restore host/Orgyntra.HttpApi.Host

COPY src/ src/
COPY host/ host/
RUN dotnet publish host/Orgyntra.HttpApi.Host -c Release -o /published --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /published .
# Token certificate and data protection keys; a mounted volume takes over this owner.
RUN mkdir /keys && chown "$APP_UID" /keys
ENV ASPNETCORE_HTTP_PORTS=8080 Auth__CertificatePath=/keys/tokens.pfx DataProtection__KeysPath=/keys
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Orgyntra.HttpApi.Host.dll"]

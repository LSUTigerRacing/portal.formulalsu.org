# Built from the repository root by send.sh. The first stage has the whole SDK; only its output is kept.
# It runs on your computer's own processor type ($BUILDPLATFORM), since the output works on any.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Packages first, so changing code doesn't download them again.
COPY api/TRFSAE.MemberPortal.API/*.csproj ./
RUN dotnet restore
COPY api/TRFSAE.MemberPortal.API/ ./
RUN dotnet publish --no-restore -c Release -p:UseAppHost=false -o /out

# The runtime production uses. Never below 10.0.16 (CVE-2026-128145); raise it when .NET ships a security patch.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out ./
USER $APP_UID
CMD ["dotnet", "TRFSAE.MemberPortal.API.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0.405@sha256:1c547a334138af68cb39bc40ac7cb312d805818994691ac7bd4548340947a0fa AS build
WORKDIR /src
COPY global.json ./
COPY Gr8B/Gr8B.csproj Gr8B/
RUN dotnet restore Gr8B/Gr8B.csproj
COPY Gr8B/ Gr8B/
RUN dotnet publish Gr8B/Gr8B.csproj --configuration Release --no-restore --output /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16@sha256:a84a78a01d38f9fe54058562a507c0fc24f9193625a4d3df124755a985d14d72
ARG GR8B_REVISION
LABEL org.opencontainers.image.source="https://github.com/webistapl/GR8B" org.opencontainers.image.revision="${GR8B_REVISION}"
WORKDIR /app
COPY --from=build /out/ .
RUN mkdir -p /var/lib/gr8b/keys && chown app:app /var/lib/gr8b/keys
USER app
ENV Kestrel__Endpoints__Http__Url=http://+:8080 DataProtection__KeyPath=/var/lib/gr8b/keys
EXPOSE 8080
ENTRYPOINT ["dotnet", "Gr8B.dll"]

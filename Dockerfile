FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore dependencies first for better layer caching
COPY backend/src/HCMUE.DRL.DAL/HCMUE.DRL.DAL.csproj backend/src/HCMUE.DRL.DAL/
COPY backend/src/HCMUE.DRL.BUS/HCMUE.DRL.BUS.csproj backend/src/HCMUE.DRL.BUS/
COPY backend/src/HCMUE.DRL.GUI/HCMUE.DRL.GUI.csproj backend/src/HCMUE.DRL.GUI/
RUN dotnet restore backend/src/HCMUE.DRL.GUI/HCMUE.DRL.GUI.csproj

# Copy source and publish Release build
COPY backend/src/ backend/src/
RUN dotnet publish backend/src/HCMUE.DRL.GUI/HCMUE.DRL.GUI.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends tzdata fontconfig libfontconfig1 fonts-dejavu-core fonts-liberation \
    && rm -rf /var/lib/apt/lists/*

ENV TZ=Asia/Ho_Chi_Minh
ENV ASPNETCORE_ENVIRONMENT=Production
WORKDIR /app

COPY --from=build /app/publish ./
COPY database ./database

EXPOSE 10000
ENTRYPOINT ["dotnet", "HCMUE.DRL.GUI.dll"]

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY AiAdvisor.slnx ./
COPY src/ ./src/
RUN dotnet restore src/AiAdvisor.Api/AiAdvisor.Api.csproj
RUN dotnet publish src/AiAdvisor.Api/AiAdvisor.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "AiAdvisor.Api.dll"]

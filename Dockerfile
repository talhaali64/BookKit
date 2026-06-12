FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY BookKit.sln .
COPY src/BookKit/BookKit.csproj src/BookKit/
COPY tests/BookKit.Tests/BookKit.Tests.csproj tests/BookKit.Tests/
RUN dotnet restore

COPY . .
RUN dotnet publish src/BookKit -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ConnectionStrings__Default="Data Source=/data/bookkit.db"
ENV ASPNETCORE_URLS=http://+:8080
VOLUME /data
EXPOSE 8080

ENTRYPOINT ["dotnet", "BookKit.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DVLD.sln .
COPY DVLD.API/DVLD.API.csproj DVLD.API/
COPY DVLD.Business/DVLD.Business.csproj DVLD.Business/
COPY DVLD.Data/DVLD.Data.csproj DVLD.Data/
RUN dotnet restore DVLD.API/DVLD.API.csproj
COPY . .
RUN dotnet publish DVLD.API/DVLD.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DVLD.API.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY PowerSignature.sln ./
COPY PowerSignature.Application/PowerSignature.Application.csproj PowerSignature.Application/
COPY PowerSignature.Core/PowerSignature.Core.csproj PowerSignature.Core/
COPY PowerSignature.Domain/PowerSignature.Domain.csproj PowerSignature.Domain/
COPY PowerSignature.Infrastructure/PowerSignature.Infrastructure.csproj PowerSignature.Infrastructure/

RUN dotnet restore PowerSignature.Core/PowerSignature.Core.csproj

COPY . .

RUN dotnet publish PowerSignature.Core/PowerSignature.Core.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish ./

EXPOSE 8080

ENTRYPOINT ["dotnet", "PowerSignature.Core.dll"]

# Estágio 1: Build da aplicação (SDK 9.0)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copia os arquivos de solução e projetos primeiro para otimizar cache de restore
COPY ["HellcifeBit.sln", "./"]
COPY ["HellcifeBit.Server/HellcifeBit.Server.csproj", "HellcifeBit.Server/"]
COPY ["HellcifeBit.Blazor/HellcifeBit.Blazor.csproj", "HellcifeBit.Blazor/"]
COPY ["HellcifeBit.Core/Hellcifebit.Core.csproj", "HellcifeBit.Core/"]

RUN dotnet restore "HellcifeBit.sln"

# Copia o resto do código
COPY . .

# Compila e publica o servidor (o WebAssembly é compilado junto, graças ao ProjectReference)
WORKDIR "/src/HellcifeBit.Server"
RUN dotnet publish "HellcifeBit.Server.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Estágio 2: Runtime da aplicação (Runtime 9.0)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Instala ferramentas necessárias para rodar no Linux e SQLite, se precisar. O aspnet já deve bastar.
COPY --from=build /app/publish .

# Cria um diretório persistente para o banco de dados (será montado pelo Fly.io)
RUN mkdir /data

# Configura as portas para o Fly.io
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "HellcifeBit.Server.dll"]

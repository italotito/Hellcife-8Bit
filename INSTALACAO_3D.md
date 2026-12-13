# Guia de Instalação — Hellcife 8-Bit: Mangue Invertido (3D HD-2D)

Este guia descreve passo a passo como instalar, executar em desenvolvimento, jogar em multiplayer e gerar o executável standalone (`.exe`) do cliente **HellcifeBit.Client3D** (Godot 4 .NET) integrado ao **HellcifeBit.Core** e **HellcifeBit.Server**.

---

## 1. Pré-requisitos

### Para Desenvolvimento / Gerar Build (`.exe`)
1. **Sistema Operacional:** Windows 10 ou Windows 11 (64-bit / `x86_64`).
2. **Placa de Vídeo:** GPU compatível com **Vulkan 1.0+** (o projeto usa o renderizador `Forward+` da Godot 4).
3. **.NET SDK:**
   - **.NET 10 SDK** (obrigatório para compilar `HellcifeBit.Client3D` com `Godot.NET.Sdk/4.8.0`).
   - **.NET 8 / .NET 9 Runtime & SDK** (o `HellcifeBit.Core` usa `net8.0` e o `HellcifeBit.Server` usa `net9.0`; o SDK do .NET 10 já consegue compilar ambos, mas para rodar o servidor localmente recomenda-se ter o runtime `.NET 9` instalado).
   - Download oficial: https://dotnet.microsoft.com/download
4. **Godot Engine 4.8 — Versão .NET (Mono):**
   - Baixe a edição **.NET** (não a edição padrão GDScript) em https://godotengine.org/download/windows/.
   - Extraia em uma pasta de fácil acesso (ex.: `C:\Godot\`).

### Apenas para Jogar o Build Pronto (`Release/`)
- Windows 10/11 64-bit com drivers de vídeo atualizados (Vulkan).
- **.NET 10 Desktop Runtime** (para o cliente) e **.NET 9 ASP.NET Core Runtime** (apenas se for hospedar o servidor multiplayer na mesma máquina).

---

## 2. Instalação e Execução em Desenvolvimento (Editor Godot)

### Passo 1 — Obter o Projeto
Clone o repositório ou acesse a pasta local do projeto:

```powershell
git clone <URL_DO_REPOSITORIO>
cd Hellcife-8Bit
```

Verifique se a estrutura principal está presente:
```text
Hellcife-8Bit/
├── HellcifeBit.sln
├── HellcifeBit.Core/
├── HellcifeBit.Server/
├── HellcifeBit.Blazor/
├── HellcifeBit.Client3D/
└── build_release.ps1
```

### Passo 2 — Restaurar e Compilar o Projeto C#
Abra o **PowerShell** na raiz `Hellcife-8Bit/` e compile o cliente 3D:

```powershell
dotnet build HellcifeBit.Client3D/HellcifeBit.Client3D.csproj
```

> **Nota sobre múltiplos SDKs do .NET no Windows:**  
> Se o comando acima exibir erro `NETSDK1045` (indicando que o `dotnet` do `PATH` não suporta `net10.0`), execute apontando diretamente para o `.NET` global do sistema:
> ```powershell
> & "C:\Program Files\dotnet\dotnet.exe" build HellcifeBit.Client3D/HellcifeBit.Client3D.csproj
> ```

O resultado esperado é **0 Erros e 0 Avisos**.

### Passo 3 — Abrir e Executar na Godot 4 (.NET)
1. Abra o executável da **Godot 4.8 (.NET)**.
2. No Gerenciador de Projetos, clique em **Importar**.
3. Selecione o arquivo `HellcifeBit.Client3D/project.godot` e clique em **Importar e Editar**.
4. Aguarde a importação inicial dos sprites, shaders e vídeos (`Assets/`).
5. Clique no botão **Build** (ícone de martelo no canto superior direito do editor) ou pressione **`F5`** para iniciar o jogo a partir da cena inicial (`MainMenuLobby.tscn`).

---

## 3. Como Jogar (Modo Solo vs. Multiplayer)

### Opção A — Modo Solo (Offline)
Não precisa iniciar o servidor:
1. Na tela inicial (`MainMenuLobby`), clique em **`[JOGAR SOLO / OFFLINE]`**.
2. Escolha uma das classes jogáveis (incluindo o **Necromante**, ativado para testes).
3. Clique em **`[INICIAR AVENTURA]`** para entrar na **Oficina do Marquinhos (Ipsep)**.

### Opção B — Modo Multiplayer (Até 4 Jogadores)
1. **Inicie o servidor backend** em um terminal na raiz `Hellcife-8Bit/`:
   ```powershell
   dotnet run --project HellcifeBit.Server/HellcifeBit.Server.csproj
   ```
   O servidor ficará disponível por padrão em `http://localhost:5236` (SignalR Hub em `/gamehub`).
2. **Conecte os jogadores pelo Cliente 3D:**
   - Na tela inicial, informe o endereço do servidor (padrão `http://localhost:5236`).
   - Faça **Registro** ou **Login** (autenticação JWT).
   - O **Host** clica em **`[CRIAR SALA]`** e compartilha o **código de 6 dígitos** exibido no Lobby.
   - Os demais jogadores digitam o código, clicam em **`[ENTRAR COM CÓDIGO]`** e escolhem suas classes.
   - Apenas o **Host** clica em **`[INICIAR AVENTURA]`**, pula cutscenes e controla o avanço de estágios/rotas.

> **Multiplayer em Rede Local (LAN):**  
> Libere a porta TCP `5236` no Firewall do Windows na máquina do servidor e informe `http://<IP_LOCAL_DO_HOST>:5236` no campo de servidor dos demais jogadores.

---

## 4. Como Gerar o Executável Windows (`.exe`) — Release

### Passo 1 — Instalar os Export Templates na Godot
Antes da primeira exportação, instale os modelos oficiais da sua versão da Godot:
1. Abra o Editor da **Godot 4.8 (.NET)**.
2. Vá em **Editor → Gerenciar Modelos de Exportação (Manage Export Templates)**.
3. Clique em **Baixar e Instalar (Download and Install)** para a versão correspondente.

### Passo 2 — Rodar o Script Automatizado de Build
No **PowerShell**, na raiz `Hellcife-8Bit/`, execute:

```powershell
.\build_release.ps1 -GodotExe "C:\Caminho\Para\Godot_v4.8-stable_mono_win64_console.exe"
```

*(Se a Godot já estiver no seu `PATH` ou em `C:\Godot`, você pode executar apenas `.\build_release.ps1`.)*

O script executa automaticamente:
1. Compilação em modo `Release` de `HellcifeBit.Core` e `HellcifeBit.Client3D`.
2. Publicação do servidor `HellcifeBit.Server` em `Release/Server/`.
3. Exportação do executável Windows `x86_64` via `export_presets.cfg` para `Release/Client/Hellcife8Bit_3D.exe` (empacotando shaders `.gdshader`, vídeos `.mp4`, recursos `.tres` e áudios).
4. Criação dos atalhos `.bat` de inicialização rápida.

### Passo 3 — Estrutura Gerada na Pasta `Release/`
```text
Release/
├── Jogar_Hellcife_3D.bat                # Duplo clique para iniciar o jogo
├── Iniciar_Servidor_Multiplayer.bat     # Duplo clique para hospedar partidas (porta 5236)
├── Client/
│   ├── Hellcife8Bit_3D.exe
│   ├── Hellcife8Bit_3D.pck
│   └── data_HellcifeBit.Client3D_windows_x86_64/
└── Server/
    └── HellcifeBit.Server.exe (+ dependências)
```

Para instalar o jogo em outro computador Windows, basta compactar e copiar a pasta `Release/` inteira e executar **`Jogar_Hellcife_3D.bat`**.

---

## 5. Controles Principais

| Tecla / Ação | Função |
| --- | --- |
| `W`, `A`, `S`, `D` ou Setas | Movimentação livre 2.5D na exploração |
| `Espaço` | Pulo leve (exploração) / **Timed Hit** e **Defesa Cronometrada** (combate) |
| `E` ou `Enter` | Interagir com NPCs, Checkpoints Seguros (Descanso Longo) e Mercador |
| `I` | Abrir / fechar Gaveta de Inventário (armas, poções, Fitas K7 e relíquias) |
| `M` | Abrir Mapa Mundi de Recife (navegação entre os 6 bairros da campanha) |
| `ESC` | Abrir / fechar Menu de Configurações (Volumes, Mute, Tela Cheia, Timed Hits, Voltar ao Lobby) |
| `F1` | (Atalho de teste) Alternar classe do herói durante a exploração |

---

## 6. Personalização de Áudio (Opcional)

O jogo já vem com trilha sonora procedural chiptune/maracatu/manguebeat/frevo e todos os SFX 32-bit funcionando sem arquivos externos. Caso deseje substituir por faixas gravadas:
- **Músicas:** coloque arquivos `.ogg`, `.wav` ou `.mp3` em `HellcifeBit.Client3D/Assets/Audio/Music/` seguindo o padrão `mapa<1-6>_<estado>.ogg` (ex.: `mapa1_exploration.ogg`, `mapa1_combat.ogg`, `mapa5_boss.ogg`, `safehub.ogg`).
- **Efeitos Sonoros (SFX):** coloque em `HellcifeBit.Client3D/Assets/Audio/SFX/` com o nome exato do efeito (ex.: `SwordSlash.wav`, `FireSpellCast.wav`, `DiceNat20.wav`, `TimedHitSuccess.wav`).

---

## 7. Solução de Problemas Comuns

- **Erro `NETSDK1045` ao compilar (`net10.0` não suportado):**  
  Certifique-se de instalar o **.NET 10 SDK** e garanta que `C:\Program Files\dotnet` apareça antes de instalações antigas na variável de ambiente `PATH` (ou use `-DotnetExe "C:\Program Files\dotnet\dotnet.exe"` no `build_release.ps1`).
- **Erro ao exportar `.exe` ("Export templates not found"):**  
  Instale os Export Templates exatos da sua versão da Godot 4 (.NET) em *Editor → Gerenciar Modelos de Exportação*.
- **Preferências de áudio/vídeo não resetam:**  
  As configurações do jogador ficam salvas em `%APPDATA%\Godot\app_userdata\Hellcife 8-Bit - Mangue Invertido\hellcife_settings.cfg`. Basta apagar esse arquivo para restaurar os padrões.
- **Cliente não conecta no Multiplayer:**  
  Confirme que `HellcifeBit.Server` está rodando na porta `5236` (`Iniciar_Servidor_Multiplayer.bat` ou `dotnet run`) e que a URL informada no Lobby não tem barra sobrando no final (ex.: `http://localhost:5236`).

# Sistema de Salvamento e Persistência de Progresso - Hellcife 8-Bit

Este documento detalha a arquitetura, modelos, serviços e componentes visuais desenvolvidos para garantir a persistência completa do progresso da campanha em **Hellcife 8-Bit (O Mangue Invertido)**.

---

## 1. Visão Geral da Arquitetura

O sistema implementa uma camada desacoplada de persistência local baseada no `LocalStorage` do navegador, com capacidade de exportação/importação em JSON e suporte para checkpoints automáticos e gravações manuais.

```mermaid
flowchart TD
    subgraph UI [Interface do Usuário]
        Menu[Index.razor / Menu Principal]
        Historia[Historia.razor]
        Combate[Combate.razor]
        Resultado[Resultado.razor / Vitória ou Derrota]
        Modal[ModalSaves.razor]
    end

    subgraph State [Gerenciamento de Estado]
        EstadoJogo[EstadoJogo.cs]
    end

    subgraph Storage [Camada de Armazenamento]
        SaveStorage[SaveStorageService.cs]
        LocalStorage[(LocalStorage do Navegador)]
        BackupJson[Arquivo .JSON de Backup]
    end

    subgraph Engine [Núcleo RPG / D&D 5e]
        SaveService[SaveGameService.cs]
        CampanhaModel[CampanhaService / Mapas e Estágios]
        Personagens[Personagem / Inventário / Magias]
    end

    Menu -->|Continuar Campanha| SaveStorage
    Resultado -->|Recarregar Checkpoint| SaveStorage
    Historia -->|Checkpoint / Auto-Save| SaveStorage
    Modal -->|Slots 1, 2, 3 / Exportar / Importar| SaveStorage

    SaveStorage <--> LocalStorage
    SaveStorage <--> BackupJson
    SaveStorage <--> SaveService
    SaveService <--> EstadoJogo
    SaveService <--> Engine
```

---

## 2. Estrutura de Dados (`SaveGameDto`)

O arquivo [`HellcifeBit.Core/Models/SaveGameDto.cs`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Core/Models/SaveGameDto.cs) armazena o estado do jogo:

* **Metadados**:
  * `Id`: Identificador único (GUID hex).
  * `Versao`: Versão do formato de save (`1`).
  * `DataHora` e `DataFormatada`: Timestamp da gravação (`dd/MM/yyyy HH:mm`).
  * `Titulo`: Nome do mapa e estágio (ex: *"Mapa 1: Caos do Ipsep - Área 2: Praça do Boqueirão"*).
  * `Subtitulo`: Resumo do grupo de heróis (ex: *"Chico Science (Lv.3 Guerreiro) & Thanatos (Lv.3 Necromante)"*).
* **Progresso da Campanha**:
  * `CampanhaNome`: Nome da campanha.
  * `MapaAtualIndex`: Índice do mapa atual (0 a 5).
  * `EstagioAtualIndex`: Índice do estágio atual (0 a 2).
  * `MapaNome` e `EstagioNome`: Nomes oficiais das áreas.
  * `DialogosNpcUsados`: Lista de identificadores de opções de diálogo já resgatadas, impedindo exploração de recompensas duplicadas de NPCs.
* **Grupo de Aventureiros (`Jogadores`)**:
  * Classes, níveis, atributos base e modificadores.
  * Pontos de Vida (`VidaAtual`, `VidaMaxima`, `VidaTemporaria`).
  * Inventário completo com itens equipados, durabilidade e quantidades.
  * Slots de magia (totais e disponíveis) e feitiços preparados.
  * Condições ativas e contadores de salvaguarda contra a morte.
* **Métricas**:
  * `DadosLancados`, `RodadaCombate`, `UltimoXPGanho` e `TelaAoSalvar`.

---

## 3. Serviços Criados

### 3.1. `SaveGameService.cs` (`HellcifeBit.Core/Services/`)
Serviço puro em C# (.NET 8), testado via testes unitários, responsável pela serialização e reconstrução do jogo:
* `CriarSave(...)`: Captura os dados da campanha, personagens e diálogos, gerando o DTO.
* `Serializar(...)`: Converte o DTO para JSON com formatação legível.
* `Desserializar(...)`: Converte JSON de volta para `SaveGameDto`.
* `CarregarSave(...)`: Restaura a estrutura de mapas e estágios através de `CampanhaService.CriarCampanhaHellcife()`, reposiciona os ponteiros de progresso, marca os diálogos de NPCs usados e valida a integridade de HP, CA e iniciativa dos personagens.

### 3.2. `SaveStorageService.cs` (`HellcifeBit.Blazor/Services/`)
Serviço cliente que encapsula o `Blazored.LocalStorage`:
* `ChaveAutoSave`: `"hellcife_autosave"`.
* `ChaveSlotPrefixo`: `"hellcife_save_slot_"`.
* **Slots Manuais**: Suporte nativo a 3 slots de gravação (`Slot 1`, `Slot 2`, `Slot 3`).
* **Exportação/Importação JSON**: Converte saves para download direto no navegador ou importação via upload de arquivo `.json`.

---

## 4. Gatilhos de Salvamento Automático (Checkpoints)

O jogo realiza gravações automáticas (`Auto-Save`) nos seguintes momentos:
1. **Entrada em Novo Estágio/Mapa** (`Historia.razor`): O ponto de partida do mapa é salvo antes de qualquer combate.
2. **Vitória em Combate** (`EstadoJogo.ProcessarFimDeCombate`): O loot e o XP adquiridos são gravados imediatamente.
3. **Descanso Longo** (`EstadoJogo.FazerDescansoLongo`): A recuperação de HP e slots de magia é persistida.
4. **Coleta de Level Up** (`EstadoJogo.ColetarRecompensasLevelUp`): Novos poderes, armas desbloqueadas e aumento de vida máxima são salvos.
5. **Avanço de Estágio** (`EstadoJogo.AvancarEstagio`).

---

## 5. Componentes de Interface do Usuário (UI)

### 5.1. Menu Principal ([`Index.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Pages/Index.razor))
* **Detecção Automática de Save**: Se houver um checkpoint no navegador, um card com brilho verde neon é exibido:
  * Exibe: Nome do estágio, aventureiros, nível e data/hora.
  * Botão: **`▶ [ CONTINUAR CAMPANHA ]`**.
* **Novo Botão**: **`📂 [ GERENCIADOR DE SAVES ]`** para acessar os 3 slots e backups.

### 5.2. Gerenciador de Saves ([`Shared/ModalSaves.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Shared/ModalSaves.razor))
Modal temático estilo terminal retro/cyberpunk:
* Exibe o slot de **Auto-Save (Checkpoint)**.
* Exibe os **3 Slots Manuais** com opções de Carregar, Sobrescrever, Excluir e Baixar individualmente.
* Área de **Importação e Exportação**:
  * Baixa o progresso em arquivo `.json`.
  * Permite importar ou colar JSON de qualquer outro navegador ou computador.

### 5.3. Tela de Derrota / Game Over ([`Resultado.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Pages/Resultado.razor))
* Adicionado o botão **`↺ [ RECARREGAR ÚLTIMO CHECKPOINT ]`**:
  * Permite tentar novamente o estágio atual com todos os itens, níveis e personagens preservados, eliminando a frustração de perder todo o progresso da campanha em uma derrota.

### 5.4. Mini-Header & Notificação Visual ([`MainLayout.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Layout/MainLayout.razor))
* **Notificação Toast**: Um badge retrô verde piscante no canto superior direito: `💾 CHECKPOINT SALVO!`.
* **Botão no Mini-Header**: `💾 [ SALVAR / CARREGAR ]` visível em qualquer tela de jogo para salvamentos manuais rápidos.

---

## 6. Testes Unitários

Foram adicionados novos testes unitários em [`HellcifeBit.Core/Tests/CoreTests.cs`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Core/Tests/CoreTests.cs):
1. `SaveGameService_CriarESerializar_PreservaDadosECampanha`: Valida a integridade de serialização e restauração de campanha, mapas, estágios, estatísticas e personagens.
2. `SaveGameService_PreservaInventarioEEquipamentos`: Valida que poções empilhadas, armas equipadas e armaduras restauram corretamente a Classe de Armadura (CA).
3. `SaveGameService_PreservaNecromanteESpells`: Valida a compatibilidade com a nova classe secreta Necromante, seus feitiços e equipamentos.

**Resultado dos Testes**: 99 testes aprovados (100% de sucesso).

---

## 7. Painel do Mestre (GM) & Seletor de Mapas / Estágios

Para testes ágeis de balanceamento e escolha livre do ponto de partida da campanha pelo GM:
* **Acesso**:
  * Disponível em `/gm` com atalhos em `Index.razor`, `Lobby.razor` e no mini-header permanente de `MainLayout.razor` (`👁️ [ GM ]`).
  * Desbloqueio direto por senha mestre (`hellcife2026`) ou autenticação JWT de Mestre.
* **Seletor de Mapas**:
  * Navegação entre os 6 Mapas oficiais (Ipsep, Ibura, Araçá, Afogados, Cais Estelita, Museu de Arte).
* **Seletor de Estágios**:
  * Visualização de miniaturas de imagem, lore de cada estágio, NPCs presentes e lista de monstros previstos.
* **Seleção de Grupo para Teste**:
  * *Grupo Supremo do Mestre*: Necromante (Nv. 5) + Guerreiro (Nv. 5) totalmente equipados.
  * *Grupo Adaptado*: Aventureiros automaticamente escalados ao nível recomendado daquele mapa.
  * *Manter Grupo Atual*: Preserva os heróis já carregados em memória.
* **Ações de Início**:
  * `[ INICIAR CAMPANHA NESTE ESTÁGIO ]`: Navega para a história da fase e gera um auto-save imediatamente.
  * `[ PULAR HISTÓRIA E IR DIRETO AO COMBATE ]`: Entra direto na arena de batalha do estágio selecionado.
  * `[ SALVAR COMO CHECKPOINT ]`: Atualiza o save padrão para que o botão 'Continuar Campanha' no menu aponte para essa fase.


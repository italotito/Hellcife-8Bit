# Painel do Mestre (GM) - Seletor de Mapas e Estágios da Campanha

**Data da Implementação:** 27 de Outubro de 2026  
**Módulo:** `HellcifeBit.Blazor` / `HellcifeBit.Core`  
**Autor:** Antigravity (Google DeepMind) & Equipe Hellcife 8-Bit  

---

## 1. Visão Geral e Objetivo

Esta atualização introduz um **Seletor Avançado de Mapas e Estágios** dentro do **Painel de Controle do Mestre (GM)** (`/gm`). 

O objetivo principal é conceder ao Mestre a capacidade de:
1. **Escolher livremente qualquer mapa (1 ao 6)** e qualquer estágio para iniciar a campanha.
2. **Realizar testes rápidos de balanceamento**, combate e diálogos sem precisar progredir linearmente do início do jogo.
3. **Pular cutscenes e introduções narrativas**, caindo diretamente na arena de combate com monstros gerados e iniciativa já calculada.
4. **Configurar grupos de heróis de teste sob demanda**, incluindo a classe secreta **Necromancer** em nível 5 ou aventureiros escalados ao nível recomendado do mapa.
5. **Persistir o ponto inicial escolhido como Checkpoint Oficial** no sistema de auto-save (`hellcife_autosave`), permitindo que a campanha seja retomada do Menu Principal.

---

## 2. Diagrama de Fluxo do Modo Mestre

```mermaid
flowchart TD
    GM[Acesso ao Painel GM /gm] --> Auth{Autenticado como Mestre?}
    Auth -- Não --> Senha[Desbloqueio com Senha: hellcife2026]
    Senha --> Painel[Painel do Mestre Aberto]
    Auth -- Sim --> Painel

    subgraph Seletor [Seletor de Campanha do Mestre]
        Painel --> Mapas[1. Escolha do Mapa: 1 ao 6]
        Mapas --> Estagios[2. Escolha do Estágio da Fase]
        Estagios --> Grupo[3. Configuração do Grupo de Teste]
    end

    subgraph Acoes [Ações de Inicialização]
        Grupo --> IniciarHistoria[▶ Iniciar Campanha na História]
        Grupo --> IniciarCombate[⚔️ Pular História e Ir Direto ao Combate]
        Grupo --> SalvarCheckpoint[💾 Salvar como Checkpoint Ativo]
    end

    IniciarHistoria --> Jogo[EstadoJogo: Carrega Mapa/Estágio + Auto-Save]
    IniciarCombate --> Arena[CombateService: Arena Ativa com Monstros e Turnos]
    SalvarCheckpoint --> LocalStorage[(LocalStorage: hellcife_autosave)]
```

---

## 3. Catálogo de Mapas e Estágios Disponíveis

O seletor lê dinamicamente a campanha através de `CampanhaService.CriarCampanhaHellcife()`:

| Mapa | Nome do Mapa | Qtd. Estágios | Nível Sugerido | Destaques / Inimigos / Bosses |
| :--- | :--- | :---: | :---: | :--- |
| **Mapa 1** | **Caos do Ipsep** | 3 Estágios | Nv. 1 | Pneus Amaldiçoados, Gabirus do Canal, Carros de Som Fantasmas. |
| **Mapa 2** | **Ladeiras do Pesadelo (Ibura)** | 3 Estágios | Nv. 2 | Lodo Tóxico, Ratos da Grota, Aberrações dos Alagados. |
| **Mapa 3** | **Lagoa do Araçá - Floresta Sombria** | 3 Estágios | Nv. 3 | Caranguejos Titânicos, Entidades da Névoa, Golems de Lodo. |
| **Mapa 4** | **Inundação em Afogados** | 3 Estágios | Nv. 4 | Bagres Mutantes, Leviatã do Rio Tejipió, Hidro-Colosso Biomecânico. |
| **Mapa 5** | **Cais José Estelita** | 3 Estágios | Nv. 5 | Espectros do Porto, Vampiro Valança, Frequências Piratas de Rádio. |
| **Mapa 6** | **Museu de Arte do Nordeste** | 3 Estágios | Nv. 6 | Toca-Fitas do Juízo, Esculturas Possuídas, Fenda das Fitas K7 Cósmicas. |

---

## 4. Configuração de Grupos de Aventureiros

O GM pode escolher como deseja entrar na fase através de 3 modos:

1. 💀 **Grupo Supremo do Mestre (Necromancer Nv. 5 + Guerreiro Nv. 5)**:
   * **Necromancer**: Dano sempre máximo, feitiços infalíveis, `Toque Necrótico`, `Raio da Podridão`, `Míssil Arcano`, `Foice de Ossos e Almas` e manto das trevas.
   * **Guerreiro**: Nível 5 com **Ataque Extra** (2 ataques por turno), CA elevada e facões forjados no mangue.
   * *Ideal para*: Varrer qualquer mapa rapidamente para validar eventos e triggers.

2. 🛡️ **Nível Recomendado do Mapa (Escalado)**:
   * Gera personagens cujo nível de XP corresponde à dificuldade do mapa escolhido (Nv. 1 para Ipsep até Nv. 6 para o Museu de Arte).

3. 👥 **Manter Grupo Atual**:
   * Preserva intactos os heróis que já estiverem carregados na memória do jogador/sessão.

---

## 5. Arquivos e Código Implementado

### 5.1. [`HellcifeBit.Blazor/Pages/PainelGM.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Pages/PainelGM.razor)
* Interface visual com grade de cards de mapas e estágios.
* Exibição de miniaturas de imagem (`ImagemFundo`), lore, badges de NPCs e monstros.
* Form de desbloqueio com senha direta (`hellcife2026`) para testes locais sem login.
* Métodos: `SelecionarMapa(int index)`, `SelecionarEstagio(int index)`, `PrepararGrupoEscolhido()`, `IniciarNoEstagio(bool diretoNoCombate)` e `SalvarComoCheckpointAtivo()`.

### 5.2. [`HellcifeBit.Blazor/Services/EstadoJogo.cs`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Services/EstadoJogo.cs#L284-L330)
* Adicionado o método `IniciarCampanhaNoEstagio(...)`:
  ```csharp
  public void IniciarCampanhaNoEstagio(
      int mapaIndex, 
      int estagioIndex = 0, 
      List<Personagem>? grupoCustomizado = null, 
      bool diretoNoCombate = false)
  ```
  Posiciona os índices `MapaAtualIndex` e `EstagioAtualIndex`, injeta os heróis configurados, salva o checkpoint no LocalStorage e define a tela de destino (`Historia` ou `Combate`).

### 5.3. Atalhos de Acesso ao Painel GM
* [`Index.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Pages/Index.razor#L68-L74): Botão `👁️ [ PAINEL DO MESTRE (GM) ]` no menu principal.
* [`MainLayout.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Layout/MainLayout.razor#L24-L32): Botão `👁️ [ GM ]` adicionado ao mini-header permanente visível durante qualquer etapa do jogo.
* [`Lobby.razor`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/Pages/Lobby.razor#L62-L68): Botão de atalho para o GM acessar suas ferramentas direto da sala multiplayer.

### 5.4. Estilos CSS ([`HellcifeBit.Blazor/wwwroot/css/app.css`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Blazor/wwwroot/css/app.css#L1435-L1525))
* Classes criadas:
  * `.gm-seletor-container`: Moldura cyberpunk em degradê escuro com bordas vermelhas.
  * `.gm-mapas-grid` e `.gm-mapa-btn`: Grade responsiva com seleção ativa em neon dourado (`#ffd700`).
  * `.gm-estagios-grid` e `.gm-estagio-card`: Cards dos estágios com destaque neon ciano (`#00ffff`).
  * `.gm-badge`: Etiquetas coloridas para NPCs (`.npc`), Monstros (`.monstro`) e Cutscenes (`.video`).

---

## 6. Resultados dos Testes e Integridade

* **Compilação da Solução**: 0 erros, 0 avisos via `dotnet build`.
* **Suíte de Testes Automatizados**: 99 testes unitários executados com 100% de aprovação (`dotnet test`).
* **Servidor Local**: Ativo na porta `5236` (`http://localhost:5236`).

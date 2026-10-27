# 🎮 Hellcife-8Bit — Plano de Melhorias
> Universo: **Mangue Invertido** · D&D + Stranger Things + Lovecraft · Recife bairrista  
> Stack: Blazor WebAssembly · C# .NET 8 · SignalR · Pixel Art 8-bit

---

## 📊 Estado Atual do Jogo

```mermaid
flowchart LR
    A[Login/Registro] --> B[Seleção de Personagem]
    B --> C[Lobby Multiplayer]
    C --> D[Combate em Turnos]
    D --> E[Resultado/XP]
    D --> F[Painel GM]

    style A fill:#2d5a27,color:#fff
    style B fill:#2d5a27,color:#fff
    style C fill:#5a4d27,color:#fff
    style D fill:#2d5a27,color:#fff
    style E fill:#5a4d27,color:#fff
    style F fill:#5a2727,color:#fff
```

| Sistema | Status | Observação |
|---|---|---|
| Login / Registro | ✅ Funcional | JWT + ASP.NET Identity |
| Seleção de Personagem (10 classes) | ✅ Funcional | Raça, classe, nome |
| Lobby Multiplayer (SignalR) | ⚠️ Parcial | Conexão funciona, mas UI básica |
| Combate em turnos | ✅ Funcional | Ataque físico, magia, condições, loot |
| Inventário & Itens | ✅ Funcional | 100+ itens nível 1-10, equipar/usar |
| Mapas (background visual) | ✅ Visual | 15+ mapas pixel art; sem navegação interativa |
| Progressão de Nível | ⚠️ Parcial | XP existe, levelup sem animação/feedback |
| Sistema de Magia | ✅ Funcional | Slots de feitiço, MagiaService |
| Painel GM | ⚠️ Básico | Controles simples, sem ferramentas avançadas |
| NPCs / Diálogo | ❌ Ausente | Modelos existem na lore, sem UI de diálogo |
| Loja / Economia | ❌ Ausente | Ouro no personagem, mas sem tela de compra |
| História / Narrativa | ⚠️ Parcial | Historia.razor existe mas estático |
| Audio / SFX | ❌ Ausente | Nenhum som implementado |
| Animações de combate | ⚠️ Mínimo | Só "piscar" de dano (CSS class) |
| Condições de Status | ✅ Modelado | EfeitosCondicao.cs funcional |

---

## 🗺️ Plano de Melhorias — 5 Fases

> [!IMPORTANT]
> As fases estão ordenadas por **impacto imediato na experiência do jogador**. Cada fase pode ser implementada de forma independente.

---

## FASE 1 — Impacto Visual Imediato 🎨
*Tempo estimado: 1-2 sessões · Sem risco de quebrar o jogo*

### 1.1 — Animações de Combate com CSS ✅ CONCLUÍDO
**Status:** ✅ **Implementado e Testado**
- Shake de impacto 8-bit (`card-shake-impact`) ao ser atingido
- Números flutuantes retrô arcade (+15 🗡️, ⚡ CRÍTICO! -28, 💨 ERROU!, 💀 FUMBLE!)
- Flash e pulso esmeralda (`card-heal-glow`) com números flutuantes de cura (+35 🌿 / +18 💖)
- Evolução de sprites para nível 4+ (`_nivel4.png`)
- Sincronização em tempo real tanto localmente quanto via SignalR

---

### 1.2 — Tela de Level Up ✅ CONCLUÍDO
**Status:** ✅ **Implementado e Testado**
- Modal retrô 8-bit com glow dourado (`modal-levelup-backdrop` + `modal-levelup-box`)
- Resumo de atributos: evolução de HP Máximo, bônus de proficiência e slots de magia
- Lista de novas habilidades aprendidas (Nível 3: Habilidade Especial, Nível 5: Ataque Extra)
- Vitrine de recompensa com o item temático balanceado criado por `CatalogoItens` e arte pixel art
- Botão neon para reivindicar os poderes e auto-equipar/adicionar ao inventário
- Fanfarra sintetizada via Web Audio API 8-bit (zero arquivos externos necessários)
- Integrado em `Combate.razor` e `Resultado.razor`

---

### 1.3 — Mapa Interativo com Estágios Visuais
**Por que?** Os 15 mapas pixel art existem mas são só backgrounds estáticos — sem senso de progressão.

```
Implementar:
- Barra de progresso de mapa ("Estágio 2/4")
- Miniatura do mapa com "ponto atual" piscando
- Transição de fade-in entre estágios
- Nome do estágio atual em destaque (ex: "⚔ LAGOA DO ARAÇÁ — Setor 2")
```
**Arquivo:** `Combate.razor` + `app.css`

---

### 1.4 — Cards de Personagem Melhorados
**Por que?** `FichaPersonagemCard.razor` mostra HP/nome mas falta classe visual e ícone de sprite.

```
Implementar:
- Sprite do personagem (PNG da classe) ao lado do nome
- Badge colorida por classe (Guerreiro=vermelho, Mago=roxo, etc.)
- Ícone dos status conditions ativos (☠️ Envenenado, 🔥 Em Chamas, ❄️ Congelado)
- Tooltip com os atributos ao passar o mouse
```
**Arquivo:** `FichaPersonagemCard.razor` + `FichaMonstroCard.razor`

---

## FASE 2 — Gameplay Core Completar 🎲
*Tempo estimado: 2-3 sessões · Melhora direta a jogabilidade*

### 2.1 — Sistema de Diálogo com NPCs ✅ CONCLUÍDO
**Status:** ✅ **Implementado e Testado**
- Componente retro arcade `DialogoNPC.razor` com moldura ciano neon e scanlines
- Efeito Typewriter letra por letra com clique para pular instantaneamente e cursor `▼`
- Árvores de diálogo ramificadas com opções de resposta temáticas por morador
- Concessão de recompensas reais integradas: cura de HP em massa, ganho de XP e itens temáticos
- NPCs lendários enriquecidos (Dona Mocinha das Ervas, Mestre Zezinho Barqueiro, Pai Tobias de Xangô, DJ Tubarão)
- Visualizador do Card colecionável do NPC integrado ao diálogo
- Integrado na tela de narrativa (`Historia.razor`) e nos estágios de combate (`Combate.razor`)

---

### 2.2 — Loja / Mercado do Mangue
**Por que?** Os personagens acumulam Ouro mas não têm como gastar.

```
Implementar:
- Página Loja.razor acessível entre combates
- NPCs vendedores por mapa (ex: "Dona Mocinha das Ervas" no Araçá)
- Filtro por tipo (Armas, Armaduras, Poções, Acessórios)
- Comprar item → desconta ouro → adiciona ao inventário
- Vender item → ganha 50% do preço
```
**Arquivo Novo:** `Loja.razor`  
**Integração:** `CatalogoItens.cs` (já tem todos os preços!) + `Personagem.Ouro`

---

### 2.3 — Sistema de Descanso Aprimorado
**Por que?** `DescansoService.cs` existe mas não tem UI dedicada — jogadores não sabem que podem descansar.

```
Implementar:
- Botão "Acampar" visível entre batalhas
- Modal com opções: Descanso Curto (1h, recupera HP parcial) / Longo (8h, recupera tudo)
- Custo: Recursos (Rações / Garrafada / Caldo de Cana do inventário)
- Animação de fogueira pixel art durante o descanso
- Log narrativo: "O grupo descansa às margens do Capibaribe..."
```
**Arquivo:** `Combate.razor` + novo `ModalDescanso.razor`

---

### 2.4 — Habilidades Especiais por Classe (Ativas)
**Por que?** Toda classe tem identidade na lore mas o combate é genérico para todas.

```
Implementar botões especiais no turno do jogador:
- Guerreiro: "Fúria do Mangue" (+2d6 dano, perde AC por 1 turno)
- Mago: "Tempestade Arcana" (dano em área em todos os inimigos)
- Ladino: "Facada pelas Costas" (dano duplo se inimigo distracted)
- Clérigo: "Bênção de Xangô" (cura 1d8 em aliado)
- Paladino: "Smite do Mangue" (+2d8 radiante no próximo ataque)
- Druida: "Forma de Caranguejo" (transforma por 3 turnos)
- Bardo: "Inspiração de Forró" (aliado ganha +1d6 no próximo teste)
- Monge: "Golpe Espiritual" (toque que ignora armadura)
- Ranger: "Flecha Guiada" (ataque com vantagem)
- Feiticeiro: "Sorcery Point" (metamagic simplificado)
```
**Arquivo:** `Combate.razor` + `CombateService.cs` + `MotorRpg.cs`

---

## FASE 3 — Multiplayer & Social 🌐
*Tempo estimado: 2-3 sessões · Eleva a experiência cooperativa*

### 3.1 — Lobby Melhorado
**Por que?** O Lobby atual é funcional mas visualmente básico.

```
Implementar:
- Avatar pixel art de cada classe ao lado do nome do jogador
- Status visual: Pronto ✅ / Não pronto ⏳
- Chat de texto no lobby
- Sala compartilha o mapa selecionado pelo Host com preview
- Countdown animado antes da batalha começar ("3... 2... 1... ⚔️")
```
**Arquivo:** `Lobby.razor` + `GameHub.cs`

---

### 3.2 — Painel do GM Completo
**Por que?** `PainelGM.razor` está muito básico — o GM não tem controle real da narrativa.

```
Implementar:
- Adicionar monstros manualmente (lista do bestiário)
- Alterar HP/status de qualquer criatura em tempo real
- Enviar mensagem narrativa para todos ("Uma figura emerge das sombras...")
- Tocar efeito sonoro para todos (rugido, passos, trovão)
- Revelar/esconder NPCs no mapa
- Rolar dados secretos (apenas o GM vê o resultado)
```
**Arquivo:** `PainelGM.razor` + `GameHub.cs`

---

### 3.3 — Sistema de Reações em Tempo Real
**Por que?** Jogadores observam sem poder interagir quando não é o turno deles.

```
Implementar:
- Emojis de reação rápida (👏 🎲 💀 🔥 😱) que aparecem na tela de todos
- "Incentivo" — jogador fora de turno pode apoiar aliado (bônus +1 no próximo ataque)
- Notificações push de turno ("Sua vez, [Nome]!")
```
**Arquivo:** `Combate.razor` + `GameHub.cs`

---

## FASE 4 — Conteúdo & Progressão 📖
*Tempo estimado: 3-4 sessões · Amplia a re-jogabilidade*

### 4.1 — Sistema de Missões / Quests
**Por que?** Não há objetivo de médio prazo — o jogo parece episódico sem progressão.

```
Implementar:
- 3 missões por mapa (principal + 2 secundárias)
- Tracker visual de missões no canto da tela
- Recompensas: XP bônus, item exclusivo, desbloqueio de lore
- Missões temáticas do Mangue Invertido:
  * "Salve o Mestre Zezinho Barqueiro" (Araçá)
  * "Destrua o Altar do Caranguejo Cósmico" (Afogados)
  * "Colete 3 amostras de lama do Tejipió" (qualquer mapa)
```
**Arquivo Novo:** `QuestService.cs` + `PainelMissoes.razor`

---

### 4.2 — Bestiário / Codex do Mangue
**Por que?** Os 30+ monstros têm lore rica mas o jogador nunca a vê.

```
Implementar:
- Página Bestiario.razor (desbloqueada ao derrotar inimigo pela 1ª vez)
- Card de cada monstro: sprite, nome, descrição lore, fraquezas, loot
- Contador "X/30 criaturas descobertas"
- Easter eggs: lore secreta ao derrotar boss pela 1ª vez
```
**Arquivo Novo:** `Bestiario.razor`  
**Integração:** `Monstro.cs` (adicionar `DescricaoLore`, `JaEncontrado`)

---

### 4.3 — Conquistas (Achievements)
**Por que?** Incentivam re-jogabilidade e são baratas de implementar.

```
25 conquistas temáticas:
- "Primeiro Sangue" — completar o tutorial
- "Caranguejo Duro" — sobreviver com 1 HP
- "Garrafada Sagrada" — curar com poção 5 vezes
- "Mestre do Mangue" — completar todos os mapas
- "Encantador de Cobras" — matar inimigo com veneno
- "Não Mexe Não!" — completar batalha sem ser atingido
- "Recifense Raiz" — jogar todos os 10 personagens
... etc.
```
**Arquivo Novo:** `ConquistasService.cs` + modal de notificação

---

### 4.4 — Novos Mapas / Dungeons
**Por que?** Há lore detalhada para mapas que ainda não foram implementados.

```
Mapas pendentes de gameplay (imagens já existem):
- Mapa 5: Morro do Ibura (já tem imagem Mapa_IburadeBaixo_Invertido1.png)
- Mapa 6: Ladeira da Misericórdia (Mapa_Ladeira_Invertido.png)
- Dungeon Boss: Marco Zero Invertido (Mapa_MarcoZero_InvertidoFull.png)
```
**Arquivo:** `CampanhaService.cs` + `FichaService.cs`

---

## FASE 5 — Polimento & Imersão 🎵
*Tempo estimado: 1-2 sessões · O "charme" final*

### 5.1 — Sistema de Áudio
**Por que?** Som é responsável por ~50% da imersão em jogos.

```
Implementar via Web Audio API (JavaScript interop):
- Trilha sonora ambiente por mapa (loopada)
  * Mangue: sons de água + sapo + vento
  * Boss: batida de maracatu + distorção lovecraftiana  
  * Vitória: trecho de forró elétrico 8-bit
- SFX de combate:
  * Espada: "clash"
  * Magia: whoosh + impacto
  * Dano: grunt
  * Cura: ding suave
  * Morte de monstro: growl
- Controle de volume no canto da tela (🔊/🔇)
```
**Arquivo Novo:** `AudioService.cs` + `audio.js` em wwwroot

---

### 5.2 — Tela de Título Animada
**Por que?** A Index.razor atual é estática — a primeira impressão é crucial.

```
Implementar:
- Logo "HELLCIFE" com efeito de glitch pixel art
- Background: mapa do Marco Zero sendo "invertido" com animação CSS
- Chuva de pixels verdes caindo (Matrix-style, mas mangue)
- Créditos animados rolando (nomes, créditos de Recife)
- Easter egg: sequência de teclas (Konami code) libera personagem secreto
```
**Arquivo:** `Index.razor` + `app.css`

---

### 5.3 — Sistema de Save & Load de Campanha
**Por que?** Atualmente perder conexão significa perder o progresso.

```
Implementar:
- Serialização do estado da campanha (mapa, XP, inventário) no LocalStorage
- Auto-save a cada combate finalizado
- Tela "Continuar Aventura" ao fazer login
- Export/Import de campanha como JSON (para o GM compartilhar)
```
**Arquivo:** `FichaService.cs` + `LocalStorageService.cs` (novo)

---

### 5.4 — Fim de Campanha & Créditos
**Por que?** Não há final definido — o jogo não tem "conclusão".

```
Implementar:
- Cutscene final ao derrotar o Boss do Marco Zero Invertido
- Texto narrativo épico: "Recife respirou. A Fenda fechou... por enquanto."
- Slideshow de arte dos locais visitados
- Créditos com os nomes dos personagens jogados
- Opção: "Nova Campanha+" (modo mais difícil, mantém nível)
```
**Arquivo:** Novo `Creditos.razor` + trigger em `CampanhaService.cs`

---

---

## 🐛 Bugs Críticos Identificados (Corrigir Primeiro)

> [!CAUTION]
> Estes bugs afetam diretamente a jogabilidade e devem ser corrigidos **antes** de qualquer nova feature.

| # | Bug | Arquivo(s) | Impacto | Status |
|---|---|---|---|---|
| 🔴 1 | **Feitiços com `UsaAtaqueMagico=true` causam dano garantido sem rolar d20 contra CA** — Raio de Gelo, Raio de Fogo nunca erram | `MagiaService.cs` | CRÍTICO | ✅ **CORRIGIDO** |
| 🔴 2 | **`Thread.Sleep()` no `RolarComAnimacao` congela o navegador inteiro** (Blazor é monothread) | `MotorRpg.cs` | CRÍTICO | ✅ **CORRIGIDO** |
| 🔴 3 | **Jogador sempre ataca o 1º monstro da lista** — sem seleção de alvo na UI | `Combate.razor` | ALTO | ✅ **CORRIGIDO** |
| 🔴 4 | **`Thread.Sleep()` — substituir por `Task.Delay` + `await`** para a animação do dado | `MotorRpg.cs` | ALTO | ✅ **CORRIGIDO** |
| 🟡 5 | **Poções sem custo de ação** — pode usar infinitas no mesmo turno | `PainelInventario.razor` | MÉDIO | ⏳ Pendente |
| 🟡 6 | **Tag `<div>HERÓIS</div>` duplicada** na arena de combate | `Combate.razor` L37-38 | BAIXO | ✅ **CORRIGIDO** |
| 🟡 7 | **Desvantagem de "Esquivar" não chega ao cálculo da IA** do monstro | `CombateService.cs` + `Combate.razor` | MÉDIO | ✅ **CORRIGIDO** |
| 🟡 8 | **Míssil Arcano**: causa apenas `1d4` em vez de `3×(1d4+1)` separados | `Feitico.cs` + `MagiaService.cs` | MÉDIO | ✅ **CORRIGIDO** |
| 🟡 9 | **Monstros só usam a ação `[0]`** — ações alternativas ignoradas | `Combate.razor` `ExecutarTurnoMonstro` | MÉDIO | ✅ **CORRIGIDO** |
| 🟡 10 | **`TestarConcentracao()` nunca chamado** ao receber dano — concentração nunca quebra | `CombateService.cs` + `MagiaService.cs` | MÉDIO | ✅ **CORRIGIDO** |
| 🟡 11 | **Sair da sala multiplayer** não chama `SairDaSalaAsync()` para jogadores não-host | `Resultado.razor` | MÉDIO | ⏳ Pendente |
| 🟢 12 | **Painel GM 100% mockado** — dados de jogadores são hardcoded | `PainelGM.razor` | BAIXO | ⏳ Pendente |

---

## 📋 Resumo das Prioridades

| # | Melhoria | Impacto | Esforço | Fase |
|---|---|---|---|---|
| 1 | Animações de Combate | ⭐⭐⭐⭐⭐ | 🔧 Baixo | 1 |
| 2 | Habilidades por Classe | ⭐⭐⭐⭐⭐ | 🔧🔧 Médio | 2 |
| 3 | Diálogo com NPCs | ⭐⭐⭐⭐⭐ | 🔧🔧 Médio | 2 |
| 4 | Tela de Level Up | ⭐⭐⭐⭐ | 🔧 Baixo | 1 |
| 5 | Loja do Mangue | ⭐⭐⭐⭐ | 🔧🔧 Médio | 2 |
| 6 | Sistema de Áudio | ⭐⭐⭐⭐ | 🔧🔧 Médio | 5 |
| 7 | Mapa Interativo Visual | ⭐⭐⭐⭐ | 🔧 Baixo | 1 |
| 8 | Painel GM Completo | ⭐⭐⭐ | 🔧🔧 Médio | 3 |
| 9 | Bestiário / Codex | ⭐⭐⭐ | 🔧 Baixo | 4 |
| 10 | Sistema de Missões | ⭐⭐⭐ | 🔧🔧🔧 Alto | 4 |
| 11 | Conquistas | ⭐⭐⭐ | 🔧🔧 Médio | 4 |
| 12 | Lobby Melhorado | ⭐⭐⭐ | 🔧🔧 Médio | 3 |
| 13 | Sistema de Save | ⭐⭐⭐ | 🔧🔧 Médio | 5 |
| 14 | Cards Melhorados | ⭐⭐⭐ | 🔧 Baixo | 1 |
| 15 | Novos Mapas | ⭐⭐ | 🔧🔧🔧 Alto | 4 |
| 16 | Tela de Título | ⭐⭐ | 🔧 Baixo | 5 |
| 17 | Reações em Tempo Real | ⭐⭐ | 🔧🔧 Médio | 3 |
| 18 | Fim de Campanha | ⭐⭐ | 🔧🔧🔧 Alto | 5 |

---

## 🚀 Sugestão de Próxima Sessão

**Começo Rápido e Alto Impacto — Fase 1:**

1. **Animações de combate** (floating damage numbers + shake)  
2. **Tela de Level Up** (modal com brilho dourado)  
3. **Cards melhorados** (sprite da classe + status conditions visíveis)

> [!TIP]
> Quer implementar tudo de uma vez? Use o comando `/goal` para que eu rode a implementação completa sem parar até finalizar.

---

*Gerado em: 2026-10-18 · Hellcife-8Bit v0.3 — Mangue Invertido*

# 🎮 Próximo Passo: Tornar o Jogo Jogável no Computador

## Contexto Atual

```
HellcifeBit.Core      ← engine completo (63 testes ✅)
HellcifeBit.Demo      ← console funcional ✅
Hellcife-8Bit/        ← frontend 8-bit retro (HTML/CSS) ← já existe!
```

Você já tem tudo que precisa. Falta **conectar** o engine à interface visual.

---

## As 3 Opções de Arquitetura

| | **A — Blazor WASM** | **B — WPF Desktop** | **C — API + HTML** |
|--|--|--|--|
| Roda em | Navegador | Windows | Navegador |
| Engine C# | Referência direta ✅ | Referência direta ✅ | Via HTTP (JSON) |
| CSS 8-bit existente | Importa direto ✅ | Não reutiliza | Reutiliza ✅ |
| Instalação p/ jogar | Nenhuma (abre o browser) | `.exe` ou `dotnet run` | `dotnet run` |
| Multiplayer futuro | Sim (SignalR) | Difícil | Sim (SignalR) |
| Complexidade | Média | Baixa | Alta |

---

## ⭐ Recomendação: Blazor WebAssembly

**Por quê é o caminho certo para você:**

1. **Reutiliza tudo** — o CSS `Press Start 2P`, os efeitos `glitch`, `scanlines`, `neon-button` entram direto
2. **Zero tradutor** — o motor C# compila para WebAssembly e roda no browser. Não há API, não há JSON
3. **Para jogar:** `dotnet run` → abre `http://localhost:5000` no browser
4. **Para distribuir:** `dotnet publish` gera uma pasta com `index.html` que roda em qualquer servidor estático (GitHub Pages, Netlify grátis)
5. **Multiplayer futuro pronto** — SignalR funciona nativamente no Blazor

---

## Plano de Implementação em 4 Etapas

### Etapa 1 — Criar projeto Blazor WASM (30 min)
```
t:\estudos\code\C#\HellcifeBit.Blazor\
```
- Novo projeto `Microsoft.NET.Sdk.BlazorWebAssembly`
- Adiciona referência ao `HellcifeBit.Core`
- Importa `style.css` e fontes do projeto `Hellcife-8Bit`

### Etapa 2 — Tela de Personagem (2-3h)
Componente Blazor `FichaPersonagem.razor`:
- Atributos (FOR, DES, CON…) com valores editáveis
- Barra de HP animada (estilo 8-bit)
- Lista de feitiços conhecidos
- Botão `[ ROLAR D20 ]` chamando `MotorRpg.Rolar(20)`

### Etapa 3 — Tela de Combate (3-4h)
Componente `ArenaDeGuerra.razor`:
- Grade de iniciativa com sprites ASCII das criaturas
- Log de combate com scroll automático e cores (como no demo)
- Botões de ação: `[ ATACAR ]` `[ CONJURAR ]` `[ DEFENDER ]`
- HP bars atualizando em tempo real via `StateHasChanged()`

### Etapa 4 — Menu + Encontros (1-2h)
- Tela inicial usando o `index.html` existente como referência
- Seleção de personagem (Guerreiro / Mago / Ladino)
- Seleção de encontro (Goblin / Esqueleto / Personalizado)
- Persistência da ficha via `localStorage` (JSON que já funciona)

---

## O Que Fica Pronto ao Final

```
┌──────────────────────────────────────────────────────┐
│  HELLCIFE 8-BIT — O MANGUE INVERTIDO                │
│  ████████████████████████████████████░░░░           │
│  [ ENTRAR NO MANGUE ]                               │
│                                                      │
│  ┌── ARENA ──────────────────────────────────────┐  │
│  │  🛡 Thorin   [████████░░] 10/12 HP            │  │
│  │  🧙 Gandalf  [██████████]  7/7  HP | Slots:2  │  │
│  │      VS                                        │  │
│  │  👺 Grak     [░░░░░░░░░░]  0/7  HP ☠          │  │
│  │  💀 Kragg    [███░░░░░░░]  4/13 HP            │  │
│  │                                                │  │
│  │  > Gandalf conjura Míssil Mágico!              │  │
│  │  > 💥 Grak sofre 14 de dano → MORTO           │  │
│  ├──────────────────────────────────────────────┤  │
│  │ [ ATACAR ] [ CONJURAR ] [ DEFENDER ] [ FUGIR ]│  │
│  └────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────┘
```

---

## Quanto Tempo Até Ser Jogável?

| Etapa | Tempo estimado |
|-------|---------------|
| Setup Blazor + importar CSS | 30 min |
| Tela de personagem básica | 2-3h |
| Arena de combate funcional | 3-4h |
| Menu e encontros | 1-2h |
| **Total** | **~1 dia de trabalho** |

> [!TIP]
> A Etapa 3 (combate) é onde o jogo "nasce" — priorizaria chegar lá o mais rápido possível, com telas simples mas funcionais.

> [!NOTE]
> O CSS `glitch`, `scanlines` e `neon-button` do projeto `Hellcife-8Bit` já estão prontos. A interface vai ter cara de jogo desde o primeiro componente.

---

## Quer começar agora?

Posso criar a **Etapa 1** imediatamente:
1. Gerar o projeto Blazor WASM
2. Conectar ao `HellcifeBit.Core`
3. Importar o CSS 8-bit existente
4. Criar o primeiro componente funcional (`FichaPersonagem.razor`)

Só confirmar e começo.

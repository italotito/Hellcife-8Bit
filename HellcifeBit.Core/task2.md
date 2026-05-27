# Task: Corrigir Falhas Críticas — HellcifeBit.Core

## Fase 1: Falhas Críticas ✅

- `[x]` **Fix 1** — Death Saving Throws (`Personagem.cs`)
  - `[x]` Adicionar props: `EstaMorto`, `Estabilizado`, `SucessosMorte`, `FalhasMorte`
  - `[x]` Corrigir `EstaVivo` → `!EstaMorto`
  - `[x]` Adicionar métodos: `RegistrarSucessoMorte()`, `RegistrarFalhaMorte(critico)`, `ResetarTestesDeMorte()`
  - `[x]` Atualizar `ReceberDano()` com morte instantânea e estado morrendo
- `[x]` **Fix 2** — `Curar()` com HP = 0 (`Personagem.cs`)
  - `[x]` Remover guard `!EstaVivo`, substituir por `EstaMorto`
  - `[x]` Resetar death saves ao curar personagem inconsciente
- `[x]` **Fix 3** — Serialização JSON quebrada (`Personagem.cs`)
  - `[x]` Adicionar propriedades `[JsonPropertyName]` writable para `_inventario` e `_condicoes`
  - `[x]` Marcar `Inventario` e `Condicoes` com `[JsonIgnore]`
- `[x]` **Fix 4** — CA com limite de Destreza (`Personagem.cs`)
  - `[x]` `RecalcularCA()` usar `LimiteDestreza` da armadura equipada no inventário
  - `[x]` Chamar `RecalcularCA()` em `AdicionarItem` / `RemoverItem`
- `[x]` **Fix 5** — Loop infinito em `FinalizarTurno()` (`CombateService.cs`)
  - `[x]` Adicionar guard de `EmCombate` no início
  - `[x]` Adicionar contador de segurança anti-loop
  - `[x]` Chamar `VerificarFimCombate()` em `FinalizarTurno()`
  - `[x]` Adicionar `RealizarTesteDeMorte(Personagem)` ao `CombateService`
  - `[x]` Atualizar `ResolverAtaque()` para falhas duplas em crítico sobre personagem morrendo
- `[x]` **Fix 6** — Atualizar `ICriatura` com `EstaMorto`/`EstaMorrendo` (`ICriatura.cs`)
- `[x]` **Fix 7** — Atualizar testes (`CoreTests.cs`) — **43/43 passando** ✅

## Fase 2: Lacunas de Jogabilidade (próxima etapa)
- `[ ]` Sistema de Magia (modelo `Feitico`, consumo de slots)
- `[ ]` Descanso Curto / Longo
- `[ ]` Efeitos reais de Condições
- `[ ]` Proficiências de salvaguarda em Monstros
- `[ ]` Ações Bônus e Reações


Demo rodando perfeitamente! ✅

O output desta run mostra:

Gandalf ficou agonizando (💀 AGONIZ.) durante o combate — os testes de morte foram acionados
Vitória dos heróis com banner renderizado corretamente ╔════╗
Descanso Longo: Gandalf recuperou de 0 → 7/7 HP e os slots foram recarregados
3 rodadas de combate, 5 dados lançados pelo motor global
Resumo — Console Demo pronto
Para jogar, rode em qualquer terminal:

powershell
cd t:\estudos\code\C#\HellcifeBit.Demo
dotnet run
O que a demo exercita
Sistema	Demonstrado
Iniciativa	Grak, Gandalf, Thorin, Kragg rolam e ordenam
MÍSSIL ARCANO	3 dardos de 1d4+1, consumo de slot, kill do Goblin
Raio de Gelo	Truque (sem slot), continua atacando após slots zerados
Cura	Gandalf prioriza curar aliados a <40% HP
Testes de Morte	Gandalf a 0 HP entra em agonizando e faz testes
Barra de HP	Barras ████░░ atualizadas a cada rodada
Descanso Longo	HP completo + slots restaurados ao final


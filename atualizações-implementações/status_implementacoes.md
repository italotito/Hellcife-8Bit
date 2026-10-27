# Status das Implementações — Hellcife-8Bit

> Última atualização: 2026-09-29

---

## ✅ Concluído nesta sessão

### 🔍 Verificações Realizadas

| Item | Status |
|------|--------|
| Enum `TipoDano.Eletrico` e `Trovejante` | ✅ Aliases válidos (já corrigidos anteriormente) |
| Todas as imagens de background dos mapas | ✅ Todas existem em `wwwroot/img/mapas/` |
| NPCs Mapa 1 (Ipsep) — avatars | ✅ Icon1–Icon4 |
| NPCs Mapa 2 (Ibura) — avatars | ✅ HomemDePreto, Icon4–Icon7 |
| NPCs Mapa 3 (Lagoa do Araçá) — avatars | ✅ Icon8–Icon13 |
| NPCs Mapa 4 (Afogados) — avatars | ✅ Icon14–Icon18, Icon7 |
| NPCs Mapa 5 (Cais Estelita) — avatars | ✅ Icon19–Icon23, VampiroValanca.png |
| NPCs Mapa 6 (Museu Nordeste) — avatars | ✅ Icon24–Icon28, Icon7 |
| Sprites monstros — todos os 34 sprites | ✅ 100% cobertura |

### 🖼️ Sprites Gerados (novos)

Todos copiados para `wwwroot/img/sprites/Monstros/`:

| Sprite | Monstro |
|--------|---------|
| `MoradorInfectado.png` | Morador Infectado do Sesi / Afogados / Museu |
| `ColossoDoVazio.png` | Guardião do Coração de Lodo / Hidro-Colosso |
| `ColossoVazio.png` | Colosso do Vazio (Ibura Boss) |
| `EcoDeLama.png` | Eco de Lama / Trio de Forró das Sombras |
| `Goblin.png` | Goblin (padrão D&D) |
| `NoiaDoXie.png` | Noia do Xié |
| `RaizParasita.png` | Raiz Parasita |
| `AberracaoVazio.png` | Aberração do Vazio |
| `CaranguejoMangue.png` | Caranguejo do Mangue Abissal |
| `MuricocaDengue.png` | Muriçoca da Dengue Mutante |
| `CaramujoAbissal.png` | Caracol Abissal |
| `GabiruMutanteVoador.png` | Gabiru Mutante Voador |
| `Esqueleto.png` | Esqueleto |

### 🐛 Bugs Corrigidos

- `"1d5"` → `"1d6"` em `CriarAberracaoDoVazio()` (dado não-padrão D&D)
- `CarangueijoInvertido.png.png` removido (arquivo duplicado)

### 📁 Arquivos Modificados

| Arquivo | Mudança |
|---------|---------|
| `Monstro.cs` | Corrigido `1d5` → `1d6` em AberracaoDoVazio |
| `wwwroot/img/sprites/Monstros/` | +13 sprites novos |

---

## 📋 Estado Atual do Projeto

### Enums
- `TipoDano`: Completo com aliases `Eletrico = Raio`, `Trovejante = Trovao`, `Frio = Gelo`
- Todos os tipos usados nos monstros são válidos

### Campanha (6 Mapas)
| Mapa | NPCs | Sprites | Background |
|------|------|---------|-----------|
| Mapa 1: Ipsep | ✅ | ✅ | `Mapa_Oficina_Invertido.png` |
| Mapa 2: Ibura | ✅ | ✅ | `Mapa_Ladeira_Invertido.png` |
| Mapa 3: Lagoa do Araçá | ✅ | ✅ | `Mapa_Boqueirao_Invertido.png` |
| Mapa 4: Afogados | ✅ | ✅ | `Mapa_IburadeBaixo_Invertido1.png` |
| Mapa 5: Cais Estelita | ✅ | ✅ | `Mapa_CaisEstelita.png` |
| Mapa 6: Museu Nordeste | ✅ | ✅ | `Mapa_MuseuNordeste.png` |

### Sprite Coverage (Monstros)
- **34/34 sprites** referenciados existem em disco ✅

### NPC Avatars
- **Todos os 30+ NPCs** têm `ImagemArquivo` definido ✅
- Icons 1–28 cobertos + sprites especiais (VampiroValanca, HomemDePreto)

---

## ⏳ Pendente

### Build / Testes
- `dotnet` não está no PATH desta máquina — não foi possível rodar `dotnet build` ou `dotnet test`
- Recomendado: executar `dotnet build` manualmente no terminal do VS/rider para verificar

### Melhorias Futuras Sugeridas
- Adicionar sprite para Mapa Final (Recife Antigo / Galo da Madrugada Invertido)
- Considerar sprites para itens (`img/Itens/`)
- Checkpoints inteligentes baseados em nome do estágio (atualmente hardcoded "Casa do Flyer" em Combate.razor)

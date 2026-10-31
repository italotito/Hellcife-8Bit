# 🎨 Novas Artes de Backgrounds de Mapas e Correção de Sprites
## Hellcife 8-Bit — Mangue Invertido

> **Data:** 28 de Outubro de 2026  
> **Escopo:** Auditoria completa de mapas, cenários e monstros sem arte, criação de 9 novas artes de mapa em pixel art 16-bit com identidade única para Lagoa do Araçá e Afogados, correção de referências quebradas e vinculação nos estágios de campanha.

---

## 1. 🔍 Diagnóstico e Auditoria Inicial

Analisando os relatos visuais e os arquivos da campanha, identificou-se que:
1. **Mapa 3 (Lagoa do Araçá)** e **Mapa 4 (Inundação em Afogados)** estavam reutilizando imagens genéricas e placeholders de outros mapas (como o Obelisco do Marco Zero e a Caixa d'água do Boqueirão).
   - O *Mercado Público de Afogados (Área 2)* exibia a praça do Marco Zero invertida.
   - A *Ponte de Ferro do Rio Tejipió (Área 3)* exibia a caixa d'água do Boqueirão com crianças brincando.
2. **Monstros e Personagens:**
   - O monstro `Gabiru Alado` (`Monstro.cs:237`) apontava para `sprites/Monstros/GabiruAlado.png`, arquivo inexistente em disco (o arquivo original chamava-se `GabiruMutanteVoador.png`).
   - Todos os 11 personagens jogáveis e os 31 NPCs da campanha já possuíam sprites e cartões exclusivos.

---

## 2. 🖼️ Novas Artes de Background Criadas (Pixel Art 16-Bit)

Foram criados e adicionados ao diretório `HellcifeBit.Blazor/wwwroot/img/mapas/` os seguintes cenários panorâmicos (1376 × 768 px) com estética retrô 16-bit e horror cósmico manguebeat:

| Arquivo de Imagem | Nome do Estágio | Descrição Visual e Identidade |
| :--- | :--- | :--- |
| `Mapa_LagoaAraca_Invertido.png` | **Lagoa do Araçá** (Área 1, 2 e 4) | Lagoa urbana da Zona Sul tomada pelo delírio cósmico: águas escuras borbulhantes, raízes colossais de manguezal retorcidas como tentáculos, névoa espessa bioluminescente em tons de ciano e roxo, calçadão rachado e postes de vapor de sódio antigos. |
| `Mapa_LagoaAraca_Oasis.png` | **Oásis dos Druidas** (Área 3 - Seguro) | Santuário ancestral no coração do Araçá: águas cristalinas em tons de esmeralda e turquesa, totens de pedra com runas druídicas acesas, vitórias-régias bioluminescentes e partículas douradas de axé. |
| `Mapa_LagoaAraca_Coracao.png` | **O Coração de Lodo** (Área 5 - Chefe) | Epicentro do delírio da lagoa: vórtice cósmico rubro-púrpura no céu tempestuoso, massa central do coração vegetal orgânico pulsando veias carmesim e lodo alienígena. |
| `Mapa_Afogados_MetroSubmerso.png` | **Estação de Metrô Submersa** (Área 1) | Plataforma da Linha Centro em Afogados submersa por água turva até a cintura, dormentes alagados, vagão de trem descarrilado e quebrado com luzes fluorescentes piscando e sinalização *METRÔREC - AFOGADOS*. |
| `Mapa_Afogados_Mercado_Invertido.png` | **Mercado Público de Afogados** (Área 2) | O secular galpão de tijolos de Afogados com arcadas históricas e tesouras de ferro, chão inundado com água de enchente lamacenta, bancas de peixes e ervas submersas, caixotes de madeira flutuantes e letreiro neon clássico. |
| `Mapa_Afogados_PonteTejipio.png` | **Ponte de Ferro do Rio Tejipió** (Área 3) | A lendária ponte ferroviária de ferro rebitado preto resistindo à cheia violenta do Rio Tejipió, águas barrentas em turbilhões com espuma, raios e tempestade no céu noturno de Hellcife, e a silhueta submersa do Leviatã. |
| `Mapa_Afogados_Terreiro.png` | **Terreiro da Estação Velha** (Área 4 - Seguro) | Solo sagrado elevado preservado das enchentes pelas tochas de azeite de dendê, atabaques rituais (Rum, Rumpi e Lé), velas acesas, quartinhas de barro e fitas sagradas de Xangô e Oxóssi afastando o nevoeiro. |
| `Mapa_Afogados_Comportas.png` | **Comportas Abissais** (Área 5 - Grande Chefe) | Muralha brutalista de concreto do vertedouro do Rio Tejipió, comportas de aço abertas vertendo cascatas de água negra no redemoinho cósmico, com sirenes industriais de emergência. |
| `Mapa_CaisEstelita_Containers.png` | **Labirinto dos Containers** (Cais Área 2) | Desfiladeiro claustrofóbico entre paredes de containers marítimos enferrujados (RFFSA), cabos de alta tensão emitindo arcos elétricos neon e trilhos portuários molhados. |
| `Mapa_MuseuNordeste_Frevo.png` | **Galeria do Frevo Invertido** (Museu Área 2) | Salão nobre neoclássico com assoalho de madeira encerado, lustres espectrais violeta, pedestais com estátuas de barro do Mestre Vitalino e sombrinhas de frevo rasgadas no chão. |

---

## 3. 🛠️ Alterações de Código

1. **`HellcifeBit.Core/Services/CampanhaService.cs`:**
   - Atualizados os estágios 1, 2, 3, 4 e 5 da **Lagoa do Araçá** para apontar para `Mapa_LagoaAraca_Invertido.png`, `Mapa_LagoaAraca_Oasis.png` e `Mapa_LagoaAraca_Coracao.png`.
   - Atualizados os estágios 1, 2, 3, 4 e 5 da **Inundação em Afogados** para apontar para `Mapa_Afogados_MetroSubmerso.png`, `Mapa_Afogados_Mercado_Invertido.png`, `Mapa_Afogados_PonteTejipio.png`, `Mapa_Afogados_Terreiro.png` e `Mapa_Afogados_Comportas.png`.
   - Atualizados os estágios secundários de **Cais José Estelita** (`Mapa_CaisEstelita_Containers.png`) e **Museu de Arte do Nordeste** (`Mapa_MuseuNordeste_Frevo.png`).
2. **Correção de Sprite de Monstro:**
   - Criado `GabiruAlado.png` em `HellcifeBit.Blazor/wwwroot/img/sprites/Monstros/` correspondente ao método `Monstro.CriarGabiruAlado()`.
3. **Auditoria de Integridade:**
   - Script de auditoria executado em 100% dos modelos (`Monstro.cs`, `Personagem.cs`, `CampanhaService.cs`).
   - Resultado: **0 imagens ausentes**.

---

## 4. 🚀 Status e Verificação

- **Build (.NET):** 0 avisos, 0 erros.
- **Servidor Kestrel:** Ativo e respondendo em `http://localhost:5236`.
- **Rotas HTTP das Imagens:** Testadas e retornando código `200 OK` para todos os novos cenários.

# Hellcife 8-Bit - Mangue Invertido

Bem-vindo ao **Hellcife 8-Bit**, um RPG de sobrevivência cheio de mistérios, lendas e assombrações de Recife, rodando na engine inspirada em D&D 5e.

## 🛠️ Implementações e Atualizações Recentes

### 🏆 Major Update 2: Campanha Online Multiplayer (Até 4 Jogadores)
- **Servidor Dedicado (`HellcifeBit.Server`)**: Adicionado um novo projeto ASP.NET Core que lida com as salas multiplayer em tempo real usando *SignalR* e banco de dados SQLite (com suporte a JWT e BCrypt).
- **Autenticação de Usuário**: Novo sistema para registrar perfis com Nome, Apelido. Cada jogador agora tem um ID único.
- **Painel do Mestre (GM)**: Introduzida uma área segura (na rota `/gm`) que permite à conta mestra administrar as salas e visualizar o status global de todos os jogadores.
- **Novo Lobby e Salas**:
  - Tela para criar salas com códigos únicos de 6 dígitos.
  - Tela de espera com seleção de classe.
  - Só o **Host** (o criador) tem o controle de ditar o ritmo da história e pular *cutscenes*.
- **Combate em *Party* Expandido**:
  - A Engine D&D (`DungeonVTT.Core`) agora gerencia as lutas escaladas com até **4 aventureiros** na mesma tela.
  - A interface de Batalha renderiza as fichas e inventários de todos os parceiros conectados, e você interage unicamente no seu turno.

### 1. Sistema de Cutscenes e Vídeos Introdutórios
- Adicionada a propriedade `VideoCutscene` aos Estágios da Campanha.
- Transição interativa: ao clicar em **[ ENTRAR NO COMBATE ]**, se a área possuir um vídeo configurado, ele assume o controle da tela principal como uma cutscene e toca em *autoplay*.
- Funcionalidade de pular o vídeo implementada ou progressão automática quando o vídeo termina, revelando a história local, NPCs e o botão para finalmente iniciar a luta.
- Vídeos já vinculados:
  - **Área 1: Oficina do Marquinhos** (`Borracharia-Monstros.mp4`)
  - **Área 2: Praça do Boqueirão** (`Boqueirao-Monstros.mp4`)

### 2. Inventário de Personagens (UI e Lógica)
- Criada uma aba/gaveta lateral de inventário interativo na tela de Combate.
- O inventário agrupa itens e exibe quantidades de forma otimizada e bonita:
  - Quantidades de consumíveis (ex: poções) não se sobrepõem, usando fontes pequenas ("x2").
  - Adicionado suporte a _Tooltips_: Descansar o mouse (Hover) em cima de qualquer item agora exibe o seu nome para facilitar a identificação.
  - Implementado CSS com _Glassmorphism_, _Neon Glow_ verde/vermelho/ciano e barras de rolagem _Cyberpunk_.

### 3. Equipamentos e Armas Iniciais
- Todos os heróis iniciam o jogo com 2 Poções de Cura.
- Todas as 10 classes receberam armas/ferramentas exclusivas no inventário logo no Nível 1, lidas diretamente da pasta `wwwroot/img/Armas`:
  - **Guerreiro:** Espada (Nível 1)
  - **Mago:** Cajado do Mago (Nível 1)
  - **Ladino:** Adaga (Nível 1)
  - **Clérigo:** Maça (Nível 1)
  - **Paladino:** Espada (Nível 1)
  - **Druida:** Cajado do Druida (Nível 1)
  - **Bardo:** Flauta (Nível 1)
  - **Monge:** Bastão (Nível 1)
  - **Ranger:** Arco (Nível 1)
  - **Feiticeiro:** Tomo Arcano (Nível 1)

### 4. Balanceamento de Classes e Inimigos
- **Feiticeiro Rebalanceado:**
  - HP inicial aumentado para 15 (através da adequação do `DadoDeVida`).
  - Botões de combate na UI corrigidos para exibir Magias Básicas e Truques de Nível 1. Correção do tipo de dano mágico para Fogo.
  - **Sinergia do Tomo Arcano:** Os ataques do Feiticeiro agora recebem automaticamente um bônus de +2 de dano caso o item `TomoArcano-nivel-1.png` esteja presente no seu inventário!
- **Inimigos Ajustados:** 
  - **Pneu Amaldiçoado** sofreu um nerf, descendo o seu HP de 20 para 15.
  - **Motor Assombrado** também sofreu uma redução, caindo o seu HP máximo de 25 para 15.

### 🌟 Major Update 3: Expansão de Campanha, Visual 8-Bit de Dados & Leveling Acelerado

- **Novos Mapas Narrativos (Campanha Expandida para 4 Mapas)**:
  - **Mapa 1: Caos do Ipsep** (4 estágios: Oficina, Praça do Boqueirão, Praça da Sudene, Avenida Recife).
  - **Mapa 2: As Ladeiras do Pesadelo (Ibura)**: Adicionado o estágio intermediário crucial da *Gruta do Mangue* com a NPC Carocinha, totalizando 6 áreas até o topo do Ibura.
  - **Mapa 3: Lagoa do Araçá — A Floresta Sombria**: 5 estágios baseados no documento canônico de lore (Labirinto da Névoa Alucinógena, A Encruzilhada e o Resgate da Elfa Lyra, Oásis dos Druidas [Checkpoint seguro com Pajé Ubiratã, Sheyla e Irmão Folha-Seca], Profundezas da Floresta com o Sapo-Boi Cósmico e o confronto contra o Guardião do Coração de Lodo).
  - **Mapa 4: Inundação em Afogados**: 5 estágios cumprindo a profecia do Mago Rossi (Estação de Metrô Submersa na Linha Centro, Mercado Público de Afogados com bancas alagadas, Ponte de Ferro do Rio Tejipió com o Leviatã, Terreiro da Estação Velha [Checkpoint seguro com Pai Tobias de Xangô e DJ Tubarão], e as Comportas Abissais com o Grande Chefe Hidro-Colosso e o resgate da Fita K7 Secreta do Galo da Madrugada).

- **Efeitos Visuais e Lógicos 8-Bit na Rolagem dos Dados (`MotorRpg`)**:
  - **Arte Retrô 8-Bit**: Renderização em molduras ASCII pixel art para D20, D12, D10, D8, D6 e D4 com destaque para `★ NATURAL 20 ★` e `☠ FUMBLE ☠`.
  - **Animação de Rolagem**: Novo método `RolarComAnimacao()` que simula o suspense da rolagem com frames intermediários de rotação do dado.
  - **Análise D&D no Resultado**: Adicionados métodos analíticos `MargemSucesso()`, `Passou()`, `EhSucessoDecisivo()` e `EhFalhaGrave()`, além de barra visual de impacto retro.
  - **Correção de Vantagem/Desvantagem**: Críticos e fumbles agora avaliam estritamente o `DadoEscolhido`, eliminando o bug de indicar crítico e fumble simultâneos.

- **Leveling Acelerado e Balanceamento do D&D 5e**:
  - **Evolução Contínua até Nível 20**: Corrigido o bug que bloqueava o avanço de nível a partir do nível 5. O sistema agora suporta progressão integral de 1 a 20.
  - **Tabela de XP Reduzida em ~40%**: Requer menos experiência por nível para partidas mais ágeis e recompensadoras.
  - **Escala de XP de Monstros Turbinada**: Concessão calibrada para todos os CRs (CR 0 = 25 XP, CR 1 = 200 XP até CR 8+ = 4000+ XP).
  - **Fórmula de Nível Corrigida**: `NivelParaXP` ajustado para eliminar off-by-one error.

- **Segurança do Servidor & Thread-Safety**:
  - **Gerenciador de Salas Thread-Safe**: Bloqueios atômicos (`lock`) em operações concorrentes na lista de jogadores do SignalR.
  - **Proteção do Hub**: Adicionado atributo `[Authorize]` no `GameHub`, extraindo identidade diretamente dos claims JWT autenticados.
  - **Proteção contra Flood/XSS**: Sanitização e limitação de caracteres no envio de mensagens de log.
  - **Migrations Determinísticas**: Hash BCrypt do seed do mestre pré-computado, evitando divergences no Entity Framework Core.
  - **Descanso e Magias Consistentes**: Descanso Longo agora respeita as regras de conjuradores plenos, parciais (Paladino/Ranger) e não-conjuradores.

### 📼 Major Update 4: O Cais Estelita e o Epicentro das Fitas K7 (Mapas 5 e 6)

- **Mapa 5: Cais José Estelita — A Frequência do Mangue (5 Estágios)**:
  - **Área 1: Portão do Cais**: Ponto de entrada industrial com guarita de segurança corroída pela ferrugem espectral. Encontro com o NPC *Biu do Portão* alertando sobre o toque de recolher espectral. Combate contra *Vigia da RFFSA Corrompido*.
  - **Área 2: Labirinto dos Containers**: Pilhas labirínticas de contêineres marítimos com estática dimensional. Encontro com o NPC *DJ Zé Corisco* mixando fitas no topo de uma cabine. Combate contra *Caranguejo Blindado dos Containers* e *Gabirus de Fibra Óptica*.
  - **Área 3: Praça dos Guindastes (Mini-Boss)**: Guindastes portuários gigantescos manipulados por tentáculos de lodo negro. Confronto contra o Mini-Boss *Supervisor Soares (Ciborgue de Sucata Portuária)* e suas garras hidráulicas de 2d10 de impacto.
  - **Área 4: Museu do Trem Abandonado (Checkpoint Seguro)**: Zona segura entre vagões históricos da *Great Western of Brazil*. NPCs *Mestra Glorinha do Coco* e *Seu Zequinha do Caldo de Cana*, oferecendo descanso, cura e venda de itens e elixires artesanais.
  - **Área 5: Telhado do Armazém Principal (Boss Fight)**: Antena pirata gigante irradiando pulso sonoro dimensional sob a Bacia do Pina. Confronto contra o Grande Boss *Vampiro Valança (Transmissor do Mangue)* e suas caixas acústicas amaldiçoadas. Recompensa épica: **Fita K7 do Cais (Lado B Proibido)**.

- **Mapa 6: Museu de Arte do Nordeste — O Epicentro das Fitas K7 (5 Estágios)**:
  - **Área 1: Passarela das Esculturas de Barro**: Galeria aberta onde estátuas de barro ganham vida sob o comando do NPC *Mestre Vitalino Fantasma*, alertando que o barro tomou forma do pesadelo. Combate contra *Bacamarteiros de Barro Cozido*.
  - **Área 2: Galeria do Frevo Invertido**: Salão de pisos espelhados e estandartes rasgados, ecoando um frevo acelerado e dissonante regido pelo NPC *Capiba das Trevas*. Combate contra *Passistas de Frevo Espectral* com sombrinhas de lâminas afiadas.
  - **Área 3: Cofre das Gravuras Arcanas (Mini-Boss)**: Biblioteca de cordéis e prensas manuais escorrendo tinta preta dimensional. NPC *Folheteiro Arcano das Sombras*. Combate contra o temível Mini-Boss *Quimera de Nanquim e Cordel* (sopro de tinta tóxica e garras de xilogravura).
  - **Área 4: O Jardim Secreto das Esculturas (Checkpoint Seguro)**: Pátio interno protegido por círculos arcanos de maracatu. NPCs *Rainha Dona Santa (Espírito Guardião)* e o guerreiro místico *Caboclo de Lança*, além da presença espectral do *Mago Rossi*. Cura completa e reabastecimento antes do embate supremo.
  - **Área 5: O Santuário Cósmico — O Grande Toca-Fitas do Juízo (Grande Chefe Final do Epicentro)**: A nave central do museu fundida ao abismo cósmico, onde a fita master reverbera a frequência do Mangue Invertido. Confronto contra o terrível **Caranguejo Cósmico Primordial (Avatar do Mangue Abissal - CR 8, 175 HP)**, com Pinças Colossais, Casco Dimensional e Pulso de Microfonia Cósmica. Recompensa lendária: **Fita Master de Cromo Cósmico** — a chave para o confronto final em Recife Antigo contra o *Galo da Madrugada Invertido*.

- **Novos Equipamentos & Itens Lendários**:
  - *Pé de Cabra do Biu* (+1 Ataque, dano contundente com bônus de abertura de estruturas).
  - *Microfone de Cromo Abissal* (Foco Arcano/Bárdico +2 com dano de Trovão sônico).
  - *Paletó de Seda do Vampiro* (Armadura Rara CA 14 + Des, com resistência a dano necrótico).
  - *Espátula de Mestre Vitalino* (+2 Ataque, inflige efeito de lentidão de argila).
  - *Sombrinha de Aço do Passista* (Arma ágil e escudo simultâneo, +1 CA e acertos críticos com sangramento).
  - *Fita K7 do Cais (Lado B Proibido)* e *Fita Master de Cromo Cósmico* (Itens de missão essenciais que desbloqueiam frequências sonoras que anulam estática de portais dimensionais).

### 🎮 Major Update 5: Hellcife 3D — Cliente HD-2D / 2.5D em Godot 4 (.NET)

Novo cliente gráfico 3D/2.5D (`HellcifeBit.Client3D`) inspirado em *Sea of Stars*, consumindo diretamente as regras D&D 5e do `HellcifeBit.Core` e conectado em tempo real ao `HellcifeBit.Server` via SignalR + JWT:

- **Estética HD-2D / Pixel-Perfect 32-Bit (`Forward+`):**
  - Viewport `640x360` com escala inteira (`1280x720`), filtro `Nearest` sem blur, câmera 3D inclinada com seguimento suave (`CameraRig25D`), iluminação dinâmica noturna, sombras reais, *Normal Maps* procedurais e sprites `Y-Billboard`.
  - Shaders customizados 32-bit em `Assets/Shaders/`: névoa cósmica do Mangue Invertido (`mangue_fog.gdshader`), poças/lodo reflexivo (`puddle_water.gdshader`) e feedback de impacto/contorno em sprites (`sprite_fx.gdshader`).
  - Partículas 3D pixeladas (`GPUParticles3D`) e luzes reativas: faíscas (`VFX_HitSparks`), magias de fogo (`VFX_FireSpell`), aura de cura (`VFX_HealAura`), explosão cósmica (`VFX_CosmicBurst`) e ondas sônicas de Boss (`VFX_SonicWave`).
- **Combate Seamless & Timed Hits:**
  - Transição de combate sem troca de tela (zoom cinematográfico e posicionamento tático em `PartySlot_1..4` e `EnemySlot_1..2`), integrado ao `MotorRpg` (incluindo sinergia do Feiticeiro com `TomoArcano-nivel-1.png`, críticos `★ NATURAL 20 ★`, `☠ FUMBLE ☠`, status negativos e itens lendários/Fitas K7).
  - **Ações Cronometradas (`TimedHitSystem`):** janela ativa durante ataques (+2 de dano bônus, dobrado no Natural 20) e defesas (-2 de dano recebido), com *hitstop*, *camera shake* e números flutuantes 3D.
- **Lobby 32-Bit, Multiplayer SignalR & Diretor de Campanha:**
  - `MainMenuLobby.tscn` com Login/Registro JWT, sala por código de 6 dígitos (até 4 heróis sincronizados em 3D via `MultiplayerSyncManager`), controle exclusivo do Host, **Modo Solo (Offline)** e seleção de classes (incluindo o **Necromante** habilitado para testes).
  - `CampaignStageDirector` orientado a dados lendo todos os **6 Mapas (30 estágios)** do `HellcifeBit.Core`, com suporte a cutscenes em vídeo (`VideoCutscene`), testes ambientais de `RAC` na névoa, bifurcações de rota, **Safe Hubs** com Descanso Longo/Mercador (`NpcDialogAndShopUI`) e **Mapa Mundi de Recife** (`M`).
  - Biblioteca com 22 prefabs modulares 2.5D (`Kit_Urbano`, `Kit_MangueCosmico`, `Kit_PortuarioMercado`, `Kit_CulturaMuseu`) e cenas dedicadas para `Mapa01_Ipsep` até `Mapa06_MuseuNordeste` com `BiomeAtmosphereController`.
- **Áudio Dinâmico 32-Bit & Build Standalone (`.exe`):**
  - Buses separados (`Master`, `Music`, `Ambience`, `SFX`, `UI`) com `LowPassFilter` dinâmico (Alucinação/Submerso) e `Reverb` (Terreiro/Museu).
  - `AudioDirector3D` (Autoload) com trilha adaptativa por bioma e estado (Chiptune urbano, Ambient cósmico, Maracatu, Manguebeat, Frevo Invertido e Safe Hub) via sintetizador procedural (`RetroAudioSynthesizer`) + suporte automático a arquivos `.ogg`/`.wav` em `Assets/Audio/`.
  - Menu de Configurações global (`ESC` / `[OPÇÕES]`) salvo em `user://hellcife_settings.cfg`.
  - Pipeline de exportação Windows `x86_64` (`export_presets.cfg` + `build_release.ps1`) gerando `Release/Client/Hellcife8Bit_3D.exe`, `Release/Server/` e atalhos `.bat`.

📘 **Guia completo de instalação, execução e build 3D:** consulte [INSTALACAO_3D.md](INSTALACAO_3D.md).

---
*Desenvolvido no IPSEP, 2026.*

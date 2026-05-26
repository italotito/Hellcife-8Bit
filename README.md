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

### 5. Correções de Sistema
- **Iniciativa Refatorada:** O turno 1 agora respeita os valores de iniciativa rodados no d20 (Ex: um jogador que rola 22 é o primeiro a bater). A interface exibe os botões de ação corretamente antes de dar fim ao turno.
- **Log de Combate:** Sincronizado para atualizar a interface durante a rodada de ataque. Ele agora mostra explicitamente quando um jogador ou monstro causa/recebe dano e os acertos/falhas nas rolagens de ataque, atualizando dinamicamente a UI sem perdas de evento!

---
*Desenvolvido no IPSEP, 2026.*

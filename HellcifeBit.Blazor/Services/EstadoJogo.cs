using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;

namespace HellcifeBit.Blazor.Services;

/// <summary>
/// Singleton que mantém todo o estado do jogo entre componentes Blazor.
/// Injetado via DI em qualquer componente com @inject EstadoJogo Estado.
/// </summary>
public class EstadoJogo
{
    // ── Motor e Serviços ──────────────────────────────────────────────────────
    public MotorRpg    Motor    { get; }  = new();
    public CombateService Combate  { get; }
    public MagiaService   Magia    { get; }
    public DescansoService Descanso { get; }

    // ── Personagens do Grupo ──────────────────────────────────────────────────
    public List<Personagem> Jogadores { get; private set; } = new();
    public Personagem? Jogador1 => Jogadores.ElementAtOrDefault(0);
    public Personagem? Jogador2 => Jogadores.ElementAtOrDefault(1);
    public bool ModoOnline { get; set; }

    // ── Inimigos ──────────────────────────────────────────────────────────────
    public List<Monstro> Inimigos { get; private set; } = new();

    // ── Estado da Tela ────────────────────────────────────────────────────────
    public TelaAtiva Tela { get; private set; } = TelaAtiva.Menu;

    // ── Campanha ──────────────────────────────────────────────────────────────
    public Campanha? CampanhaAtual { get; private set; }

    // ── Log de Combate ────────────────────────────────────────────────────────
    public List<EntradaLog> LogCombate { get; } = new();

    public int UltimoXPGanho { get; private set; }
    public bool HouveLevelUp { get; private set; }
    public List<InfoLevelUp> UltimosLevelUps { get; } = new();
    public bool ExibirModalLevelUp { get; set; }

    // ── Sistema de Diálogo com NPCs (Opção C) ─────────────────────────────────
    public Npc? NpcEmDialogo { get; private set; }
    public string TextoDialogoAtual { get; private set; } = string.Empty;
    public string? UltimaRecompensaTexto { get; private set; }

    // ── Minigame de Dominó (Casa do Flyer - Seu Aderbal) ──────────────────────
    public PartidaDomino Domino { get; } = new();
    public bool ExibirMesaDomino { get; set; }
    public List<string> UltimasRecompensasDomino { get; } = new();

    // ── Sistema de Salvamento & Checkpoints ────────────────────────────────────
    public SaveGameService SaveService { get; } = new();
    public bool ExibirAvisoSalvo { get; private set; }
    public string? MensagemSalvo { get; private set; }
    public event Func<Task>? AoSolicitarAutoSave;

    public void DispararAutoSave()
    {
        if (ModoOnline) return; // Saves locais automáticos ocorrem no modo campanha local
        _ = AoSolicitarAutoSave?.Invoke();
    }

    public void NotificarSalvo(string mensagem = "PROGRESSO SALVO!")
    {
        MensagemSalvo = mensagem;
        ExibirAvisoSalvo = true;
        NotificarMudanca();
        _ = Task.Run(async () =>
        {
            await Task.Delay(2500);
            ExibirAvisoSalvo = false;
            NotificarMudanca();
        });
    }

    public SaveGameDto CriarSaveDto()
    {
        return SaveService.CriarSave(
            CampanhaAtual,
            Jogadores,
            Tela.ToString(),
            Motor.Historico.Count,
            Combate.Rodada,
            UltimoXPGanho
        );
    }

    public void CarregarDeSaveDto(SaveGameDto save)
    {
        if (save == null) return;
        var (campanha, jogadores, telaDestino) = SaveService.CarregarSave(save);
        CampanhaAtual = campanha;
        Jogadores.Clear();
        Jogadores.AddRange(jogadores);
        Inimigos.Clear();
        LogCombate.Clear();
        UltimoXPGanho = save.UltimoXPGanho;

        if (Enum.TryParse<TelaAtiva>(telaDestino, out var tela))
        {
            Tela = tela;
        }
        else
        {
            Tela = TelaAtiva.Historia;
        }

        AdicionarLog($"💾 [SISTEMA] Progresso restaurado: {save.Titulo} ({save.Subtitulo})!");
        NotificarMudanca();
    }

    public event Action? OnChange;
    public event Action<DungeonVTT.Core.Models.AcaoCombateDto>? OnAcaoLocal;
    public event Action<string>? OnLogLocal;
    public event Action<EfeitoVisualCombate>? OnEfeitoVisual;
    
    private bool _processandoRede = false;

    public EstadoJogo()
    {
        Combate  = new CombateService(Motor);
        Magia    = new MagiaService(Motor);
        Descanso = new DescansoService(Motor);

        Combate.AoLogar  += msg => AdicionarLog(msg.Mensagem);
        Magia.AoLogar    += msg => AdicionarLog(msg);
        Descanso.AoLogar += msg => AdicionarLog(msg);
        
        Motor.AoRolar += rolagem => 
        {
            if (!_processandoRede) AdicionarLog($"🎲 {rolagem}");
        };
    }

    // ── Navegação ─────────────────────────────────────────────────────────────

    public void IrPara(TelaAtiva tela)
    {
        Tela = tela;
        NotificarMudanca();
    }

    // ── Modal de Level Up ─────────────────────────────────────────────────────

    public void AbrirModalLevelUp()
    {
        ExibirModalLevelUp = true;
        NotificarMudanca();
    }

    public void FecharModalLevelUp()
    {
        ExibirModalLevelUp = false;
        NotificarMudanca();
    }

    public void ColetarRecompensasLevelUp()
    {
        foreach (var info in UltimosLevelUps)
        {
            if (info.ArmaDesbloqueada != null)
            {
                if (!info.Personagem.Inventario.Any(i => i.Base.Nome == info.ArmaDesbloqueada.Nome))
                {
                    info.Personagem.AdicionarItem(new ItemInstancia { Base = info.ArmaDesbloqueada });
                    AdicionarLog($"🎁 {info.Personagem.Nome} obteve {info.ArmaDesbloqueada.Nome}!");
                }
            }
        }
        FecharModalLevelUp();
        DispararAutoSave();
    }

    // ── Efeitos Visuais de Combate (Opção A) ───────────────────────────────────

    public void DispararEfeitoVisual(string alvoNome, TipoEfeitoVisual tipo, int valor, string texto)
    {
        var efeito = new EfeitoVisualCombate
        {
            AlvoNome = alvoNome,
            Tipo = tipo,
            Valor = valor,
            TextoExibicao = texto
        };
        OnEfeitoVisual?.Invoke(efeito);
    }

    public void CurarPersonagem(Personagem pc, int valor, string origem = "")
    {
        if (valor <= 0) return;
        pc.Curar(valor);
        DispararEfeitoVisual(pc.Nome, TipoEfeitoVisual.Cura, valor, $"+{valor} 🌿");
        if (!string.IsNullOrEmpty(origem))
        {
            AdicionarLog($"💖 {pc.Nome} recuperou {valor} HP ({origem}).");
        }
        NotificarMudanca();
    }

    // ── Sistema de Diálogo com NPCs (Opção C) ─────────────────────────────────

    public void IniciarDialogo(Npc npc)
    {
        NpcEmDialogo = npc;
        TextoDialogoAtual = !string.IsNullOrEmpty(npc.Dialogo) ? npc.Dialogo : npc.Descricao;
        UltimaRecompensaTexto = null;
        NotificarMudanca();
    }

    public void EscolherOpcaoDialogo(OpcaoDialogo opcao)
    {
        if (NpcEmDialogo == null) return;

        TextoDialogoAtual = opcao.RespostaNpc;
        UltimaRecompensaTexto = null;

        if (opcao.TipoRecompensa == TipoRecompensaDialogo.IniciarDomino)
        {
            opcao.FoiUsada = true;
            UltimaRecompensaTexto = opcao.RecompensaTexto ?? "Mesa de Dominó iniciada!";
            AbrirMesaDomino();
            return;
        }

        if (!opcao.FoiUsada)
        {
            opcao.FoiUsada = true;

            if (opcao.TipoRecompensa == TipoRecompensaDialogo.CuraHP && opcao.ValorRecompensa > 0)
            {
                foreach (var pc in Jogadores.Where(j => j.EstaVivo))
                {
                    pc.Curar(opcao.ValorRecompensa);
                    DispararEfeitoVisual(pc.Nome, TipoEfeitoVisual.Cura, opcao.ValorRecompensa, $"+{opcao.ValorRecompensa} 🌿");
                }
                NpcEmDialogo.AjudaDisponivel = false;
                UltimaRecompensaTexto = opcao.RecompensaTexto ?? $"O grupo recuperou {opcao.ValorRecompensa} HP!";
                AdicionarLog($"🤝 [{NpcEmDialogo.Nome}]: {UltimaRecompensaTexto}");
            }
            else if (opcao.TipoRecompensa == TipoRecompensaDialogo.XP && opcao.ValorRecompensa > 0)
            {
                foreach (var pc in Jogadores.Where(j => j.EstaVivo))
                {
                    pc.GanharXP(opcao.ValorRecompensa);
                }
                UltimaRecompensaTexto = opcao.RecompensaTexto ?? $"+{opcao.ValorRecompensa} XP recebido!";
                AdicionarLog($"🤝 [{NpcEmDialogo.Nome}]: {UltimaRecompensaTexto}");
            }
            else if (opcao.TipoRecompensa == TipoRecompensaDialogo.Item && !string.IsNullOrEmpty(opcao.ItemRecompensaNome))
            {
                var itemBase = CatalogoItens.BuscarPorNome(opcao.ItemRecompensaNome);
                if (itemBase != null && Jogadores.Any(j => j.EstaVivo))
                {
                    var recebedor = Jogadores.First(j => j.EstaVivo);
                    recebedor.AdicionarItem(itemBase);
                    UltimaRecompensaTexto = $"Item obtido: {itemBase.Nome}!";
                    AdicionarLog($"🎁 [{NpcEmDialogo.Nome}]: {recebedor.Nome} recebeu {itemBase.Nome}!");
                }
            }
        }

        NotificarMudanca();
    }

    public void AbrirMesaDomino(bool reiniciarPartida = false)
    {
        NpcEmDialogo = null;
        string nomeLider = Jogador1?.Nome ?? "Líder da Campanha";

        if (reiniciarPartida || (Domino.MaoJogador.Count == 0 && Domino.Mesa.Count == 0) || Domino.PartidaEncerrada)
        {
            Domino.IniciarNovaPartida(nomeLider, metaVitorias: 6);
            UltimasRecompensasDomino.Clear();
        }

        ExibirMesaDomino = true;
        AdicionarLog($"🁣 [DOMINÓ] {nomeLider} sentou na mesa com Seu Aderbal! Modo Mano a Mano (6 vitórias / Buchuda).");
        NotificarMudanca();
    }

    public void FecharMesaDomino()
    {
        ExibirMesaDomino = false;
        NotificarMudanca();
    }

    /// <summary>
    /// Entrega as recompensas de vitória da partida de Dominó (6 quedas / Buchuda) contra Seu Aderbal:
    /// consumíveis raros e armas/armaduras de nível alto para todos os heróis da campanha.
    /// </summary>
    public void EntregarRecompensasDomino()
    {
        if (Domino.RecompensaEntregue) return;
        Domino.RecompensaEntregue = true;
        UltimasRecompensasDomino.Clear();

        bool ehBuchuda = Domino.EhBuchuda;
        int xpPremio = ehBuchuda ? 500 : 350;

        foreach (var pc in Jogadores)
        {
            // 1. Descanso completo e restauração de HP/recursos
            Descanso.DescansoLongo(pc);
            pc.Curar(pc.VidaMaxima);

            // 2. XP de Mestre do Dominó
            pc.GanharXP(xpPremio);

            // 3. Nível de equipamento alto (mínimo Nível 5, ou Nível atual + 2 até Nível 7)
            int nivelEquipAlto = Math.Clamp(Math.Max(5, pc.Nivel + 2), 5, 8);

            // 4. Arma de Nível Alto da classe do herói (equipada automaticamente)
            var armaAlta = CatalogoItens.CriarArma(pc.Classe, nivelEquipAlto);
            var instArma = new ItemInstancia { Base = armaAlta, Quantidade = 1 };
            pc.AdicionarItem(instArma);
            pc.EquiparItem(instArma);
            UltimasRecompensasDomino.Add($"⚔️ {pc.Nome}: {armaAlta.Nome} ({armaAlta.DadoDano}, Nv.{nivelEquipAlto}) [EQUIPADO]");

            // 5. Armadura de Nível Alto da classe do herói (equipada automaticamente)
            var armaduraAlta = CatalogoItens.CriarArmadura(pc.Classe, nivelEquipAlto);
            var instArmadura = new ItemInstancia { Base = armaduraAlta, Quantidade = 1 };
            pc.AdicionarItem(instArmadura);
            pc.EquiparItem(instArmadura);
            UltimasRecompensasDomino.Add($"🛡️ {pc.Nome}: {armaduraAlta.Nome} (CA {armaduraAlta.BonusCA}, Nv.{nivelEquipAlto}) [EQUIPADO]");

            // 6. Acessório Lendário Manguebeat + Amuleto dos Orixás
            if (!pc.Inventario.Any(i => i.Base.Nome.Contains("Óculos Escuros do Manguebeat")))
            {
                pc.AdicionarItem(new ItemInstancia { Base = ItemBase.CriarOculosManguebeat(), Quantidade = 1 });
            }
            var colarOrixas = CatalogoItens.CriarAcessorio(5);
            if (!pc.Inventario.Any(i => i.Base.Nome == colarOrixas.Nome))
            {
                var instColar = new ItemInstancia { Base = colarOrixas, Quantidade = 1 };
                pc.AdicionarItem(instColar);
                pc.EquiparItem(instColar);
            }

            // 7. Pacote de Consumíveis Raros
            pc.AdicionarItem(new ItemInstancia { Base = ItemBase.CriarCaldoCanaMutante(), Quantidade = 2 });
            pc.AdicionarItem(new ItemInstancia { Base = CatalogoItens.CriarGarrafadaRezadeira(), Quantidade = 2 });
            pc.AdicionarItem(new ItemInstancia { Base = CatalogoItens.CriarElixirCapibaribe(), Quantidade = 1 });
            pc.AdicionarItem(new ItemInstancia { Base = CatalogoItens.CriarCachacaAlquimia(), Quantidade = 2 });
        }

        UltimasRecompensasDomino.Add("🧪 Consumíveis Raros (x2 Caldo de Cana Mutante, x2 Garrafada Sagrada das Rezadeiras, x1 Elixir das Águas Profundas do Capibaribe, x2 Dose de Cachaça da Alquimia)");
        UltimasRecompensasDomino.Add("🕶️ Acessórios Raros: Óculos Escuros do Manguebeat (+2 RAC) & Colar de Búzios dos Orixás (+5 HP Máx)");
        UltimasRecompensasDomino.Add($"🌟 +{xpPremio} XP e 100% de HP/Magias restaurados para todo o grupo!");

        AdicionarLog($"🏆 [DOMINÓ] Vitória {(ehBuchuda ? "DE BUCHUDA (6x0)" : $"({Domino.VitoriasJogador}x{Domino.VitoriasBot})")} contra Seu Aderbal! Armas e Armaduras de Nível Alto e Consumíveis Raros entregues!");
        DispararAutoSave();
        NotificarMudanca();
    }

    public void EncerrarDialogo()
    {
        NpcEmDialogo = null;
        TextoDialogoAtual = string.Empty;
        UltimaRecompensaTexto = null;
        NotificarMudanca();
    }

    // ── Setup do Encontro e Campanha ──────────────────────────────────────────

    public void DefinirJogador1(ClassePersonagem classe)
    {
        Jogadores.Clear();
        Jogadores.Add(CriarPersonagem(classe, "Jogador 1"));
    }

    public void DefinirJogador2(ClassePersonagem classe)
    {
        if (Jogadores.Count >= 1) Jogadores.Add(CriarPersonagem(classe, "Jogador 2"));
    }

    public void IniciarCampanha()
    {
        ModoOnline = false;
        CampanhaAtual = CampanhaService.CriarCampanhaHellcife();
        Tela = TelaAtiva.Historia; // Mostrar a lore do mapa/estágio antes de lutar
        NotificarMudanca();
    }

    /// <summary>
    /// Inicia a campanha em um mapa e estágio específicos selecionados pelo Mestre (GM).
    /// </summary>
    public void IniciarCampanhaNoEstagio(int mapaIndex, int estagioIndex = 0, List<Personagem>? grupoCustomizado = null, bool diretoNoCombate = false)
    {
        ModoOnline = false;
        CampanhaAtual = CampanhaService.CriarCampanhaHellcife();

        if (CampanhaAtual.Mapas.Count > 0)
        {
            CampanhaAtual.MapaAtualIndex = Math.Clamp(mapaIndex, 0, CampanhaAtual.Mapas.Count - 1);
            if (CampanhaAtual.MapaAtual != null && CampanhaAtual.MapaAtual.Estagios.Count > 0)
            {
                CampanhaAtual.MapaAtual.EstagioAtualIndex = Math.Clamp(estagioIndex, 0, CampanhaAtual.MapaAtual.Estagios.Count - 1);
            }
        }

        if (grupoCustomizado != null && grupoCustomizado.Count > 0)
        {
            Jogadores.Clear();
            Jogadores.AddRange(grupoCustomizado);
        }
        else if (!Jogadores.Any())
        {
            int nivelSugerido = Math.Max(1, mapaIndex + 1);
            var necro = FichaService.CriarNecromanteBasico("Mestre GM (Necromancer)");
            necro.Nivel = Math.Min(10, nivelSugerido);
            var guerreiro = FichaService.CriarGuerreiroBasico("Guardião GM");
            guerreiro.Nivel = Math.Min(10, nivelSugerido);

            Jogadores.Clear();
            Jogadores.Add(necro);
            Jogadores.Add(guerreiro);
        }

        DispararAutoSave();

        if (diretoNoCombate)
        {
            IniciarEncontro();
        }
        else
        {
            Tela = TelaAtiva.Historia;
            NotificarMudanca();
        }
    }

    public void AvancarEstagio()
    {
        if (CampanhaAtual?.MapaAtual == null) return;
        
        CampanhaAtual.MapaAtual.AvancarEstagio();
        
        if (CampanhaAtual.MapaAtual.MapaConcluido)
        {
            CampanhaAtual.AvancarMapa();
        }
        
        if (CampanhaAtual.MapaAtual != null)
        {
            Tela = TelaAtiva.Historia; // Vai para a história do novo estágio
        }
        else
        {
            Tela = TelaAtiva.Menu; // Fim da campanha
        }
        
        if (ModoOnline && !_processandoRede)
        {
            OnAcaoLocal?.Invoke(new DungeonVTT.Core.Models.AcaoCombateDto { TipoAcao = DungeonVTT.Core.Models.TipoAcaoCombate.AvancarEstagio });
        }

        DispararAutoSave();
        NotificarMudanca();
    }

    public void IniciarEncontro()
    {
        if (CampanhaAtual?.MapaAtual?.EstagioAtual == null) return;

        LogCombate.Clear();
        Inimigos.Clear();

        // Clona os inimigos via JSON para não alterar o template base da campanha
        var inimigosBase = CampanhaAtual.MapaAtual.EstagioAtual.Inimigos;
        foreach (var m in inimigosBase)
        {
            var clone = System.Text.Json.JsonSerializer.Deserialize<Monstro>(
                System.Text.Json.JsonSerializer.Serialize(m));
            if (clone != null) Inimigos.Add(clone);
        }

        Tela = TelaAtiva.Combate;

        if (Inimigos.Count == 0 && CampanhaAtual.MapaAtual.EstagioAtual.Nome.Contains("Casa do Flyer"))
        {
            foreach (var pc in Jogadores)
            {
                pc.Curar(pc.VidaMaxima);
            }
            if (Domino.MaoJogador.Count == 0 && Domino.Mesa.Count == 0)
            {
                Domino.IniciarNovaPartida(Jogador1?.Nome ?? "Líder da Campanha", 6);
            }
            AdicionarLog("🏠 [CHECKPOINT: CASA DO FLYER] Zona Segura! O grupo recuperou 100% de HP e Seu Aderbal armou a mesa de dominó.");
        }
        else
        {
            Combate.IniciarEncontro(Jogadores.Cast<ICriatura>().Concat(Inimigos));
        }

        if (ModoOnline && !_processandoRede)
        {
            OnAcaoLocal?.Invoke(new DungeonVTT.Core.Models.AcaoCombateDto
            {
                TipoAcao = DungeonVTT.Core.Models.TipoAcaoCombate.IniciarEncontro
            });
        }

        NotificarMudanca();
    }

    // ── Ações de Combate ──────────────────────────────────────────────────────

    public void ExecutarAtaque(ICriatura atacante, ICriatura alvo, string dado, int bonus, int modDano, TipoDano tipo,
        bool temVantagem = false, bool temDesvantagem = false)
    {
        // D&D 5e PHB p.192: Ação Esquivar (Dodge) — ataques contra criaturas esquivando têm Desvantagem
        bool alvoEsquivando = alvo is Personagem pcAlvo && pcAlvo.Esquivando;
        if (alvoEsquivando) temDesvantagem = true;

        var hpAntes = alvo.VidaAtual;
        var resultado = Combate.ResolverAtaque(atacante, alvo, dado, bonus, modDano, tipo,
            temVantagem: temVantagem, temDesvantagem: temDesvantagem);
        var danoCausado = Math.Max(0, hpAntes - alvo.VidaAtual);

        // Dispara efeito visual de combate (Opção A)
        if (resultado == ResultadoAtaque.AcertoCritico)
        {
            DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.DanoCritico, danoCausado, $"⚡ CRÍTICO! -{danoCausado}");
        }
        else if (resultado == ResultadoAtaque.Acerto)
        {
            DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.DanoNormal, danoCausado, $"-{danoCausado} 🗡️");
        }
        else if (resultado == ResultadoAtaque.ErroCritico)
        {
            DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Erro, 0, "💀 FUMBLE!");
        }
        else
        {
            DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Erro, 0, "💨 ERROU!");
        }

        if (ModoOnline && !_processandoRede)
        {
            OnAcaoLocal?.Invoke(new DungeonVTT.Core.Models.AcaoCombateDto {
                TipoAcao = DungeonVTT.Core.Models.TipoAcaoCombate.AtaqueNormal,
                AtacanteId = atacante.Nome,
                AlvoId = alvo.Nome,
                DanoOuCura = danoCausado,
                EhAcertoCritico = resultado == ResultadoAtaque.AcertoCritico,
                EhErroCritico = resultado == ResultadoAtaque.ErroCritico
            });
        }
        
        // Finaliza a ação atualizando o combate e notificando os ouvintes
        FinalizarAcao();
    }

    public ResultadoMagia ConjurarFeitico(Personagem conjurador, Feitico feitico, int circulo, ICriatura? alvo = null)
    {
        var hpAntes = alvo?.VidaAtual ?? 0;
        var resultado = Magia.Conjurar(conjurador, feitico, circulo, alvo);
        
        if (alvo != null)
        {
            if (feitico.Efeito == EfeitoFeitico.Cura)
            {
                int difCura = alvo.VidaAtual - hpAntes;
                if (difCura > 0)
                {
                    DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Cura, difCura, $"+{difCura} 💖");
                }
            }
            else if (feitico.Efeito == EfeitoFeitico.Dano)
            {
                int difDano = Math.Max(0, hpAntes - alvo.VidaAtual);
                if (difDano > 0)
                {
                    DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.DanoNormal, difDano, $"-{difDano} 🔮");
                }
                else if (resultado == ResultadoMagia.AtaqueErrou)
                {
                    DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Erro, 0, "💨 ERROU!");
                }
            }
        }

        if (ModoOnline && !_processandoRede && alvo != null)
        {
            int dif = Math.Abs((alvo?.VidaAtual ?? 0) - hpAntes);
            OnAcaoLocal?.Invoke(new DungeonVTT.Core.Models.AcaoCombateDto {
                TipoAcao = feitico.Efeito == EfeitoFeitico.Cura ? DungeonVTT.Core.Models.TipoAcaoCombate.MagiaCura : DungeonVTT.Core.Models.TipoAcaoCombate.MagiaDano,
                AtacanteId = conjurador.Nome,
                AlvoId = alvo?.Nome,
                DanoOuCura = dif
            });
        }

        FinalizarAcao();
        return resultado;
    }

    public void TesteDeMorte(Personagem pc)
    {
        Combate.RealizarTesteDeMorte(pc);
        NotificarMudanca();
    }

    public void FinalizarTurno()
    {
        try { Combate.FinalizarTurno(); }
        catch (InvalidOperationException) { }

        if (ModoOnline && !_processandoRede)
        {
            OnAcaoLocal?.Invoke(new DungeonVTT.Core.Models.AcaoCombateDto {
                TipoAcao = DungeonVTT.Core.Models.TipoAcaoCombate.FimDeTurno
            });
        }

        ProcessarFimDeCombate();
        NotificarMudanca();
    }

    private void ProcessarFimDeCombate()
    {
        if (!Combate.EmCombate && Tela != TelaAtiva.Resultado)
        {
            Tela = TelaAtiva.Resultado;

            bool vitoria = Jogadores.Any(j => j.EstaVivo);
            if (vitoria)
            {
                UltimoXPGanho = Inimigos.Where(m => !m.EstaVivo).Sum(m => m.XP);
                HouveLevelUp = false;
                UltimosLevelUps.Clear();

                // Auto-saquear corpos esquecidos
                foreach (var inimigo in Inimigos.Where(m => !m.EstaVivo && !m.FoiSaqueado))
                {
                    SaquearMonstro(inimigo);
                }

                if (UltimoXPGanho > 0)
                {
                    foreach (var jogador in Jogadores.Where(j => j.EstaVivo))
                    {
                        int nivelAnterior = jogador.Nivel;
                        int hpMaxAnterior = jogador.VidaMaxima;
                        int profAnterior = jogador.BonusProficiencia;

                        int ganhos = jogador.GanharXP(UltimoXPGanho);
                        if (ganhos > 0)
                        {
                            HouveLevelUp = true;
                            var info = new InfoLevelUp
                            {
                                Personagem = jogador,
                                NivelAnterior = nivelAnterior,
                                NivelNovo = jogador.Nivel,
                                HpMaxAnterior = hpMaxAnterior,
                                HpMaxNovo = jogador.VidaMaxima,
                                ProficienciaAnterior = profAnterior,
                                ProficienciaNova = jogador.BonusProficiencia
                            };

                            // Detecta melhorias e novas habilidades
                            info.NovasHabilidades.Add($"+{jogador.VidaMaxima - hpMaxAnterior} HP Máximo");
                            if (jogador.BonusProficiencia > profAnterior)
                            {
                                info.NovasHabilidades.Add($"Bônus de Proficiência aumentou para +{jogador.BonusProficiencia}!");
                            }
                            if (jogador.Nivel >= 3 && nivelAnterior < 3)
                            {
                                string nomeHab = jogador.Classe switch
                                {
                                    ClassePersonagem.Guerreiro => "Fúria do Mangue (Dano Brutal)",
                                    ClassePersonagem.Mago => "Vórtice Abissal (AoE)",
                                    ClassePersonagem.Ladino => "Ataque Sombrio (Sangramento)",
                                    ClassePersonagem.Clerigo => "Bênção das Águas Sagradas (Cura em Área)",
                                    ClassePersonagem.Paladino => "Golpe Purificador do Capibaribe",
                                    ClassePersonagem.Druida => "Forma do Caranguejo Monstruoso",
                                    ClassePersonagem.Bardo => "Maracatu Atordoante",
                                    ClassePersonagem.Monge => "Passo das Sombras da Aurora",
                                    ClassePersonagem.Ranger => "Flecha Vorpal Envenenada",
                                    ClassePersonagem.Feiticeiro => "Explosão de Lama Cósmica",
                                    _ => "Habilidade Especial"
                                };
                                info.NovasHabilidades.Add($"🌟 Desbloqueou: {nomeHab}!");
                            }
                            if (jogador.Nivel >= 5 && nivelAnterior < 5 && (jogador.Classe == ClassePersonagem.Guerreiro || jogador.Classe == ClassePersonagem.Paladino || jogador.Classe == ClassePersonagem.Ranger))
                            {
                                info.NovasHabilidades.Add("⚔️ Ataque Extra Desbloqueado (2 ataques por ação)!");
                            }
                            if (jogador.SlotsDeMagia.Count > 0)
                            {
                                int maxCirculo = jogador.SlotsDeMagia.Keys.DefaultIfEmpty(0).Max();
                                if (maxCirculo > 0)
                                {
                                    info.NovasHabilidades.Add($"🔮 Acesso a Feitiços de Círculo {maxCirculo}!");
                                }
                            }

                            // Equipamento desbloqueado pelo Catálogo
                            try
                            {
                                info.ArmaDesbloqueada = CatalogoItens.CriarArma(jogador.Classe, jogador.Nivel);
                            }
                            catch { }

                            UltimosLevelUps.Add(info);
                        }
                    }

                    if (HouveLevelUp)
                    {
                        ExibirModalLevelUp = true;
                    }
                }

                DispararAutoSave();
            }
        }
    }

    public void SaquearMonstro(Monstro morto)
    {
        if (morto.FoiSaqueado || morto.LootGerado.Count == 0) return;

        var jogadoresVivos = Jogadores.Where(j => j.EstaVivo).ToList();
        if (!jogadoresVivos.Any()) return;

        foreach (var item in morto.LootGerado)
        {
            var recebedor = jogadoresVivos[Random.Shared.Next(jogadoresVivos.Count)];
            recebedor.AdicionarItem(item);
            AdicionarLog($"[LOOT] {recebedor.Nome} encontrou {item.NomeExibicao} no corpo de {morto.Nome}!");
        }

        morto.LootGerado.Clear();
        morto.FoiSaqueado = true;
        NotificarMudanca();
    }

    public void FazerDescansoCurto(Personagem pc)
    {
        // Simplificação: recupera 25% da vida ao falar com NPC/entre estágios
        if (pc.EstaVivo)
        {
            pc.VidaAtual = Math.Min(pc.VidaMaxima, pc.VidaAtual + (pc.VidaMaxima / 4));
            AdicionarLog($"[NPC Ajuda] {pc.Nome} recuperou fôlego.");
            NotificarMudanca();
        }
    }

    public void FazerDescansoLongo()
    {
        foreach (var jogador in Jogadores.Where(j => j.EstaVivo))
        {
            Descanso.DescansoLongo(jogador);
        }
        AdicionarLog("🌅 O grupo descansou. HP e slots restaurados.");
        DispararAutoSave();
        NotificarMudanca();
    }

    public void IniciarCampanhaOnline(Campanha campanha)
    {
        ModoOnline = true;
        CampanhaAtual = campanha;
        Tela = TelaAtiva.Historia;
        NotificarMudanca();
    }

    public void ProcessarAcaoRede(DungeonVTT.Core.Models.AcaoCombateDto acao)
    {
        _processandoRede = true;

        if (acao.TipoAcao == DungeonVTT.Core.Models.TipoAcaoCombate.FimDeTurno)
        {
            FinalizarTurno();
        }
        else if (acao.TipoAcao == DungeonVTT.Core.Models.TipoAcaoCombate.AvancarEstagio)
        {
            AvancarEstagio();
        }
        else if (acao.TipoAcao == DungeonVTT.Core.Models.TipoAcaoCombate.DescansoLongo)
        {
            FazerDescansoLongo();
        }
        else if (acao.TipoAcao == DungeonVTT.Core.Models.TipoAcaoCombate.IniciarEncontro)
        {
            IniciarEncontro();
        }
        else if (acao.AlvoId != null)
        {
            var alvo = Jogadores.Cast<ICriatura>().Concat(Inimigos).FirstOrDefault(c => c.Nome == acao.AlvoId);
            if (alvo != null)
            {
                if (acao.TipoAcao == DungeonVTT.Core.Models.TipoAcaoCombate.MagiaCura || acao.TipoAcao == DungeonVTT.Core.Models.TipoAcaoCombate.DescansoCurto)
                {
                    alvo.VidaAtual = Math.Min(alvo.VidaMaxima, alvo.VidaAtual + acao.DanoOuCura);
                    DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Cura, acao.DanoOuCura, $"+{acao.DanoOuCura} 💖");
                }
                else
                {
                    alvo.VidaAtual -= acao.DanoOuCura;
                    if (alvo.VidaAtual <= 0 && alvo is Monstro)
                    {
                        alvo.VidaAtual = 0; // garante que não fique negativo
                    }

                    if (acao.EhAcertoCritico)
                    {
                        DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.DanoCritico, acao.DanoOuCura, $"⚡ CRÍTICO! -{acao.DanoOuCura}");
                    }
                    else if (acao.EhErroCritico)
                    {
                        DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Erro, 0, "💀 FUMBLE!");
                    }
                    else if (acao.DanoOuCura > 0)
                    {
                        DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.DanoNormal, acao.DanoOuCura, $"-{acao.DanoOuCura} 🗡️");
                    }
                    else
                    {
                        DispararEfeitoVisual(alvo.Nome, TipoEfeitoVisual.Erro, 0, "💨 ERROU!");
                    }
                }
            }
        }
        
        _processandoRede = false;
        NotificarMudanca();
    }

    // ── Log ───────────────────────────────────────────────────────────────────

    public void AdicionarLog(string mensagem, bool isLocal = true)
    {
        LogCombate.Add(new EntradaLog(mensagem, DateTime.Now));
        if (LogCombate.Count > 200) LogCombate.RemoveAt(0);

        if (ModoOnline && isLocal && !_processandoRede)
        {
            OnLogLocal?.Invoke(mensagem);
        }

        NotificarMudanca();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void FinalizarAcao()
    {
        ProcessarFimDeCombate();
        NotificarMudanca();
    }

    private void NotificarMudanca() => OnChange?.Invoke();

    private static Personagem CriarPersonagem(ClassePersonagem classe, string nome) => classe switch
    {
        ClassePersonagem.Guerreiro => FichaService.CriarGuerreiroBasico(nome),
        ClassePersonagem.Mago      => FichaService.CriarMagoBasico(nome),
        ClassePersonagem.Ladino    => FichaService.CriarLadinoBasico(nome),
        ClassePersonagem.Druida    => FichaService.CriarDruidaBasico(nome),
        ClassePersonagem.Clerigo   => FichaService.CriarClerigoBasico(nome),
        ClassePersonagem.Paladino  => FichaService.CriarPaladinoBasico(nome),
        ClassePersonagem.Bardo     => FichaService.CriarBardoBasico(nome),
        ClassePersonagem.Monge     => FichaService.CriarMongeBasico(nome),
        ClassePersonagem.Ranger    => FichaService.CriarRangerBasico(nome),
        ClassePersonagem.Feiticeiro=> FichaService.CriarFeiticeiroBasico(nome),
        ClassePersonagem.Necromante=> FichaService.CriarNecromanteBasico(nome),
        _ => FichaService.CriarGuerreiroBasico(nome)
    };
}

// ── Value Objects ─────────────────────────────────────────────────────────────

public enum TelaAtiva { Menu, Selecao, Historia, Combate, Resultado, Lobby, Login, Registro }

public record EntradaLog(string Mensagem, DateTime Timestamp);

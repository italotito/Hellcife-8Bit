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

    public event Action? OnChange;
    public event Action<DungeonVTT.Core.Models.AcaoCombateDto>? OnAcaoLocal;
    public event Action<string>? OnLogLocal;
    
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
        Combate.IniciarEncontro(Jogadores.Cast<ICriatura>().Concat(Inimigos));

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
        var danoCausado = hpAntes - alvo.VidaAtual;

        if (ModoOnline && !_processandoRede)
        {
            OnAcaoLocal?.Invoke(new DungeonVTT.Core.Models.AcaoCombateDto {
                TipoAcao = DungeonVTT.Core.Models.TipoAcaoCombate.AtaqueNormal,
                AtacanteId = atacante.Nome,
                AlvoId = alvo.Nome,
                DanoOuCura = Math.Max(0, danoCausado),
                EhAcertoCritico = resultado == ResultadoAtaque.AcertoCritico,
                EhErroCritico = resultado == ResultadoAtaque.ErroCritico
            });
        }
        
        // Se errou o ataque (Erro ou ErroCritico) e ainda está em combate, passa a vez automaticamente.
        if (Combate.EmCombate && (resultado == ResultadoAtaque.Erro || resultado == ResultadoAtaque.ErroCritico))
        {
            FinalizarTurno();
        }
        else
        {
            FinalizarAcao();
        }
    }

    public ResultadoMagia ConjurarFeitico(Personagem conjurador, Feitico feitico, int circulo, ICriatura? alvo = null)
    {
        var hpAntes = alvo?.VidaAtual ?? 0;
        var resultado = Magia.Conjurar(conjurador, feitico, circulo, alvo);
        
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

                // Auto-saquear corpos esquecidos
                foreach (var inimigo in Inimigos.Where(m => !m.EstaVivo && !m.FoiSaqueado))
                {
                    SaquearMonstro(inimigo);
                }

                if (UltimoXPGanho > 0)
                {
                    foreach (var jogador in Jogadores.Where(j => j.EstaVivo))
                    {
                        int ganhos = jogador.GanharXP(UltimoXPGanho);
                        if (ganhos > 0) HouveLevelUp = true;
                    }
                }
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
            // In online, if the host calls DescansoLongo and then AvancarEstagio, 
            // the second packet handles AvancarEstagio. Wait! In Resultado.razor, 
            // the button calls DescansoLongo but wait, the button in Resultado.razor 
            // only calls DescansoLongo. Then how does it advance?
            // Ah, wait! The user will click "Avançar" next.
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
                }
                else
                {
                    alvo.VidaAtual -= acao.DanoOuCura;
                    if (alvo.VidaAtual <= 0 && alvo is Monstro m)
                    {
                        alvo.VidaAtual = 0; // garante que não fique negativo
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
        _ => FichaService.CriarGuerreiroBasico(nome)
    };
}

// ── Value Objects ─────────────────────────────────────────────────────────────

public enum TelaAtiva { Menu, Selecao, Historia, Combate, Resultado, Lobby, Login, Registro }

public record EntradaLog(string Mensagem, DateTime Timestamp);

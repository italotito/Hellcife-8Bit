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
    public Personagem? Jogador1 { get; private set; }
    public Personagem? Jogador2 { get; private set; }

    // ── Inimigos ──────────────────────────────────────────────────────────────
    public List<Monstro> Inimigos { get; private set; } = new();

    // ── Estado da Tela ────────────────────────────────────────────────────────
    public TelaAtiva Tela { get; private set; } = TelaAtiva.Menu;

    // ── Log de Combate ────────────────────────────────────────────────────────
    public List<EntradaLog> LogCombate { get; } = new();

    // ── Notificação de mudança para re-render do Blazor ───────────────────────
    public event Action? OnChange;

    public EstadoJogo()
    {
        Combate  = new CombateService(Motor);
        Magia    = new MagiaService(Motor);
        Descanso = new DescansoService(Motor);

        Combate.AoLogar  += msg => AdicionarLog(msg.Mensagem);
        Magia.AoLogar    += msg => AdicionarLog(msg);
        Descanso.AoLogar += msg => AdicionarLog(msg);
    }

    // ── Navegação ─────────────────────────────────────────────────────────────

    public void IrPara(TelaAtiva tela)
    {
        Tela = tela;
        NotificarMudanca();
    }

    // ── Setup do Encontro ─────────────────────────────────────────────────────

    public void DefinirJogador1(ClassePersonagem classe) =>
        Jogador1 = CriarPersonagem(classe, "Jogador 1");

    public void DefinirJogador2(ClassePersonagem classe) =>
        Jogador2 = CriarPersonagem(classe, "Jogador 2");

    public void AdicionarInimigo(Monstro m) => Inimigos.Add(m);

    public void IniciarEncontro()
    {
        LogCombate.Clear();
        Inimigos.Clear();
        Inimigos.Add(Monstro.CriarGoblin());
        Inimigos.Add(Monstro.CriarEsqueleto());

        var participantes = new List<ICriatura>();
        if (Jogador1 != null) participantes.Add(Jogador1);
        if (Jogador2 != null) participantes.Add(Jogador2);
        participantes.AddRange(Inimigos);

        Combate.IniciarEncontro(participantes);
        Tela = TelaAtiva.Combate;
        NotificarMudanca();
    }

    // ── Ações de Combate ──────────────────────────────────────────────────────

    public void ExecutarAtaque(ICriatura atacante, ICriatura alvo, string dado, int bonus, int modDano, TipoDano tipo)
    {
        Combate.ResolverAtaque(atacante, alvo, dado, bonus, modDano, tipo);
        FinalizarAcao();
    }

    public ResultadoMagia ConjurarFeitico(Personagem conjurador, Feitico feitico, int circulo, ICriatura? alvo = null)
    {
        var resultado = Magia.Conjurar(conjurador, feitico, circulo, alvo);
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

        if (!Combate.EmCombate)
            Tela = TelaAtiva.Resultado;

        NotificarMudanca();
    }

    public void FazerDescansoLongo()
    {
        if (Jogador1?.EstaVivo == true) Descanso.DescansoLongo(Jogador1);
        if (Jogador2?.EstaVivo == true) Descanso.DescansoLongo(Jogador2);
        AdicionarLog("🌅 O grupo descansou. HP e slots restaurados.");
        NotificarMudanca();
    }

    // ── Log ───────────────────────────────────────────────────────────────────

    private void AdicionarLog(string mensagem)
    {
        LogCombate.Add(new EntradaLog(mensagem, DateTime.Now));
        if (LogCombate.Count > 200) LogCombate.RemoveAt(0);
        NotificarMudanca();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void FinalizarAcao()
    {
        if (!Combate.EmCombate)
            Tela = TelaAtiva.Resultado;
        NotificarMudanca();
    }

    private void NotificarMudanca() => OnChange?.Invoke();

    private static Personagem CriarPersonagem(ClassePersonagem classe, string nome) => classe switch
    {
        ClassePersonagem.Guerreiro => FichaService.CriarGuerreiroBasico(nome),
        ClassePersonagem.Mago      => FichaService.CriarMagoBasico(nome),
        ClassePersonagem.Ladino    => FichaService.CriarLadinoBasico(nome),
        ClassePersonagem.Druida    => FichaService.CriarDruidaBasico(nome),
        _ => FichaService.CriarGuerreiroBasico(nome)
    };
}

// ── Value Objects ─────────────────────────────────────────────────────────────

public enum TelaAtiva { Menu, Selecao, Combate, Resultado }

public record EntradaLog(string Mensagem, DateTime Timestamp);

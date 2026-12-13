using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;
using HellcifeBit.Client3D.Network;

namespace HellcifeBit.Client3D.Core;

/// <summary>
/// Ponto de entrada (Bootstrap) da cena principal de jogo (Main.tscn).
/// Reaproveita os serviços persistentes de NetworkSessionState e SignalRClientService (Autoloads)
/// para manter compatibilidade total com todas as fases anteriores.
/// </summary>
public partial class GameBootstrap : Node3D
{
    public static GameBootstrap? Instance { get; private set; }

    [Export]
    public string NomeHeroiPadrao { get; set; } = "Sobrevivente do Ipsep";

    public MotorRpg Motor { get; private set; } = null!;
    public CombateService Combate { get; private set; } = null!;
    public MagiaService Magia { get; private set; } = null!;
    public DescansoService Descanso { get; private set; } = null!;
    public FichaService Ficha { get; private set; } = null!;
    public Campanha CampanhaAtual => NetworkSessionState.Instance?.CampanhaAtual ?? _campanhaFallback!;
    public List<Personagem> Party => NetworkSessionState.Instance?.Party ?? _partyFallback;
    public Personagem? HeroiLocal => NetworkSessionState.Instance?.HeroiLocal ?? _heroiFallback;
    public SignalRClientService? Rede => SignalRClientService.Instance;

    private Campanha? _campanhaFallback;
    private readonly List<Personagem> _partyFallback = new();
    private Personagem? _heroiFallback;
    private bool _coreInicializado;

    public override void _EnterTree()
    {
        Instance = this;
        InicializarCoreRpg();
    }

    public override void _ExitTree()
    {
        if (Motor != null)
        {
            Motor.AoRolar -= OnDadoRolado;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public override void _Ready()
    {
        InicializarCoreRpg();
        ExecutarDiagnosticoInicial();
    }

    private void InicializarCoreRpg()
    {
        if (_coreInicializado) return;
        _coreInicializado = true;

        var session = NetworkSessionState.Instance;
        if (session != null)
        {
            Motor = session.Motor;
            Combate = session.Combate;
            Magia = session.Magia;
            Descanso = session.Descanso;
            Ficha = session.Ficha;
        }
        else
        {
            Motor = new MotorRpg();
            Combate = new CombateService(Motor);
            Magia = new MagiaService(Motor);
            Descanso = new DescansoService(Motor);
            Ficha = new FichaService();
            _campanhaFallback = CampanhaService.CriarCampanhaHellcife();
            _heroiFallback = CriarHeroiPorClasse(ClassePersonagem.Guerreiro, NomeHeroiPadrao);
            _partyFallback.Add(_heroiFallback);
        }

        Motor.AoRolar += OnDadoRolado;
    }

    private void ExecutarDiagnosticoInicial()
    {
        var mapa = CampanhaAtual.MapaAtual;
        var estagio = mapa?.EstagioAtual;

        GD.Print("============================================================");
        GD.Print($"[Hellcife 3D] Bootstrap ativo — {CampanhaAtual.Nome}");
        GD.Print($"[Hellcife 3D] Modo: {(NetworkSessionState.Instance?.ModoSoloOffline == false ? "ONLINE (SignalR)" : "SOLO OFFLINE")}");
        GD.Print($"[Hellcife 3D] Mapa: {mapa?.Nome ?? "N/A"} | Estágio: {estagio?.Nome ?? "N/A"}");
        if (HeroiLocal != null)
        {
            GD.Print($"[Hellcife 3D] Herói: {HeroiLocal.Nome} ({HeroiLocal.Classe} Nv.{HeroiLocal.Nivel}) | Party: {Party.Count}/4");
        }
        GD.Print("============================================================");
    }

    public static Personagem CriarHeroiPorClasse(ClassePersonagem classe, string nome)
        => NetworkSessionState.CriarHeroiPorClasse(classe, nome);

    private void OnDadoRolado(ResultadoRolagem resultado)
    {
        GD.Print($"[MotorRpg] {resultado.Rotulo}: {resultado.FormulaFormatada}");
    }
}

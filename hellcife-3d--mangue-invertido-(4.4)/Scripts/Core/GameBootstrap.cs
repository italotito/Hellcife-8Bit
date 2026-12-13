using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;
using HellcifeBit.Client3D.Network;

namespace HellcifeBit.Client3D.Core;

/// <summary>
/// Ponto de entrada (Bootstrap) do cliente 3D/2.5D.
/// Inicializa os serviços D&amp;D 5e reais do HellcifeBit.Core (MotorRpg, CombateService, MagiaService, Campanha)
/// e integra os eventos de rede do SignalRClientService.
/// </summary>
public partial class GameBootstrap : Node3D
{
    public static GameBootstrap? Instance { get; private set; }

    [Export]
    public NodePath SignalRServicePath { get; set; } = new("SignalRClientService");

    [Export]
    public string NomeHeroiPadrao { get; set; } = "Sobrevivente do Ipsep";

    public MotorRpg Motor { get; private set; } = null!;
    public CombateService Combate { get; private set; } = null!;
    public MagiaService Magia { get; private set; } = null!;
    public FichaService Ficha { get; private set; } = null!;
    public Campanha CampanhaAtual { get; private set; } = null!;
    public List<Personagem> Party { get; } = new();
    public Personagem? HeroiLocal { get; private set; }
    public SignalRClientService? Rede { get; private set; }

    private bool _coreInicializado;

    public override void _EnterTree()
    {
        if (Instance != null && Instance != this)
        {
            GD.PushWarning("[GameBootstrap] Instância duplicada detectada; substituindo referência estática.");
        }

        Instance = this;
        InicializarCoreRpg();
    }

    public override void _ExitTree()
    {
        if (Rede != null)
        {
            Rede.SalaAtualizada -= OnSalaAtualizada;
            Rede.CampanhaIniciada -= OnCampanhaIniciada;
            Rede.ErroServidorRecebido -= OnErroServidor;
        }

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
        ConectarEventosRede();
        ExecutarDiagnosticoInicial();
    }

    private void InicializarCoreRpg()
    {
        if (_coreInicializado) return;
        _coreInicializado = true;

        Motor = new MotorRpg();
        Motor.AoRolar += OnDadoRolado;

        Combate = new CombateService(Motor);
        Magia = new MagiaService(Motor);
        Ficha = new FichaService();

        CampanhaAtual = CampanhaService.CriarCampanhaHellcife();

        HeroiLocal = CriarHeroiPorClasse(ClassePersonagem.Guerreiro, NomeHeroiPadrao);
        Party.Clear();
        Party.Add(HeroiLocal);
    }

    private void ConectarEventosRede()
    {
        Rede = GetNodeOrNull<SignalRClientService>(SignalRServicePath) ?? SignalRClientService.Instance;
        if (Rede == null)
        {
            GD.PushWarning("[GameBootstrap] SignalRClientService não encontrado na cena.");
            return;
        }

        Rede.SalaAtualizada += OnSalaAtualizada;
        Rede.CampanhaIniciada += OnCampanhaIniciada;
        Rede.ErroServidorRecebido += OnErroServidor;
    }

    private void ExecutarDiagnosticoInicial()
    {
        var primeiroMapa = CampanhaAtual.Mapas.FirstOrDefault();
        var primeiroEstagio = primeiroMapa?.Estagios.FirstOrDefault();

        GD.Print("============================================================");
        GD.Print($"[Hellcife 3D] Bootstrap concluído — {CampanhaAtual.Nome}");
        GD.Print($"[Hellcife 3D] Mapa Inicial: {primeiroMapa?.Nome ?? "N/A"} | Estágio: {primeiroEstagio?.Nome ?? "N/A"}");

        if (HeroiLocal != null)
        {
            GD.Print($"[Hellcife 3D] Herói Local: {HeroiLocal.Nome} ({HeroiLocal.Classe} Nv.{HeroiLocal.Nivel}) | HP {HeroiLocal.VidaAtual}/{HeroiLocal.VidaMaxima} | CA {HeroiLocal.ClasseArmadura}");
            var testeD20 = Motor.RolarD20(HeroiLocal.GetPericia(TipoPericia.Percepcao), "Percepção — Névoa do Mangue");
            GD.Print($"[Hellcife 3D] Teste MotorRpg OK: {testeD20}");
        }

        GD.Print("============================================================");
    }

    public static Personagem CriarHeroiPorClasse(ClassePersonagem classe, string nome)
    {
        return classe switch
        {
            ClassePersonagem.Guerreiro  => FichaService.CriarGuerreiroBasico(nome),
            ClassePersonagem.Mago       => FichaService.CriarMagoBasico(nome),
            ClassePersonagem.Ladino     => FichaService.CriarLadinoBasico(nome),
            ClassePersonagem.Clerigo    => FichaService.CriarClerigoBasico(nome),
            ClassePersonagem.Paladino   => FichaService.CriarPaladinoBasico(nome),
            ClassePersonagem.Druida     => FichaService.CriarDruidaBasico(nome),
            ClassePersonagem.Bardo      => FichaService.CriarBardoBasico(nome),
            ClassePersonagem.Monge      => FichaService.CriarMongeBasico(nome),
            ClassePersonagem.Ranger     => FichaService.CriarRangerBasico(nome),
            ClassePersonagem.Feiticeiro => FichaService.CriarFeiticeiroBasico(nome),
            _                           => FichaService.CriarGuerreiroBasico(nome)
        };
    }

    private void OnDadoRolado(ResultadoRolagem resultado)
    {
        GD.Print($"[MotorRpg] {resultado.Rotulo}: {resultado.FormulaFormatada}");
    }

    private void OnSalaAtualizada(SalaOnline sala)
    {
        Party.Clear();
        foreach (var jogador in sala.Jogadores)
        {
            if (jogador.Personagem != null)
            {
                Party.Add(jogador.Personagem);
            }
        }

        var meuJogador = Rede?.ObterMeuJogador();
        if (meuJogador?.Personagem != null)
        {
            HeroiLocal = meuJogador.Personagem;
        }

        GD.Print($"[GameBootstrap] Sala {sala.Id} sincronizada ({sala.Jogadores.Count}/{sala.MaxJogadores} jogadores).");
    }

    private void OnCampanhaIniciada(Campanha campanha)
    {
        CampanhaAtual = campanha;
        GD.Print($"[GameBootstrap] Campanha online iniciada: {campanha.Nome}");
    }

    private void OnErroServidor(string erro)
    {
        GD.PushWarning($"[GameBootstrap] Erro do servidor: {erro}");
    }
}

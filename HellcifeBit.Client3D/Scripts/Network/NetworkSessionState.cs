using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;

namespace HellcifeBit.Client3D.Network;

/// <summary>
/// Autoload persistente entre cenas (MainMenuLobby -> Main -> Mapas).
/// Armazena sessão JWT, modo Solo Offline vs Multiplayer Online, carteira de pratas
/// e as instâncias reais do HellcifeBit.Core (MotorRpg, CombateService, MagiaService, DescansoService, Campanha).
/// </summary>
public partial class NetworkSessionState : Node
{
    public static NetworkSessionState? Instance { get; private set; }

    // ── Sessão de Autenticação / Modo de Jogo ─────────────────────────────────

    public string ServerBaseUrl { get; set; } = "http://localhost:5236";
    public string? JwtToken { get; private set; }
    public int? UsuarioId { get; private set; }
    public string Apelido { get; private set; } = "Sobrevivente";
    public bool IsMestre { get; private set; }
    public bool ModoSoloOffline { get; private set; } = true;

    public bool EstaAutenticado => !string.IsNullOrWhiteSpace(JwtToken);

    // ── Estado Real do HellcifeBit.Core ───────────────────────────────────────

    public MotorRpg Motor { get; private set; } = null!;
    public CombateService Combate { get; private set; } = null!;
    public MagiaService Magia { get; private set; } = null!;
    public DescansoService Descanso { get; private set; } = null!;
    public FichaService Ficha { get; private set; } = null!;

    public Campanha CampanhaAtual { get; private set; } = null!;
    public List<Personagem> Party { get; } = new();
    public Personagem HeroiLocal { get; private set; } = null!;
    public int MoedasPrata { get; set; } = 120;

    /// <summary>Se o herói falhou em teste ambiental (ex: RAC na névoa da Lagoa do Araçá), aplica desvantagem no próximo encontro.</summary>
    public bool DesvantagemAmbientalAtiva { get; set; }

    public event Action? EstadoPartyAlterado;

    public override void _EnterTree()
    {
        if (Instance != null && Instance != this)
        {
            GD.PushWarning("[NetworkSessionState] Instância duplicada detectada.");
        }

        Instance = this;
        InicializarCorePadrao();
    }

    public override void _ExitTree()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void InicializarCorePadrao()
    {
        Motor = new MotorRpg();
        Combate = new CombateService(Motor);
        Magia = new MagiaService(Motor);
        Descanso = new DescansoService(Motor);
        Ficha = new FichaService();

        CampanhaAtual = CampanhaService.CriarCampanhaHellcife();
        HeroiLocal = CriarHeroiPorClasse(ClassePersonagem.Guerreiro, "Sobrevivente do Ipsep");
        Party.Clear();
        Party.Add(HeroiLocal);
    }

    public void DefinirSessaoAuth(AuthResponse auth, string serverUrl)
    {
        ServerBaseUrl = serverUrl;
        JwtToken = auth.Token;
        UsuarioId = auth.UsuarioId;
        Apelido = auth.Apelido;
        IsMestre = auth.IsMestre;
        ModoSoloOffline = false;
    }

    public void LimparSessaoAuth()
    {
        JwtToken = null;
        UsuarioId = null;
        IsMestre = false;
        ModoSoloOffline = true;
    }

    /// <summary>Configura uma campanha Solo/Offline imediata sem exigir servidor ativo.</summary>
    public void IniciarModoSolo(ClassePersonagem classe, string nomeHeroi)
    {
        ModoSoloOffline = true;
        Apelido = string.IsNullOrWhiteSpace(nomeHeroi) ? "Sobrevivente do Ipsep" : nomeHeroi.Trim();
        CampanhaAtual = CampanhaService.CriarCampanhaHellcife();
        HeroiLocal = CriarHeroiPorClasse(classe, Apelido);
        Party.Clear();
        Party.Add(HeroiLocal);
        DesvantagemAmbientalAtiva = false;
        MoedasPrata = 120;
        EstadoPartyAlterado?.Invoke();
    }

    /// <summary>Sincroniza a party local com a sala online vinda do GameHub.</summary>
    public void SincronizarSalaOnline(SalaOnline sala, JogadorOnline? meuJogador)
    {
        ModoSoloOffline = false;
        Party.Clear();

        foreach (var j in sala.Jogadores.OrderBy(x => x.Slot))
        {
            if (j.Personagem != null)
            {
                Party.Add(j.Personagem);
            }
            else if (j.ClasseSelecionada.HasValue)
            {
                Party.Add(CriarHeroiPorClasse(j.ClasseSelecionada.Value, j.Apelido));
            }
        }

        if (meuJogador?.Personagem != null)
        {
            HeroiLocal = meuJogador.Personagem;
        }
        else if (meuJogador?.ClasseSelecionada != null)
        {
            HeroiLocal = Party.FirstOrDefault(p => string.Equals(p.Nome, meuJogador.Apelido, StringComparison.OrdinalIgnoreCase))
                         ?? CriarHeroiPorClasse(meuJogador.ClasseSelecionada.Value, meuJogador.Apelido);
        }
        else if (Party.Count > 0)
        {
            HeroiLocal = Party[0];
        }

        EstadoPartyAlterado?.Invoke();
    }

    public void DefinirCampanhaOnline(Campanha campanha)
    {
        CampanhaAtual = campanha;
        DesvantagemAmbientalAtiva = false;
        EstadoPartyAlterado?.Invoke();
    }

    public void SubstituirHeroiLocal(Personagem novoHeroi)
    {
        int idx = Party.IndexOf(HeroiLocal);
        HeroiLocal = novoHeroi;
        if (idx >= 0)
        {
            Party[idx] = novoHeroi;
        }
        else
        {
            Party.Clear();
            Party.Add(novoHeroi);
        }

        EstadoPartyAlterado?.Invoke();
    }

    /// <summary>Retorna true em Modo Solo Offline ou quando o cliente conectado é o Host da sala SignalR.</summary>
    public bool EhHostLocal()
    {
        if (ModoSoloOffline) return true;
        var signalR = SignalRClientService.Instance;
        if (signalR == null || !signalR.Conectado) return true;
        return signalR.IsHost();
    }

    public static Personagem CriarHeroiPorClasse(ClassePersonagem classe, string nome)
    {
        var p = classe switch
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
            ClassePersonagem.Necromante => FichaService.CriarNecromanteBasico(nome),
            _                           => FichaService.CriarGuerreiroBasico(nome)
        };

        // Garante que o Feiticeiro tenha o ícone oficial do TomoArcano-nivel-1.png
        if (p.Classe == ClassePersonagem.Feiticeiro &&
            p.ArmaEquipada != null &&
            p.ArmaEquipada.Base.Nome.Contains("Tomo", StringComparison.OrdinalIgnoreCase))
        {
            p.ArmaEquipada.Base.ImagemArquivo = "TomoArcano-nivel-1.png";
        }

        return p;
    }

    /// <summary>As 10 classes jogáveis + classe secreta Necromante ativada para testes de mapas.</summary>
    public static readonly ClassePersonagem[] ClassesJogaveis =
    {
        ClassePersonagem.Guerreiro,
        ClassePersonagem.Mago,
        ClassePersonagem.Ladino,
        ClassePersonagem.Clerigo,
        ClassePersonagem.Paladino,
        ClassePersonagem.Druida,
        ClassePersonagem.Bardo,
        ClassePersonagem.Monge,
        ClassePersonagem.Ranger,
        ClassePersonagem.Feiticeiro,
        ClassePersonagem.Necromante
    };
}

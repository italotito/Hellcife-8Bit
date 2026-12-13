using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Audio;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Network;

namespace HellcifeBit.Client3D.UI;

/// <summary>
/// Tela inicial e Lobby Multiplayer 32-bit (640x360 pixel-perfect):
/// - Login / Registro JWT contra HellcifeBit.Server (/api/auth/login e /registrar)
/// - Modo Solo / Offline instantâneo (sem precisar subir servidor)
/// - Criação/entrada em sala de 6 dígitos via SignalR (/gamehub)
/// - Seletor das 10 classes jogáveis com atributos, arma Nível 1 e 2 Poções de Cura vindos do HellcifeBit.Core
/// - Botão [INICIAR AVENTURA] exclusivo do Host.
/// </summary>
public partial class MainMenuLobby : Control
{
    private const string MainGameScenePath = "res://Scenes/Main.tscn";

    // Views
    private Control _authView = null!;
    private Control _lobbyView = null!;
    private Label _globalStatusLabel = null!;

    // Auth View
    private Button _btnTabLogin = null!;
    private Button _btnTabRegister = null!;
    private LineEdit _inputServerUrl = null!;
    private LineEdit _inputNomeReal = null!;
    private LineEdit _inputApelidoOuEmail = null!;
    private LineEdit _inputEmailReg = null!;
    private LineEdit _inputSenha = null!;
    private Button _btnAuthSubmit = null!;

    // Solo Quick-Start panel
    private LineEdit _inputSoloNome = null!;
    private OptionButton _soloClassOption = null!;
    private TextureRect _soloPortrait = null!;
    private Label _soloStatsLabel = null!;
    private Button _btnJogarSolo = null!;

    // Multiplayer Room View
    private Label _roomCodeLabel = null!;
    private LineEdit _inputRoomCode = null!;
    private Button _btnCriarSala = null!;
    private Button _btnEntrarSala = null!;
    private VBoxContainer _playersList = null!;
    private Button _btnPronto = null!;
    private Button _btnIniciarAventura = null!;
    private Button _btnVoltarAuth = null!;

    private GridContainer _classGrid = null!;
    private TextureRect _lobbyPortrait = null!;
    private Label _lobbyClassInfoLabel = null!;

    private bool _modoRegistro;
    private ClassePersonagem _classePreviewAtual = ClassePersonagem.Guerreiro;
    private SignalRClientService? _signalR;

    public override void _Ready()
    {
        _signalR = SignalRClientService.Instance;

        MapearNos();
        AplicarEstiloNeon();
        PopularSeletorClasses();
        ConectarEventos();

        AtualizarModoAuth(registro: false);
        AtualizarPreviewSolo(ClassePersonagem.Guerreiro);
        AtualizarPreviewLobby(ClassePersonagem.Guerreiro);

        if (_signalR != null && _signalR.Conectado)
        {
            MostrarViewLobby();
            if (_signalR.SalaAtual != null)
            {
                RenderizarSala(_signalR.SalaAtual);
            }
        }
        else
        {
            MostrarViewAuth();
        }

        AudioDirector3D.Instance?.SetBiomeAndState(0, MusicGameState.Menu);
    }

    public override void _ExitTree()
    {
        if (_signalR != null)
        {
            _signalR.SalaAtualizada -= OnSalaAtualizada;
            _signalR.CampanhaIniciada -= OnCampanhaIniciada;
            _signalR.ErroServidorRecebido -= OnErroServidor;
        }
    }

    private void MapearNos()
    {
        _globalStatusLabel = GetNode<Label>("RootVBox/Header/Margin/HBox/StatusLabel");
        _authView = GetNode<Control>("RootVBox/Content/AuthView");
        _lobbyView = GetNode<Control>("RootVBox/Content/LobbyView");

        _btnTabLogin = GetNode<Button>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/TabRow/BtnTabLogin");
        _btnTabRegister = GetNode<Button>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/TabRow/BtnTabRegister");
        _inputServerUrl = GetNode<LineEdit>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/InputServerUrl");
        _inputNomeReal = GetNode<LineEdit>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/InputNomeReal");
        _inputApelidoOuEmail = GetNode<LineEdit>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/InputApelidoOuEmail");
        _inputEmailReg = GetNode<LineEdit>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/InputEmailReg");
        _inputSenha = GetNode<LineEdit>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/InputSenha");
        _btnAuthSubmit = GetNode<Button>("RootVBox/Content/AuthView/LeftPanel/Margin/VBox/BtnAuthSubmit");

        _inputSoloNome = GetNode<LineEdit>("RootVBox/Content/AuthView/RightPanel/Margin/VBox/InputSoloNome");
        _soloClassOption = GetNode<OptionButton>("RootVBox/Content/AuthView/RightPanel/Margin/VBox/SoloClassOption");
        _soloPortrait = GetNode<TextureRect>("RootVBox/Content/AuthView/RightPanel/Margin/VBox/PreviewRow/SoloPortrait");
        _soloStatsLabel = GetNode<Label>("RootVBox/Content/AuthView/RightPanel/Margin/VBox/PreviewRow/SoloStatsLabel");
        _btnJogarSolo = GetNode<Button>("RootVBox/Content/AuthView/RightPanel/Margin/VBox/BtnJogarSolo");

        _roomCodeLabel = GetNode<Label>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/RoomCodeLabel");
        _inputRoomCode = GetNode<LineEdit>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/JoinRow/InputRoomCode");
        _btnCriarSala = GetNode<Button>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/CreateRow/BtnCriarSala");
        _btnEntrarSala = GetNode<Button>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/JoinRow/BtnEntrarSala");
        _playersList = GetNode<VBoxContainer>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/PlayersList");
        _btnPronto = GetNode<Button>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/FooterRow/BtnPronto");
        _btnIniciarAventura = GetNode<Button>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/BtnIniciarAventura");
        _btnVoltarAuth = GetNode<Button>("RootVBox/Content/LobbyView/RoomPanel/Margin/VBox/FooterRow/BtnVoltar");

        _classGrid = GetNode<GridContainer>("RootVBox/Content/LobbyView/ClassPanel/Margin/VBox/ClassGrid");
        _lobbyPortrait = GetNode<TextureRect>("RootVBox/Content/LobbyView/ClassPanel/Margin/VBox/PreviewBox/LobbyPortrait");
        _lobbyClassInfoLabel = GetNode<Label>("RootVBox/Content/LobbyView/ClassPanel/Margin/VBox/PreviewBox/LobbyClassInfoLabel");
    }

    private void ConectarEventos()
    {
        _btnTabLogin.Pressed += () => { RetroSfxPlayer.Play(SfxId.UiMove); AtualizarModoAuth(false); };
        _btnTabRegister.Pressed += () => { RetroSfxPlayer.Play(SfxId.UiMove); AtualizarModoAuth(true); };
        _btnAuthSubmit.Pressed += () => { RetroSfxPlayer.Play(SfxId.UiConfirm); _ = ExecutarAuthAsync(); };

        var btnOpcoes = GetNodeOrNull<Button>("RootVBox/Header/Margin/HBox/BtnOpcoes");
        if (btnOpcoes != null)
        {
            btnOpcoes.Pressed += () => SettingsMenuUI.Instance?.Abrir();
        }

        _soloClassOption.ItemSelected += idx =>
        {
            RetroSfxPlayer.Play(SfxId.UiMove);
            var classe = NetworkSessionState.ClassesJogaveis[(int)idx];
            AtualizarPreviewSolo(classe);
        };
        _btnJogarSolo.Pressed += () => { RetroSfxPlayer.Play(SfxId.UiConfirm); IniciarSoloOffline(); };

        _btnCriarSala.Pressed += () => _ = CriarSalaAsync();
        _btnEntrarSala.Pressed += () => _ = EntrarSalaAsync();
        _btnPronto.Pressed += () => _ = AlternarProntoAsync();
        _btnIniciarAventura.Pressed += () => _ = IniciarCampanhaOnlineAsync();
        _btnVoltarAuth.Pressed += () => _ = VoltarParaLoginAsync();

        if (_signalR != null)
        {
            _signalR.SalaAtualizada += OnSalaAtualizada;
            _signalR.CampanhaIniciada += OnCampanhaIniciada;
            _signalR.ErroServidorRecebido += OnErroServidor;
        }
    }

    private void PopularSeletorClasses()
    {
        _soloClassOption.Clear();
        foreach (Node child in _classGrid.GetChildren())
            child.QueueFree();

        foreach (var classe in NetworkSessionState.ClassesJogaveis)
        {
            bool ehNecro = classe == ClassePersonagem.Necromante;
            _soloClassOption.AddItem(ehNecro ? "★ Necromante (SECRETO / TESTE)" : classe.ToString());

            var btn = new Button
            {
                Text = ehNecro ? "★ NECROMANTE (TESTE)" : classe.ToString().ToUpperInvariant(),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0, 20)
            };
            btn.AddThemeFontSizeOverride("font_size", 8);
            if (ehNecro)
            {
                btn.Modulate = new Color(0.92f, 0.55f, 1.0f);
            }

            var classeLocal = classe;
            btn.Pressed += () =>
            {
                AtualizarPreviewLobby(classeLocal);
                if (_signalR != null && _signalR.Conectado && _signalR.SalaAtual != null)
                {
                    _ = _signalR.SelecionarClasseAsync(classeLocal);
                }
            };

            _classGrid.AddChild(btn);
        }
    }

    // ── Autenticação JWT e Modo Solo ──────────────────────────────────────────

    private void AtualizarModoAuth(bool registro)
    {
        _modoRegistro = registro;
        _inputNomeReal.Visible = registro;
        _inputEmailReg.Visible = registro;
        _inputApelidoOuEmail.PlaceholderText = registro ? "Apelido no jogo" : "Email ou Apelido";
        _btnAuthSubmit.Text = registro ? "[REGISTRAR CONTA]" : "[LOGIN + CONECTAR]";
        _btnTabLogin.Disabled = !registro;
        _btnTabRegister.Disabled = registro;
    }

    private async Task ExecutarAuthAsync()
    {
        if (_signalR == null)
        {
            DefinirStatus("Erro: SignalRClientService não inicializado.", true);
            return;
        }

        _signalR.ServerBaseUrl = string.IsNullOrWhiteSpace(_inputServerUrl.Text)
            ? "http://localhost:5236"
            : _inputServerUrl.Text.Trim();

        _btnAuthSubmit.Disabled = true;

        try
        {
            if (_modoRegistro)
            {
                DefinirStatus("Registrando conta no HellcifeBit.Server...");
                var (ok, msg) = await _signalR.RegistrarAsync(new RegisterRequest
                {
                    NomeReal = _inputNomeReal.Text.Trim(),
                    Apelido = _inputApelidoOuEmail.Text.Trim(),
                    Email = _inputEmailReg.Text.Trim(),
                    Senha = _inputSenha.Text
                });

                DefinirStatus(msg, !ok);
                if (ok)
                {
                    AtualizarModoAuth(false);
                }
            }
            else
            {
                DefinirStatus("Autenticando JWT no HellcifeBit.Server...");
                var auth = await _signalR.AutenticarAsync(_inputApelidoOuEmail.Text, _inputSenha.Text);
                if (auth == null)
                {
                    DefinirStatus("Login falhou. Verifique servidor/credenciais ou use Modo Solo.", true);
                    return;
                }

                DefinirStatus($"JWT OK ({auth.Apelido}). Conectando ao /gamehub...");
                bool conectado = await _signalR.ConectarAsync(auth.Token);
                if (conectado)
                {
                    DefinirStatus($"Conectado ao GameHub como {auth.Apelido}!");
                    MostrarViewLobby();
                    RenderizarSala(null);
                }
                else
                {
                    DefinirStatus("Autenticado, mas falhou conexão SignalR (/gamehub).", true);
                }
            }
        }
        finally
        {
            _btnAuthSubmit.Disabled = false;
        }
    }

    private void IniciarSoloOffline()
    {
        int idx = Math.Clamp(_soloClassOption.Selected, 0, NetworkSessionState.ClassesJogaveis.Length - 1);
        var classe = NetworkSessionState.ClassesJogaveis[idx];
        string nome = string.IsNullOrWhiteSpace(_inputSoloNome.Text) ? "Sobrevivente do Ipsep" : _inputSoloNome.Text.Trim();

        NetworkSessionState.Instance?.IniciarModoSolo(classe, nome);
        GetTree().ChangeSceneToFile(MainGameScenePath);
    }

    // ── Lobby de Sala SignalR (Código 6 Dígitos) ──────────────────────────────

    private async Task CriarSalaAsync()
    {
        if (_signalR == null || !_signalR.Conectado) return;
        DefinirStatus("Criando sala no servidor...");
        await _signalR.CriarSalaAsync();
    }

    private async Task EntrarSalaAsync()
    {
        if (_signalR == null || !_signalR.Conectado) return;
        string code = _inputRoomCode.Text.Trim().ToUpperInvariant();
        if (code.Length != 6)
        {
            DefinirStatus("Informe o código de 6 dígitos da sala.", true);
            return;
        }

        DefinirStatus($"Entrando na sala {code}...");
        await _signalR.EntrarSalaAsync(code);
    }

    private async Task AlternarProntoAsync()
    {
        if (_signalR == null || !_signalR.Conectado || _signalR.SalaAtual == null) return;
        await _signalR.AlternarProntoAsync();
    }

    private async Task IniciarCampanhaOnlineAsync()
    {
        if (_signalR == null || !_signalR.Conectado || !_signalR.IsHost()) return;
        DefinirStatus("Iniciando campanha para toda a party...");
        await _signalR.IniciarCampanhaAsync();
    }

    private async Task VoltarParaLoginAsync()
    {
        if (_signalR != null && _signalR.Conectado)
        {
            if (_signalR.SalaAtual != null)
            {
                await _signalR.SairDaSalaAsync();
            }
            await _signalR.DesconectarAsync();
        }
        MostrarViewAuth();
        DefinirStatus("Desconectado. Faça login ou jogue Solo Offline.");
    }

    private void OnSalaAtualizada(SalaOnline sala)
    {
        MostrarViewLobby();
        RenderizarSala(sala);
        DefinirStatus($"Sala {sala.Id} • {sala.Jogadores.Count}/{sala.MaxJogadores} jogadores conectados.");
    }

    private void OnCampanhaIniciada(Campanha campanha)
    {
        DefinirStatus($"Campanha iniciada: {campanha.Nome}!");
        GetTree().ChangeSceneToFile(MainGameScenePath);
    }

    private void OnErroServidor(string erro)
    {
        DefinirStatus($"Servidor: {erro}", true);
    }

    private void RenderizarSala(SalaOnline? sala)
    {
        foreach (Node child in _playersList.GetChildren())
            child.QueueFree();

        if (sala == null)
        {
            _roomCodeLabel.Text = "SALA: NENHUMA (Crie ou entre com código)";
            _btnPronto.Disabled = true;
            _btnIniciarAventura.Disabled = true;
            _btnIniciarAventura.Text = "[INICIAR AVENTURA (APENAS HOST)]";
            return;
        }

        _roomCodeLabel.Text = $"CÓDIGO DA SALA: {sala.Id}  ({sala.Jogadores.Count}/{sala.MaxJogadores})";
        _btnPronto.Disabled = false;

        foreach (var j in sala.Jogadores.OrderBy(x => x.Slot))
        {
            string hostTag = j.IsHost ? " [HOST]" : "";
            string classeTag = j.ClasseSelecionada?.ToString() ?? "Sem classe";
            string prontoTag = j.Pronto ? "✓" : "...";
            bool souEu = _signalR?.SouEu(j) ?? false;

            var lbl = new Label
            {
                Text = $"{j.Slot + 1}. {j.Apelido}{hostTag} — {classeTag} [{prontoTag}]",
                Modulate = souEu ? new Color(0.25f, 1.0f, 0.85f) : new Color(0.9f, 0.9f, 0.98f)
            };
            lbl.AddThemeFontSizeOverride("font_size", 9);
            _playersList.AddChild(lbl);
        }

        bool souHost = _signalR?.IsHost() ?? false;
        _btnIniciarAventura.Disabled = !(souHost && sala.PodeIniciar);
        _btnIniciarAventura.Text = souHost
            ? (sala.PodeIniciar ? "[INICIAR AVENTURA ★]" : "AGUARDANDO TODOS ESCOLHEREM CLASSE")
            : "AGUARDANDO O HOST INICIAR...";
    }

    // ── Previews das 10 Classes (FichaService real do Core) ───────────────────

    private void AtualizarPreviewSolo(ClassePersonagem classe)
    {
        var amostra = NetworkSessionState.CriarHeroiPorClasse(classe, "Herói");
        _soloPortrait.Texture = PixelArtTextureFactory.LoadTexture(PixelArtTextureFactory.GetHeroSpritePath(classe));
        _soloStatsLabel.Text = FormatarResumoFicha(amostra);
    }

    private void AtualizarPreviewLobby(ClassePersonagem classe)
    {
        _classePreviewAtual = classe;
        var amostra = NetworkSessionState.CriarHeroiPorClasse(classe, "Herói");
        _lobbyPortrait.Texture = PixelArtTextureFactory.LoadTexture(PixelArtTextureFactory.GetHeroSpritePath(classe));
        _lobbyClassInfoLabel.Text = FormatarResumoFicha(amostra);
    }

    private static string FormatarResumoFicha(Personagem p)
    {
        int pocoes = p.Inventario.Where(i => i.Base.Tipo == TipoItem.Pocao).Sum(i => i.Quantidade);
        string arma = p.ArmaEquipada?.Base.Nome ?? "Desarmado";
        string dano = p.ArmaEquipada?.Base.DadoDano ?? "1d4";
        string sinergia = p.Classe == ClassePersonagem.Feiticeiro
            ? "\n★ Sinergia Tomo: +2 ATK/+2 Dano"
            : p.Classe == ClassePersonagem.Necromante
                ? "\n💀 SECRETO (TESTE): Crítico + Dano Máx + Ini +20"
                : "";

        return $"{p.Classe.ToString().ToUpperInvariant()} (Nv.1) • HP {p.VidaMaxima} | CA {p.ClasseArmadura}\n" +
               $"FOR {p.Forca} DES {p.Destreza} CON {p.Constituicao} INT {p.Inteligencia} SAB {p.Sabedoria} CAR {p.Carisma}\n" +
               $"Arma Nv.1: {arma} ({dano})\n" +
               $"Itens: {pocoes}x Poção de Vida{sinergia}";
    }

    private void MostrarViewAuth()
    {
        _authView.Visible = true;
        _lobbyView.Visible = false;
    }

    private void MostrarViewLobby()
    {
        _authView.Visible = false;
        _lobbyView.Visible = true;
    }

    private void DefinirStatus(string texto, bool erro = false)
    {
        _globalStatusLabel.Text = texto;
        _globalStatusLabel.Modulate = erro ? new Color(1.0f, 0.38f, 0.42f) : new Color(0.45f, 0.98f, 0.92f);
    }

    private void AplicarEstiloNeon()
    {
        var bgCyan = CriarStyleBox(new Color(0.05f, 0.04f, 0.12f, 0.94f), new Color(0.15f, 0.88f, 0.95f));
        var bgPurple = CriarStyleBox(new Color(0.07f, 0.03f, 0.14f, 0.94f), new Color(0.68f, 0.25f, 0.95f));

        GetNode<PanelContainer>("RootVBox/Header").AddThemeStyleboxOverride("panel", bgPurple);
        GetNode<PanelContainer>("RootVBox/Content/AuthView/LeftPanel").AddThemeStyleboxOverride("panel", bgCyan);
        GetNode<PanelContainer>("RootVBox/Content/AuthView/RightPanel").AddThemeStyleboxOverride("panel", bgPurple);
        GetNode<PanelContainer>("RootVBox/Content/LobbyView/RoomPanel").AddThemeStyleboxOverride("panel", bgCyan);
        GetNode<PanelContainer>("RootVBox/Content/LobbyView/ClassPanel").AddThemeStyleboxOverride("panel", bgPurple);
    }

    private static StyleBoxFlat CriarStyleBox(Color bg, Color border) => new()
    {
        BgColor = bg,
        BorderColor = border,
        BorderWidthLeft = 2,
        BorderWidthRight = 2,
        BorderWidthTop = 2,
        BorderWidthBottom = 2,
        CornerRadiusTopLeft = 2,
        CornerRadiusTopRight = 2,
        CornerRadiusBottomLeft = 2,
        CornerRadiusBottomRight = 2
    };
}

using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Audio;
using HellcifeBit.Client3D.Combat;
using HellcifeBit.Client3D.Entities;
using HellcifeBit.Client3D.Maps;
using HellcifeBit.Client3D.Network;
using HellcifeBit.Client3D.Player;
using HellcifeBit.Client3D.Rendering;
using HellcifeBit.Client3D.UI;

namespace HellcifeBit.Client3D.Core;

public enum TipoEstagioCampanha
{
    Combate,
    LabirintoExploracao,
    SafeHub
}

/// <summary>
/// Diretor orientado a dados que conecta os 6 Mapas 2.5D (Ipsep, Ibura, Lagoa do Araçá,
/// Afogados, Cais José Estelita e Museu de Arte do Nordeste) e seus 31 estágios reais do HellcifeBit.Core.
/// Gerencia troca de cena entre mapas, atmosfera por bioma, NPCs, Safe Hubs, cutscenes,
/// testes ambientais de RAC (Lagoa do Araçá), bifurcações de labirinto e o RecifeWorldMapUI [M].
/// </summary>
public partial class CampaignStageDirector : Node
{
    public static readonly string[] MapScenePaths =
    {
        "res://Scenes/Maps/Ipsep/Ipsep_Area01_OficinaMarquinhos.tscn",
        "res://Scenes/Maps/Mapa02_Ibura.tscn",
        "res://Scenes/Maps/Mapa03_LagoaAraca.tscn",
        "res://Scenes/Maps/Mapa04_Afogados.tscn",
        "res://Scenes/Maps/Mapa05_CaisEstelita.tscn",
        "res://Scenes/Maps/Mapa06_MuseuNordeste.tscn"
    };

    public static readonly string[] IpsepAreaScenePaths =
    {
        "res://Scenes/Maps/Ipsep/Ipsep_Area01_OficinaMarquinhos.tscn",
        "res://Scenes/Maps/Ipsep/Ipsep_Area02_PracaBoqueirao.tscn",
        "res://Scenes/Maps/Ipsep/Ipsep_Area03_PracaSudene.tscn",
        "res://Scenes/Maps/Ipsep/Ipsep_Area04_AvRecife.tscn"
    };

    private static bool _exibirCutsceneAoCarregarProximaCena;

    public static string ResolveScenePath(int mapaIndex, int estagioIndex)
    {
        if (mapaIndex == 0)
        {
            return IpsepAreaScenePaths[Math.Clamp(estagioIndex, 0, IpsepAreaScenePaths.Length - 1)];
        }
        return MapScenePaths[Math.Clamp(mapaIndex, 0, MapScenePaths.Length - 1)];
    }

    public static string ResolverImagemMapaFundo(string? imagemFundoCore, int mapaIdx, int estagioIdx)
    {
        if (!string.IsNullOrWhiteSpace(imagemFundoCore))
        {
            string fileName = System.IO.Path.GetFileName(imagemFundoCore);
            string[] candidates =
            {
                $"res://Assets/img/mapas/{fileName}",
                $"res://Assets/Mapas/{fileName}"
            };
            foreach (var candidate in candidates)
            {
                if (ResourceLoader.Exists(candidate) || System.IO.File.Exists(ProjectSettings.GlobalizePath(candidate)))
                    return candidate;
            }
        }

        if (mapaIdx == 0)
        {
            return estagioIdx switch
            {
                1 => "res://Assets/img/mapas/Mapa_Boqueirao_Invertido.png",
                2 => "res://Assets/img/mapas/Mapa_Sudene_Invertido.png",
                3 => "res://Assets/img/mapas/Mapa_AvenidaRecife_Invertido.png",
                _ => "res://Assets/img/mapas/Mapa_Oficina_Invertido.png"
            };
        }

        return string.Empty;
    }

    [Export]
    public NodePath HeroPath { get; set; } = new("../Heroi");

    [Export]
    public NodePath CombatManagerPath { get; set; } = new("../SeamlessCombatManager");

    [Export]
    public NodePath HudPath { get; set; } = new("../CombatHUD");

    [Export]
    public NodePath NpcUiPath { get; set; } = new("../NpcDialogAndShopUI");

    [Export]
    public NodePath WorldMapUiPath { get; set; } = new("../RecifeWorldMapUI");

    [Export]
    public NodePath AtmospherePath { get; set; } = new("../BiomeAtmosphereController");

    [Export]
    public NodePath NpcsContainerPath { get; set; } = new("../NPCs");

    private HeroController25D? _hero;
    private SeamlessCombatManager? _combatManager;
    private CombatHUD? _hud;
    private NpcDialogAndShopUI? _npcUi;
    private RecifeWorldMapUI? _worldMapUi;
    private BiomeAtmosphereController? _atmosphere;
    private CampaignMapBaseController? _mapController;
    private Node3D? _npcsContainer;
    private PackedScene? _npcPrefab;

    private NetworkSessionState? _session;
    private SignalRClientService? _signalR;

    private Estagio? _estagioAtual;
    private TipoEstagioCampanha _tipoAtual = TipoEstagioCampanha.Combate;
    private int _cenaMapaIndexAtual;

    public Estagio? EstagioAtual => _estagioAtual;
    public TipoEstagioCampanha TipoAtual => _tipoAtual;

    public override void _Ready()
    {
        _session = NetworkSessionState.Instance;
        _signalR = SignalRClientService.Instance;

        _hero = GetNodeOrNull<HeroController25D>(HeroPath);
        _combatManager = GetNodeOrNull<SeamlessCombatManager>(CombatManagerPath);
        _hud = GetNodeOrNull<CombatHUD>(HudPath);
        _npcUi = GetNodeOrNull<NpcDialogAndShopUI>(NpcUiPath);
        _worldMapUi = GetNodeOrNull<RecifeWorldMapUI>(WorldMapUiPath);
        _atmosphere = GetNodeOrNull<BiomeAtmosphereController>(AtmospherePath);
        _mapController = GetParent() as CampaignMapBaseController;
        _npcsContainer = GetNodeOrNull<Node3D>(NpcsContainerPath);
        _npcPrefab = ResourceLoader.Load<PackedScene>("res://Scenes/Entities/NpcInteractable3D.tscn");

        _cenaMapaIndexAtual = _mapController?.MapaIndexPadrao ?? 0;

        // Se o usuário rodou uma cena de mapa ou sub-área do Ipsep diretamente com F6, sincroniza Mapa e Estágio!
        if (_session != null && _mapController != null)
        {
            var sceneFile = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
            if (!sceneFile.EndsWith("Main.tscn", StringComparison.OrdinalIgnoreCase))
            {
                if (_session.CampanhaAtual.MapaAtualIndex != _cenaMapaIndexAtual)
                {
                    _session.CampanhaAtual.MapaAtualIndex = Math.Clamp(_cenaMapaIndexAtual, 0, _session.CampanhaAtual.Mapas.Count - 1);
                }

                if (_mapController.EstagioFixoIndex >= 0 && _session.CampanhaAtual.MapaAtual != null)
                {
                    _session.CampanhaAtual.MapaAtual.EstagioAtualIndex = Math.Clamp(
                        _mapController.EstagioFixoIndex,
                        0,
                        Math.Max(0, _session.CampanhaAtual.MapaAtual.Estagios.Count - 1));
                }
            }
        }

        ConectarEventos();
        CallDeferred(MethodName.InicializarEstagioAtual);
    }

    public override void _ExitTree()
    {
        if (_combatManager != null) _combatManager.EncontroFinalizado -= OnEncontroFinalizado;

        if (_npcUi != null)
        {
            _npcUi.Fechado -= OnModalFechado;
            _npcUi.LogGerado -= OnNpcUiLog;
            _npcUi.PartyAtualizada -= OnNpcUiPartyAtualizada;
        }

        if (_worldMapUi != null)
        {
            _worldMapUi.ViagemSolicitada -= OnViagemMapaMundiSolicitada;
            _worldMapUi.Fechado -= OnModalFechado;
        }

        if (_hud != null)
        {
            _hud.OnCutscenePuladaLocal -= OnCutscenePuladaLocal;
            _hud.OnAvancarEstagioSolicitado -= OnAvancarEstagioSolicitado;
            _hud.OnEscolhaRotaSolicitada -= OnEscolhaRotaSolicitada;
            _hud.OnVoltarLobbySolicitado -= OnVoltarLobbySolicitado;
        }

        if (StageTransitionUI.Instance != null)
        {
            StageTransitionUI.Instance.CutscenePuladaLocal -= OnCutscenePuladaLocal;
        }

        if (_signalR != null)
        {
            _signalR.CutscenePuladaPeloHost -= OnCutscenePuladaRemotamente;
            _signalR.EstagioSincronizadoPeloHost -= OnEstagioSincronizadoRemotamente;
            _signalR.RotaEscolhidaPeloHost -= OnRotaEscolhidaRemotamente;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.M)
        {
            if (_combatManager != null && _combatManager.EmCombate) return;
            if (_npcUi != null && _npcUi.EstaAberto) return;

            if (_worldMapUi != null)
            {
                if (_worldMapUi.EstaAberto)
                {
                    _worldMapUi.Fechar();
                }
                else
                {
                    if (_hero != null)
                    {
                        _hero.MovimentoBloqueado = true;
                        _hero.Velocity = Vector3.Zero;
                    }
                    _worldMapUi.Abrir();
                }
                GetViewport().SetInputAsHandled();
            }
        }
    }

    private void ConectarEventos()
    {
        if (_combatManager != null) _combatManager.EncontroFinalizado += OnEncontroFinalizado;

        if (_npcUi != null)
        {
            _npcUi.Fechado += OnModalFechado;
            _npcUi.LogGerado += OnNpcUiLog;
            _npcUi.PartyAtualizada += OnNpcUiPartyAtualizada;
        }

        if (_worldMapUi != null)
        {
            _worldMapUi.ViagemSolicitada += OnViagemMapaMundiSolicitada;
            _worldMapUi.Fechado += OnModalFechado;
        }

        if (_hud != null)
        {
            _hud.OnCutscenePuladaLocal += OnCutscenePuladaLocal;
            _hud.OnAvancarEstagioSolicitado += OnAvancarEstagioSolicitado;
            _hud.OnEscolhaRotaSolicitada += OnEscolhaRotaSolicitada;
            _hud.OnVoltarLobbySolicitado += OnVoltarLobbySolicitado;
        }

        if (StageTransitionUI.Instance != null)
        {
            StageTransitionUI.Instance.CutscenePuladaLocal += OnCutscenePuladaLocal;
        }

        if (_signalR != null)
        {
            _signalR.CutscenePuladaPeloHost += OnCutscenePuladaRemotamente;
            _signalR.EstagioSincronizadoPeloHost += OnEstagioSincronizadoRemotamente;
            _signalR.RotaEscolhidaPeloHost += OnRotaEscolhidaRemotamente;
        }
    }

    private void InicializarEstagioAtual()
    {
        bool mostrarCutscene = _exibirCutsceneAoCarregarProximaCena;
        _exibirCutsceneAoCarregarProximaCena = false;
        _ = CarregarEstagioAtualAsync(exibirCutsceneDeEntrada: mostrarCutscene);
    }

    public async Task CarregarEstagioAtualAsync(bool exibirCutsceneDeEntrada)
    {
        if (_session == null) return;

        int mapaIdx = Math.Clamp(_session.CampanhaAtual.MapaAtualIndex, 0, MapScenePaths.Length - 1);
        int estagioIdx = _session.CampanhaAtual.MapaAtual?.EstagioAtualIndex ?? 0;

        // Se o estágio pertence a outro bairro ou sub-área dedicada do Ipsep, troca para a cena 3D exata!
        string targetScene = ResolveScenePath(mapaIdx, estagioIdx);
        string currentScene = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
        bool precisaTrocarCena = (_mapController != null && mapaIdx != _cenaMapaIndexAtual)
            || (_mapController != null && _mapController.EstagioFixoIndex >= 0 && _mapController.EstagioFixoIndex != estagioIdx)
            || (mapaIdx == 0 && !currentScene.Equals(targetScene, StringComparison.OrdinalIgnoreCase) && !currentScene.EndsWith("Main.tscn", StringComparison.OrdinalIgnoreCase));

        if (precisaTrocarCena)
        {
            _exibirCutsceneAoCarregarProximaCena = exibirCutsceneDeEntrada;
            GetTree().ChangeSceneToFile(targetScene);
            return;
        }

        var mapa = _session.CampanhaAtual.MapaAtual;
        var estagio = mapa?.EstagioAtual;
        if (mapa == null || estagio == null) return;

        _estagioAtual = estagio;
        _tipoAtual = ClassificarEstagio(estagio);
        bool ehSafeHub = _tipoAtual == TipoEstagioCampanha.SafeHub;

        _hud?.OcultarPainelAvanco();
        _atmosphere?.AplicarAtmosferaBioma(mapaIdx, ehSafeHub, mapa.EstagioAtualIndex);
        _mapController?.AtualizarLandmarksEstagio(mapa.EstagioAtualIndex, ehSafeHub);

        if (_hero != null)
        {
            _hero.Position = new Vector3(-7.2f, 0.05f, 1.4f);
            _hero.MovimentoBloqueado = false;
        }

        PopularNpcsDoEstagio(estagio, ehSafeHub);

        var inimigos = estagio.Inimigos;
        if (mapaIdx == 0 && mapa.EstagioAtualIndex == 0 && inimigos.Count == 0)
        {
            inimigos = new List<Monstro> { Monstro.CriarPneuAmaldicoado(), Monstro.CriarMotorAmaldicoado() };
        }
        _combatManager?.CarregarEstagioDinamico(mapa.Nome, estagio, inimigos);

        _hud?.AtualizarParty(_session.Party, _session.HeroiLocal);
        _hud?.AdicionarLog($"🗺 {mapa.Nome} — {estagio.Nome}");

        if (exibirCutsceneDeEntrada)
        {
            if (_hero != null) _hero.MovimentoBloqueado = true;

            bool podePular = _session.EhHostLocal();
            if (StageTransitionUI.Instance != null)
            {
                await StageTransitionUI.Instance.ShowStageTransitionAsync(
                    mapa,
                    mapaIdx + 1,
                    estagio,
                    mapa.EstagioAtualIndex + 1,
                    podePular);
                _combatManager?.MarcarCutsceneJaExibida();
            }
            else if (_hud != null)
            {
                string ogvPath = ResolverCaminhoCutsceneOgv(estagio.VideoCutscene);
                string backdropPath = ResolverImagemMapaFundo(estagio.ImagemFundo, mapaIdx, mapa.EstagioAtualIndex);
                await _hud.MostrarCutsceneIntroAsync(
                    $"{mapa.Nome} — {estagio.Nome}",
                    estagio.Descricao,
                    ogvPath,
                    podePular,
                    backdropPath);
                _combatManager?.MarcarCutsceneJaExibida();
            }

            if (_hero != null) _hero.MovimentoBloqueado = false;
        }

        if (RequerTesteAmbiental(estagio) && !ehSafeHub)
        {
            ExecutarTesteAmbiental(estagio.Nome, Atributo.Sabedoria, cd: 12);
        }
        else
        {
            _session.DesvantagemAmbientalAtiva = false;
        }

        AtualizarBadgeStatusHeroi();

        bool aplicarReverb = mapaIdx == 5 || (mapaIdx == 3 && ehSafeHub);
        bool aplicarLowPass = (_session.DesvantagemAmbientalAtiva || mapaIdx == 3) && !ehSafeHub;
        AudioDirector3D.Instance?.SetBiomeAndState(
            mapaIdx,
            ehSafeHub ? MusicGameState.SafeHub : MusicGameState.Exploration,
            aplicarReverb: aplicarReverb,
            aplicarLowPass: aplicarLowPass);

        if (ehSafeHub)
        {
            _hud?.DefinirModoExploracao($"PONTO SEGURO: {estagio.Nome} • [E] Descansar/Loja | [M] Mapa Recife");
            _hud?.AdicionarLog("⛺ Ponto Seguro! Fale com os NPCs [E] para Descanso Longo ou Mercador.");
            ExibirOpcoesProgressao();
        }
        else
        {
            _hud?.DefinirModoExploracao($"{estagio.Nome} • WASD | [E] NPCs | [M] Mapa | [I] Bolsa");
        }
    }

    public static TipoEstagioCampanha ClassificarEstagio(Estagio estagio)
    {
        if (estagio.Inimigos.Count == 0
            || estagio.Nome.Contains("Ponto Seguro", StringComparison.OrdinalIgnoreCase)
            || estagio.Nome.Contains("Oásis dos Druidas", StringComparison.OrdinalIgnoreCase)
            || estagio.Nome.Contains("Terreiro da Estação Velha", StringComparison.OrdinalIgnoreCase)
            || estagio.Nome.Contains("Museu do Trem Abandonado", StringComparison.OrdinalIgnoreCase)
            || estagio.Nome.Contains("Jardim Secreto", StringComparison.OrdinalIgnoreCase))
        {
            return TipoEstagioCampanha.SafeHub;
        }

        if (estagio.Nome.Contains("Labirinto", StringComparison.OrdinalIgnoreCase))
        {
            return TipoEstagioCampanha.LabirintoExploracao;
        }

        return TipoEstagioCampanha.Combate;
    }

    public bool ExecutarTesteAmbiental(string nomePerigo, Atributo atributo, int cd)
    {
        if (_session == null) return true;

        var heroi = _session.HeroiLocal;
        int bonus = heroi.GetSalvaguarda(atributo);
        var rolagem = _session.Motor.RolarD20(bonus, $"Teste RAC ({atributo}) — {nomePerigo}");

        bool passou = rolagem.Passou(cd);
        _session.DesvantagemAmbientalAtiva = !passou;
        AudioDirector3D.Instance?.SetHallucinationOrSubmergedFilter(_session.DesvantagemAmbientalAtiva || _cenaMapaIndexAtual == 3);

        if (passou)
        {
            _hud?.AdicionarLog($"🧠 Passou no teste de RAC ({rolagem.Total} vs CD {cd})! Mente firme na névoa.");
        }
        else
        {
            _hud?.AdicionarLog($"🌀 ALUCINAÇÃO! Falhou no teste de RAC ({rolagem.Total} vs CD {cd}) — Desvantagem no combate!");
        }

        AtualizarBadgeStatusHeroi();
        AudioDirector3D.Instance?.SetHallucinationOrSubmergedFilter(_session.DesvantagemAmbientalAtiva);
        return passou;
    }

    private void AtualizarBadgeStatusHeroi()
    {
        if (_session == null) return;
        _hud?.AtualizarParty(_session.Party, _session.HeroiLocal);
        _hero?.AtualizarBadgeStatus(ObterResumoStatusHeroi(_session));
    }

    public static string ObterResumoStatusHeroi(NetworkSessionState session)
    {
        var tags = new List<string>();
        if (session.DesvantagemAmbientalAtiva) tags.Add("🌀 ALUCINAÇÃO");

        foreach (var cond in session.HeroiLocal.Condicoes)
        {
            if (cond == CondicaoStatus.Normal) continue;
            string rotulo = cond switch
            {
                CondicaoStatus.Sangrando => "🩸 SANGRAMENTO",
                CondicaoStatus.Envenenado => "☠ ENVENENADO",
                CondicaoStatus.Imobilizado => "🧱 LENTIDÃO DE ARGILA",
                CondicaoStatus.Atordoado => "⚡ ATORDOADO",
                CondicaoStatus.Assustado => "👁 ASSUSTADO",
                CondicaoStatus.Exausto => "💤 EXAUSTO",
                _ => cond.ToString().ToUpperInvariant()
            };
            tags.Add(rotulo);
        }

        return string.Join(" | ", tags);
    }

    private void PopularNpcsDoEstagio(Estagio estagio, bool ehSafeHub)
    {
        if (_npcsContainer == null) return;

        foreach (Node child in _npcsContainer.GetChildren())
            child.QueueFree();

        var listaNpcs = new List<Npc>(estagio.Npcs);
        if (listaNpcs.Count == 0 && ehSafeHub)
        {
            listaNpcs.Add(new Npc
            {
                Nome = "Guia do Ponto Seguro",
                Descricao = "Sobrevivente recifense mantendo a fogueira acesa contra o Mangue Invertido.",
                Dialogo = "Descansem aqui! Tenho poções, ervas e compro qualquer sucata que tirarem dos monstros."
            });
        }

        Vector3[] posicoes =
        {
            new(-5.4f, 0.16f, -4.4f),
            new(-3.2f, 0.16f, -4.4f),
            new(-1.0f, 0.16f, -4.4f),
            new(1.2f, 0.16f, -4.4f)
        };

        for (int i = 0; i < listaNpcs.Count && i < posicoes.Length; i++)
        {
            var npcDados = listaNpcs[i];
            NpcInteractable3D npcNode = _npcPrefab != null
                ? _npcPrefab.Instantiate<NpcInteractable3D>()
                : new NpcInteractable3D();

            _npcsContainer.AddChild(npcNode);
            npcNode.Position = posicoes[i];
            npcNode.VincularNpc(npcDados, ehSafeHub || estagio.Inimigos.Count == 0);
            npcNode.InteracaoSolicitada += OnNpcInteragido;
        }
    }

    private void OnNpcInteragido(NpcInteractable3D npcNode)
    {
        if (_npcUi == null || _npcUi.EstaAberto) return;
        if (_combatManager != null && _combatManager.EmCombate) return;
        if (npcNode.NpcDados == null) return;

        if (_hero != null)
        {
            _hero.MovimentoBloqueado = true;
            _hero.Velocity = Vector3.Zero;
        }

        bool permiteDescanso = _tipoAtual == TipoEstagioCampanha.SafeHub || (_combatManager?.EncontroConcluido ?? false);
        _npcUi.Abrir(npcNode.NpcDados, npcNode.ResPathAtual, permiteDescanso);
    }

    private void OnModalFechado()
    {
        if (_hero != null && !(_combatManager?.EmCombate ?? false))
        {
            _hero.MovimentoBloqueado = false;
        }
    }

    private void OnNpcUiLog(string msg) => _hud?.AdicionarLog(msg);

    private void OnNpcUiPartyAtualizada()
    {
        AtualizarBadgeStatusHeroi();
    }

    private void OnEncontroFinalizado(bool vitoria)
    {
        if (!vitoria) return;

        if (_session != null)
        {
            _session.DesvantagemAmbientalAtiva = false;
        }

        if (_cenaMapaIndexAtual != 3)
        {
            AudioDirector3D.Instance?.SetHallucinationOrSubmergedFilter(false);
        }

        AtualizarBadgeStatusHeroi();
        ExibirOpcoesProgressao();
    }

    private void ExibirOpcoesProgressao()
    {
        if (_session == null || _hud == null) return;

        var campanha = _session.CampanhaAtual;
        var mapa = campanha.MapaAtual;
        bool ehHost = _session.EhHostLocal();
        bool modoLabirinto = _tipoAtual == TipoEstagioCampanha.LabirintoExploracao;

        string titulo = campanha.CampanhaConcluida
            ? "CAMPANHA CONCLUÍDA! • Recife salvo do Mangue Invertido!"
            : modoLabirinto
                ? $"BIFURCAÇÃO ({mapa?.EstagioAtual?.Nome})"
                : $"ÁREA CONCLUÍDA • {mapa?.Nome}";

        _hud.MostrarPainelAvanco(titulo, ehHost, modoLabirinto, campanha.CampanhaConcluida);
    }

    private void OnAvancarEstagioSolicitado()
    {
        if (_session == null || !_session.EhHostLocal()) return;

        var campanha = _session.CampanhaAtual;
        var mapa = campanha.MapaAtual;
        if (mapa == null) return;

        int mapaAntes = campanha.MapaAtualIndex;

        if (!mapa.MapaConcluido)
        {
            mapa.AvancarEstagio();
        }
        else if (!campanha.CampanhaConcluida)
        {
            campanha.AvancarMapa();
        }
        else
        {
            GetTree().ChangeSceneToFile("res://Scenes/UI/MainMenuLobby.tscn");
            return;
        }

        int novoMapaIdx = campanha.MapaAtualIndex;
        int novoEstagioIdx = campanha.MapaAtual?.EstagioAtualIndex ?? 0;

        if (_signalR != null && _signalR.Conectado)
        {
            _ = _signalR.EnviarAvancarEstagioAsync(novoMapaIdx, novoEstagioIdx);
        }

        string targetScene = ResolveScenePath(novoMapaIdx, novoEstagioIdx);
        string currentScene = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
        if (novoMapaIdx != mapaAntes || !currentScene.Equals(targetScene, StringComparison.OrdinalIgnoreCase))
        {
            _exibirCutsceneAoCarregarProximaCena = true;
            GetTree().ChangeSceneToFile(targetScene);
        }
        else
        {
            _ = CarregarEstagioAtualAsync(exibirCutsceneDeEntrada: true);
        }
    }

    private void OnViagemMapaMundiSolicitada(int mapaIdx, int estagioIdx)
    {
        if (_session == null || !_session.EhHostLocal()) return;

        var campanha = _session.CampanhaAtual;
        int clampedMapa = Math.Clamp(mapaIdx, 0, Math.Min(campanha.Mapas.Count, MapScenePaths.Length) - 1);
        campanha.MapaAtualIndex = clampedMapa;

        var mapaAlvo = campanha.MapaAtual;
        if (mapaAlvo != null)
        {
            mapaAlvo.EstagioAtualIndex = Math.Clamp(estagioIdx, 0, Math.Max(0, mapaAlvo.Estagios.Count - 1));
        }

        if (_signalR != null && _signalR.Conectado)
        {
            _ = _signalR.EnviarAvancarEstagioAsync(clampedMapa, mapaAlvo?.EstagioAtualIndex ?? 0);
        }

        string targetScene = ResolveScenePath(clampedMapa, mapaAlvo?.EstagioAtualIndex ?? 0);
        string currentScene = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
        if (clampedMapa != _cenaMapaIndexAtual || _mapController == null || !currentScene.Equals(targetScene, StringComparison.OrdinalIgnoreCase))
        {
            _exibirCutsceneAoCarregarProximaCena = true;
            GetTree().ChangeSceneToFile(targetScene);
        }
        else
        {
            _ = CarregarEstagioAtualAsync(exibirCutsceneDeEntrada: true);
        }
    }

    private void OnEscolhaRotaSolicitada(string direcao)
    {
        if (_session == null || !_session.EhHostLocal()) return;

        _hud?.AdicionarLog($"🧭 O Host escolheu seguir pela rota: {direcao}!");
        if (_signalR != null && _signalR.Conectado)
        {
            _ = _signalR.EnviarEscolhaRotaAsync(direcao);
        }

        OnAvancarEstagioSolicitado();
    }

    private void OnVoltarLobbySolicitado()
    {
        GetTree().ChangeSceneToFile("res://Scenes/UI/MainMenuLobby.tscn");
    }

    private void OnCutscenePuladaLocal()
    {
        if (_signalR != null && _signalR.Conectado && _signalR.IsHost())
        {
            _ = _signalR.EnviarPularCutsceneAsync();
        }
    }

    private void OnCutscenePuladaRemotamente()
    {
        StageTransitionUI.Instance?.ForceCloseRemote();
        _hud?.ForcarFecharCutsceneRemota();
    }

    private void OnEstagioSincronizadoRemotamente(int mapaIdx, int estagioIdx)
    {
        if (_session == null) return;

        var campanha = _session.CampanhaAtual;
        int clampedMapa = Math.Clamp(mapaIdx, 0, Math.Min(campanha.Mapas.Count, MapScenePaths.Length) - 1);
        campanha.MapaAtualIndex = clampedMapa;
        if (campanha.MapaAtual != null)
        {
            campanha.MapaAtual.EstagioAtualIndex = Math.Clamp(estagioIdx, 0, Math.Max(0, campanha.MapaAtual.Estagios.Count - 1));
        }

        string targetScene = ResolveScenePath(clampedMapa, campanha.MapaAtual?.EstagioAtualIndex ?? 0);
        string currentScene = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
        if (clampedMapa != _cenaMapaIndexAtual || _mapController == null || !currentScene.Equals(targetScene, StringComparison.OrdinalIgnoreCase))
        {
            _exibirCutsceneAoCarregarProximaCena = true;
            GetTree().ChangeSceneToFile(targetScene);
        }
        else
        {
            _ = CarregarEstagioAtualAsync(exibirCutsceneDeEntrada: true);
        }
    }

    private void OnRotaEscolhidaRemotamente(string direcao)
    {
        _hud?.AdicionarLog($"🧭 O Host conduziu o grupo pela rota {direcao}!");
    }

    private static bool RequerTesteAmbiental(Estagio estagio)
    {
        return estagio.Nome.Contains("Névoa", StringComparison.OrdinalIgnoreCase)
            || estagio.Nome.Contains("Labirinto", StringComparison.OrdinalIgnoreCase)
            || estagio.Descricao.Contains("alucinóg", StringComparison.OrdinalIgnoreCase);
    }

    public static string ResolverCaminhoCutsceneOgv(string? videoPath)
        => AssetResolver3D.ResolveCutsceneVideoPath(videoPath);
}

using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Network;

namespace HellcifeBit.Client3D.UI;

/// <summary>
/// Overlay 32-bit do Mapa Mundi de Recife (1. Ipsep -> 2. Ibura -> 3. Lagoa do Araçá ->
/// 4. Afogados -> 5. Cais Estelita -> 6. Museu do Nordeste).
/// Mostra o progresso da campanha e permite ao Host/Solo viajar rapidamente entre mapas e estágios
/// (incluindo Safe Hubs e Boss Fights) pressionando [M].
/// </summary>
public partial class RecifeWorldMapUI : CanvasLayer
{
    public event Action<int, int>? ViagemSolicitada;
    public event Action? Fechado;

    private Control _root = null!;
    private VBoxContainer _mapsList = null!;
    private VBoxContainer _stagesList = null!;
    private Label _mapHeaderLabel = null!;
    private Label _mapDescLabel = null!;
    private Button _btnFechar = null!;

    private int _mapaInspecionadoIndex;

    public bool EstaAberto => _root != null && _root.Visible;

    public override void _Ready()
    {
        _root = GetNode<Control>("RootControl");
        _mapsList = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/Body/MapsScroll/MapsList");
        _stagesList = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/Body/RightCol/StagesScroll/StagesList");
        _mapHeaderLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/Body/RightCol/MapHeaderLabel");
        _mapDescLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/Body/RightCol/MapDescLabel");
        _btnFechar = GetNode<Button>("RootControl/MainPanel/Margin/VBox/Header/BtnFechar");

        AplicarEstiloNeon();
        _btnFechar.Pressed += Fechar;
        _root.Visible = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.Keycode == Key.Escape && EstaAberto)
            {
                Fechar();
                GetViewport().SetInputAsHandled();
            }
        }
    }

    public void Abrir()
    {
        var session = NetworkSessionState.Instance;
        if (session == null) return;

        _mapaInspecionadoIndex = session.CampanhaAtual.MapaAtualIndex;
        PopularMapas();
        PopularEstagios(_mapaInspecionadoIndex);
        _root.Visible = true;
    }

    public void Fechar()
    {
        if (!EstaAberto) return;
        _root.Visible = false;
        Fechado?.Invoke();
    }

    private void PopularMapas()
    {
        foreach (Node c in _mapsList.GetChildren()) c.QueueFree();

        var session = NetworkSessionState.Instance;
        if (session == null) return;

        var campanha = session.CampanhaAtual;
        for (int i = 0; i < campanha.Mapas.Count; i++)
        {
            var mapa = campanha.Mapas[i];
            bool atual = i == campanha.MapaAtualIndex;
            string prefixo = atual ? "★ " : $"{i + 1}. ";
            string nomeCurto = mapa.Nome.Contains(':') ? mapa.Nome[(mapa.Nome.IndexOf(':') + 1)..].Trim() : mapa.Nome;

            var btn = new Button
            {
                Text = $"{prefixo}{nomeCurto}",
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(0, 24)
            };
            btn.AddThemeFontSizeOverride("font_size", 8);
            if (atual) btn.Modulate = new Color(0.25f, 1.0f, 0.88f);

            int idxLocal = i;
            btn.Pressed += () =>
            {
                _mapaInspecionadoIndex = idxLocal;
                PopularEstagios(idxLocal);
            };
            _mapsList.AddChild(btn);
        }
    }

    private void PopularEstagios(int mapaIndex)
    {
        foreach (Node c in _stagesList.GetChildren()) c.QueueFree();

        var session = NetworkSessionState.Instance;
        if (session == null) return;

        var campanha = session.CampanhaAtual;
        if (mapaIndex < 0 || mapaIndex >= campanha.Mapas.Count) return;

        var mapa = campanha.Mapas[mapaIndex];
        bool ehHost = session.EhHostLocal();
        _mapHeaderLabel.Text = mapa.Nome.ToUpperInvariant();
        _mapDescLabel.Text = ehHost
            ? $"{mapa.Descricao}\n[Host/Solo: Clique em qualquer área para viajar]"
            : $"{mapa.Descricao}\n[Apenas o Host pode alterar a rota da party]";

        for (int s = 0; s < mapa.Estagios.Count; s++)
        {
            var est = mapa.Estagios[s];
            var tipo = CampaignStageDirector.ClassificarEstagio(est);
            bool atual = mapaIndex == campanha.MapaAtualIndex && s == mapa.EstagioAtualIndex;

            string tag = tipo == TipoEstagioCampanha.SafeHub ? "[SAFE HUB]"
                       : tipo == TipoEstagioCampanha.LabirintoExploracao ? "[LABIRINTO]"
                       : s == mapa.Estagios.Count - 1 ? "[BOSS]"
                       : $"[{est.Inimigos.Count} MOB]";

            var btn = new Button
            {
                Text = $"{(atual ? "▶ " : "")}{est.Nome} {tag}",
                Alignment = HorizontalAlignment.Left,
                Disabled = !ehHost,
                CustomMinimumSize = new Vector2(0, 22)
            };
            btn.AddThemeFontSizeOverride("font_size", 8);

            if (tipo == TipoEstagioCampanha.SafeHub)
                btn.Modulate = new Color(0.45f, 1.0f, 0.65f);
            else if (s == mapa.Estagios.Count - 1)
                btn.Modulate = new Color(1.0f, 0.45f, 0.55f);

            int estLocal = s;
            btn.Pressed += () =>
            {
                Fechar();
                ViagemSolicitada?.Invoke(mapaIndex, estLocal);
            };
            _stagesList.AddChild(btn);
        }
    }

    private void AplicarEstiloNeon()
    {
        GetNode<PanelContainer>("RootControl/MainPanel").AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.045f, 0.03f, 0.11f, 0.96f),
            BorderColor = new Color(0.68f, 0.25f, 0.96f),
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 2,
            CornerRadiusTopRight = 2,
            CornerRadiusBottomLeft = 2,
            CornerRadiusBottomRight = 2
        });
    }
}

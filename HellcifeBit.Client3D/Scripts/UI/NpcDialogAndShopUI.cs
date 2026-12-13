using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Audio;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Network;

namespace HellcifeBit.Client3D.UI;

/// <summary>
/// Interface 32-bit de Diálogo com NPCs, Safe Hub (Descanso Longo via DescansoService)
/// e Mercador / Loja de Suprimentos e Venda de Loot usando os itens reais do HellcifeBit.Core.
/// </summary>
public partial class NpcDialogAndShopUI : CanvasLayer
{
    public event Action? Fechado;
    public event Action<string>? LogGerado;
    public event Action? PartyAtualizada;

    private Control _root = null!;
    private TextureRect _portrait = null!;
    private Label _npcNameLabel = null!;
    private Label _npcDescLabel = null!;
    private Label _walletLabel = null!;

    private Button _btnTabDialogo = null!;
    private Button _btnTabLoja = null!;
    private Button _btnFechar = null!;

    private Control _dialogSection = null!;
    private Label _dialogTextLabel = null!;
    private VBoxContainer _dialogOptionsBox = null!;
    private Button _btnDescansoLongo = null!;

    private Control _shopSection = null!;
    private VBoxContainer _buyList = null!;
    private VBoxContainer _sellList = null!;
    private Label _shopFeedbackLabel = null!;

    private Npc? _npcAtual;
    private bool _permiteDescanso;

    private static readonly (Func<ItemBase> Factory, string Tag)[] CatalogoMercador =
    {
        (ItemBase.CriarPocaoCura, "Restaura 2d4+2 HP"),
        (ItemBase.CriarPocaoCuraPequena, "Restaura 1d4+1 HP"),
        (ItemBase.CriarPocaoPurificacao, "Purifica veneno/alucinação"),
        (ItemBase.CriarBanhoDescarregoDonaMocinha, "Cura 30 HP + descarrego"),
        (ItemBase.CriarPocaoVidaGrande, "Restaura 4d4+4 HP")
    };

    public bool EstaAberto => _root != null && _root.Visible;

    public override void _Ready()
    {
        _root = GetNode<Control>("RootControl");
        _portrait = GetNode<TextureRect>("RootControl/MainPanel/Margin/VBox/Header/Portrait");
        _npcNameLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/Header/InfoVBox/NpcNameLabel");
        _npcDescLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/Header/InfoVBox/NpcDescLabel");
        _walletLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/Header/RightVBox/WalletLabel");
        _btnFechar = GetNode<Button>("RootControl/MainPanel/Margin/VBox/Header/RightVBox/BtnFechar");

        _btnTabDialogo = GetNode<Button>("RootControl/MainPanel/Margin/VBox/Tabs/BtnTabDialogo");
        _btnTabLoja = GetNode<Button>("RootControl/MainPanel/Margin/VBox/Tabs/BtnTabLoja");

        _dialogSection = GetNode<Control>("RootControl/MainPanel/Margin/VBox/DialogSection");
        _dialogTextLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/DialogSection/DialogText");
        _dialogOptionsBox = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/DialogSection/OptionsScroll/OptionsList");
        _btnDescansoLongo = GetNode<Button>("RootControl/MainPanel/Margin/VBox/DialogSection/BtnDescansoLongo");

        _shopSection = GetNode<Control>("RootControl/MainPanel/Margin/VBox/ShopSection");
        _buyList = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/ShopSection/Columns/BuyScroll/BuyList");
        _sellList = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/ShopSection/Columns/SellScroll/SellList");
        _shopFeedbackLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/ShopSection/ShopFeedbackLabel");

        AplicarEstiloNeon();

        _btnTabDialogo.Pressed += () => { RetroSfxPlayer.Play(SfxId.UiMove); AlternarAba(loja: false); };
        _btnTabLoja.Pressed += () => { RetroSfxPlayer.Play(SfxId.UiMove); AlternarAba(loja: true); };
        _btnFechar.Pressed += Fechar;
        _btnDescansoLongo.Pressed += ExecutarDescansoLongo;

        _root.Visible = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!EstaAberto) return;

        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
        {
            Fechar();
            GetViewport().SetInputAsHandled();
        }
    }

    public void Abrir(Npc npc, string spriteResPath, bool permiteDescansoLongo)
    {
        _npcAtual = npc;
        _permiteDescanso = permiteDescansoLongo;

        _portrait.Texture = PixelArtTextureFactory.LoadTexture(spriteResPath);
        _npcNameLabel.Text = npc.Nome;
        _npcDescLabel.Text = npc.Descricao;
        _dialogTextLabel.Text = $"\"{npc.Dialogo}\"";

        _btnDescansoLongo.Visible = permiteDescansoLongo;
        AtualizarCarteira();
        PopularOpcoesDialogo(npc);
        AlternarAba(loja: false);

        _root.Visible = true;
        RetroSfxPlayer.Play(SfxId.UiConfirm);
    }

    public void Fechar()
    {
        if (!EstaAberto) return;
        _root.Visible = false;
        RetroSfxPlayer.Play(SfxId.UiCancel);
        Fechado?.Invoke();
    }

    private void AlternarAba(bool loja)
    {
        _dialogSection.Visible = !loja;
        _shopSection.Visible = loja;
        _btnTabDialogo.Disabled = !loja;
        _btnTabLoja.Disabled = loja;

        if (loja)
        {
            PopularLoja();
        }
    }

    private void PopularOpcoesDialogo(Npc npc)
    {
        foreach (Node c in _dialogOptionsBox.GetChildren())
            c.QueueFree();

        foreach (var opcao in npc.ObterOpcoes())
        {
            var btn = new Button
            {
                Text = opcao.FoiUsada ? $"✓ {opcao.Texto}" : $"▸ {opcao.Texto}",
                Alignment = HorizontalAlignment.Left,
                Disabled = opcao.FoiUsada && opcao.TipoRecompensa != TipoRecompensaDialogo.Nenhuma
            };
            btn.AddThemeFontSizeOverride("font_size", 8);

            var opLocal = opcao;
            btn.Pressed += () => SelecionarOpcaoDialogo(opLocal);
            _dialogOptionsBox.AddChild(btn);
        }
    }

    private void SelecionarOpcaoDialogo(OpcaoDialogo opcao)
    {
        RetroSfxPlayer.Play(SfxId.UiConfirm);
        var session = NetworkSessionState.Instance;
        string texto = $"\"{opcao.RespostaNpc}\"";

        if (!opcao.FoiUsada && session != null && opcao.TipoRecompensa != TipoRecompensaDialogo.Nenhuma)
        {
            opcao.FoiUsada = true;
            switch (opcao.TipoRecompensa)
            {
                case TipoRecompensaDialogo.CuraHP:
                    foreach (var p in session.Party) p.Curar(opcao.ValorRecompensa);
                    break;
                case TipoRecompensaDialogo.XP:
                    foreach (var p in session.Party) p.GanharXP(opcao.ValorRecompensa);
                    break;
                case TipoRecompensaDialogo.Ouro:
                    session.MoedasPrata += Math.Max(10, opcao.ValorRecompensa);
                    break;
            }

            if (!string.IsNullOrWhiteSpace(opcao.RecompensaTexto))
            {
                texto += $"\n★ {opcao.RecompensaTexto}";
                LogGerado?.Invoke($"💬 {_npcAtual?.Nome}: {opcao.RecompensaTexto}");
            }

            AtualizarCarteira();
            PartyAtualizada?.Invoke();
        }

        _dialogTextLabel.Text = texto;
        if (_npcAtual != null)
        {
            PopularOpcoesDialogo(_npcAtual);
        }
    }

    private void ExecutarDescansoLongo()
    {
        var session = NetworkSessionState.Instance;
        if (session == null || !_permiteDescanso) return;

        foreach (var p in session.Party)
        {
            session.Descanso.DescansoLongo(p);
        }

        session.DesvantagemAmbientalAtiva = false;
        AudioDirector3D.Instance?.SetHallucinationOrSubmergedFilter(false);
        RetroSfxPlayer.Play(SfxId.HealChime);
        _dialogTextLabel.Text = "🌅 Descanso Longo concluído! Todo o HP, Slots de Magia e condições negativas da party foram restaurados.";
        LogGerado?.Invoke("⛺ Descanso Longo realizado no Ponto Seguro (HP e Magias 100%).");
        PartyAtualizada?.Invoke();
    }

    private void PopularLoja()
    {
        foreach (Node c in _buyList.GetChildren()) c.QueueFree();
        foreach (Node c in _sellList.GetChildren()) c.QueueFree();

        var session = NetworkSessionState.Instance;
        if (session == null) return;

        AtualizarCarteira();
        _shopFeedbackLabel.Text = "Compre suprimentos ou venda espólios dropados pelos monstros.";

        // Coluna de Compra
        foreach (var (factory, _) in CatalogoMercador)
        {
            var template = factory();
            int preco = Math.Max(15, template.Preco);
            var btn = new Button
            {
                Text = $"{template.Nome} ({preco}p)",
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(0, 22)
            };
            btn.AddThemeFontSizeOverride("font_size", 8);

            var icon = PixelArtTextureFactory.LoadItemIcon(template);
            if (icon != null) btn.Icon = icon;

            var factoryLocal = factory;
            btn.Pressed += () =>
            {
                if (session.MoedasPrata < preco)
                {
                    RetroSfxPlayer.Play(SfxId.UiCancel);
                    _shopFeedbackLabel.Text = $"Pratas insuficientes! Precisa de {preco}p.";
                    return;
                }

                RetroSfxPlayer.Play(SfxId.UiConfirm);
                session.MoedasPrata -= preco;
                session.HeroiLocal.AdicionarItem(factoryLocal(), 1);
                _shopFeedbackLabel.Text = $"✓ Comprou {template.Nome} por {preco}p!";
                LogGerado?.Invoke($"🛒 Comprou {template.Nome} (-{preco}p).");
                PartyAtualizada?.Invoke();
                PopularLoja();
            };

            _buyList.AddChild(btn);
        }

        // Coluna de Venda (Loot / itens não equipados)
        var vendaveis = session.HeroiLocal.Inventario
            .Where(i => !i.Equipado)
            .ToList();

        if (vendaveis.Count == 0)
        {
            var vazio = new Label { Text = "Sem espólios livres para vender." };
            vazio.AddThemeFontSizeOverride("font_size", 8);
            _sellList.AddChild(vazio);
            return;
        }

        foreach (var item in vendaveis)
        {
            int valorVenda = Math.Max(5, item.Base.Preco / 2);
            var btn = new Button
            {
                Text = $"Vender {item.NomeExibicao} (x{item.Quantidade}) +{valorVenda}p",
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(0, 22)
            };
            btn.AddThemeFontSizeOverride("font_size", 8);

            var itemLocal = item;
            btn.Pressed += () =>
            {
                RetroSfxPlayer.Play(SfxId.UiConfirm);
                session.MoedasPrata += valorVenda;
                itemLocal.Quantidade--;
                if (itemLocal.Quantidade <= 0)
                {
                    session.HeroiLocal.RemoverItem(itemLocal.Id);
                }
                _shopFeedbackLabel.Text = $"💰 Vendeu {itemLocal.NomeExibicao} por +{valorVenda}p!";
                LogGerado?.Invoke($"💰 Vendeu {itemLocal.NomeExibicao} (+{valorVenda}p).");
                PartyAtualizada?.Invoke();
                PopularLoja();
            };

            _sellList.AddChild(btn);
        }
    }

    private void AtualizarCarteira()
    {
        int pratas = NetworkSessionState.Instance?.MoedasPrata ?? 0;
        _walletLabel.Text = $"PRATAS: {pratas}p";
    }

    private void AplicarEstiloNeon()
    {
        var panel = GetNode<PanelContainer>("RootControl/MainPanel");
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.03f, 0.12f, 0.96f),
            BorderColor = new Color(0.18f, 0.90f, 0.95f),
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

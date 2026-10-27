using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Services; // EfeitosCondicao (mesmo assembly — sem referência circular)

namespace DungeonVTT.Core.Models;

/// <summary>
/// Ficha completa de um personagem jogador (PC).
/// Implementa INotifyPropertyChanged para o binding com WPF funcionar
/// automaticamente: quando Forca muda, ModForca é recalculado na tela.
/// </summary>
public class Personagem : INotifyPropertyChanged, ICriatura, ITemAtributos, ITemInventario
{
    // ── Identidade ────────────────────────────────────────────────────────────

    public Guid Id { get; init; } = Guid.NewGuid();

    private string _nome = "Sem Nome";
    public string Nome
    {
        get => _nome;
        set => SetField(ref _nome, value);
    }

    public ClassePersonagem Classe { get; set; }
    public Raca Raca { get; set; }
    public Alinhamento Alinhamento { get; set; }

    private int _nivel = 1;
    public int Nivel
    {
        get => _nivel;
        set
        {
            SetField(ref _nivel, Math.Clamp(value, 1, 20));
            OnPropertyChanged(nameof(BonusProficiencia));
            OnPropertyChanged(nameof(VidaMaxima));
        }
    }

    private int _xp;
    public int XP
    {
        get => _xp;
        set => SetField(ref _xp, value);
    }

    /// <summary>
    /// Adiciona XP e processa Level Up. Retorna quantos níveis foram ganhos.
    /// </summary>
    public int GanharXP(int quantidade)
    {
        int niveisGanhos = 0;
        XP += quantidade;

        while (Nivel < 20 && XP >= XPParaProximoNivel(Nivel))
        {
            int hpAntigo = VidaMaxima;
            Nivel++;
            niveisGanhos++;
            int hpGanho = VidaMaxima - hpAntigo;

            VidaAtual += hpGanho; // Adiciona o HP extra ganhado

            // Restaura slots de magia ao subir de nível
            if (Classe == ClassePersonagem.Mago       ||
                Classe == ClassePersonagem.Feiticeiro  ||
                Classe == ClassePersonagem.Clerigo     ||
                Classe == ClassePersonagem.Druida      ||
                Classe == ClassePersonagem.Bardo       ||
                Classe == ClassePersonagem.Necromante)
            {
                // Usa a tabela oficial de slots por nível
                var slotsNivel = Calcular.SlotsDeConjurador(Nivel);
                SlotsDeMagia.Clear();
                for (int circulo = 0; circulo < slotsNivel.Length; circulo++)
                    if (slotsNivel[circulo] > 0)
                        SlotsDeMagia[circulo + 1] = slotsNivel[circulo];
            }
            else if (Classe == ClassePersonagem.Paladino || Classe == ClassePersonagem.Ranger)
            {
                // Conjuradores parciais: ganham slots a partir do nível 2 (Paladino) / nível 2 (Ranger)
                if (Nivel >= 2)
                {
                    var slotsParc = Calcular.SlotsDeConjurador(Nivel / 2);
                    SlotsDeMagia.Clear();
                    for (int circulo = 0; circulo < slotsParc.Length; circulo++)
                        if (slotsParc[circulo] > 0)
                            SlotsDeMagia[circulo + 1] = slotsParc[circulo];
                }
            }
        }

        return niveisGanhos;
    }

    /// <summary>
    /// XP necessário para avançar do nível atual para o próximo.
    /// Valores ~40% menores que o PHB para leveling mais rápido em Hellcife.
    /// </summary>
    private static int XPParaProximoNivel(int nivelAtual) => nivelAtual switch
    {
        1  => 180,      // PHB: 300
        2  => 540,      // PHB: 900
        3  => 1620,     // PHB: 2700
        4  => 3900,     // PHB: 6500
        5  => 8400,     // PHB: 14000
        6  => 13800,    // PHB: 23000
        7  => 20400,    // PHB: 34000
        8  => 28800,    // PHB: 48000
        9  => 38400,    // PHB: 64000
        10 => 51000,    // PHB: 85000
        11 => 60000,    // PHB: 100000
        12 => 72000,    // PHB: 120000
        13 => 84000,    // PHB: 140000
        14 => 99000,    // PHB: 165000
        15 => 117000,   // PHB: 195000
        16 => 135000,   // PHB: 225000
        17 => 159000,   // PHB: 265000
        18 => 183000,   // PHB: 305000
        19 => 213000,   // PHB: 355000
        _  => int.MaxValue
    };

    // ── Os 6 Atributos Base ───────────────────────────────────────────────────
    // Cada setter notifica também o modificador calculado.

    private int _forca = 10;
    public int Forca
    {
        get => _forca;
        set
        {
            SetField(ref _forca, Math.Clamp(value, 1, 30));
            OnPropertyChanged(nameof(ModForca));
            OnPropertyChanged(nameof(SalvaguardaForca));
            OnPropertyChanged(nameof(CapacidadeCarga));
            OnPropertyChanged(nameof(EstaEncumbered));
            RecalcularCA();
        }
    }

    private int _destreza = 10;
    public int Destreza
    {
        get => _destreza;
        set
        {
            SetField(ref _destreza, Math.Clamp(value, 1, 30));
            OnPropertyChanged(nameof(ModDestreza));
            OnPropertyChanged(nameof(SalvaguardaDestreza));
            OnPropertyChanged(nameof(Iniciativa));
            RecalcularCA();
        }
    }

    private int _constituicao = 10;
    public int Constituicao
    {
        get => _constituicao;
        set
        {
            SetField(ref _constituicao, Math.Clamp(value, 1, 30));
            OnPropertyChanged(nameof(ModConstituicao));
            OnPropertyChanged(nameof(SalvaguardaConstituicao));
            OnPropertyChanged(nameof(VidaMaxima));
            RecalcularVidaMaxima();
        }
    }

    private int _inteligencia = 10;
    public int Inteligencia
    {
        get => _inteligencia;
        set
        {
            SetField(ref _inteligencia, Math.Clamp(value, 1, 30));
            OnPropertyChanged(nameof(ModInteligencia));
            OnPropertyChanged(nameof(SalvaguardaInteligencia));
        }
    }

    private int _sabedoria = 10;
    public int Sabedoria
    {
        get => _sabedoria;
        set
        {
            SetField(ref _sabedoria, Math.Clamp(value, 1, 30));
            OnPropertyChanged(nameof(ModSabedoria));
            OnPropertyChanged(nameof(SalvaguardaSabedoria));
            OnPropertyChanged(nameof(PercepcaoPassiva));
        }
    }

    private int _carisma = 10;
    public int Carisma
    {
        get => _carisma;
        set
        {
            SetField(ref _carisma, Math.Clamp(value, 1, 30));
            OnPropertyChanged(nameof(ModCarisma));
            OnPropertyChanged(nameof(SalvaguardaCarisma));
        }
    }

    // ── Modificadores Calculados (propriedades somente leitura) ───────────────

    public int ModForca         => Calcular.Modificador(Forca);
    public int ModDestreza      => Calcular.Modificador(Destreza);
    public int ModConstituicao  => Calcular.Modificador(Constituicao);
    public int ModInteligencia  => Calcular.Modificador(Inteligencia);
    public int ModSabedoria     => Calcular.Modificador(Sabedoria);
    public int ModCarisma       => Calcular.Modificador(Carisma);

    public int GetModificador(Atributo atributo) => atributo switch
    {
        Atributo.Forca         => ModForca,
        Atributo.Destreza      => ModDestreza,
        Atributo.Constituicao  => ModConstituicao,
        Atributo.Inteligencia  => ModInteligencia,
        Atributo.Sabedoria     => ModSabedoria,
        Atributo.Carisma       => ModCarisma,
        _ => 0
    };

    // ── Proficiências ─────────────────────────────────────────────────────────

    /// <summary>Bônus de proficiência escala com o nível (D&D 5e p.15).</summary>
    public int BonusProficiencia => Calcular.BonusProficiencia(Nivel);

    /// <summary>Perícias em que o personagem tem proficiência.</summary>
    public HashSet<TipoPericia> Proficiencias { get; set; } = new();

    /// <summary>Perícias com expertise (dobra o bônus de proficiência).</summary>
    public HashSet<TipoPericia> Expertises { get; set; } = new();

    /// <summary>Atributos com proficiência em salvaguarda.</summary>
    public HashSet<Atributo> ProficienciasSalvaguarda { get; set; } = new();

    public int GetPericia(TipoPericia pericia)
    {
        var atributo = Calcular.AtributoDePericia(pericia);
        var mod = GetModificador(atributo);

        if (Expertises.Contains(pericia))
            return mod + BonusProficiencia * 2;
        if (Proficiencias.Contains(pericia))
            return mod + BonusProficiencia;

        return mod;
    }

    public int GetSalvaguarda(Atributo atributo)
    {
        var mod = GetModificador(atributo);
        return ProficienciasSalvaguarda.Contains(atributo)
            ? mod + BonusProficiencia
            : mod;
    }

    // Atalhos para salvaguardas individuais (úteis no binding WPF)
    public int SalvaguardaForca        => GetSalvaguarda(Atributo.Forca);
    public int SalvaguardaDestreza     => GetSalvaguarda(Atributo.Destreza);
    public int SalvaguardaConstituicao => GetSalvaguarda(Atributo.Constituicao);
    public int SalvaguardaInteligencia => GetSalvaguarda(Atributo.Inteligencia);
    public int SalvaguardaSabedoria    => GetSalvaguarda(Atributo.Sabedoria);
    public int SalvaguardaCarisma      => GetSalvaguarda(Atributo.Carisma);

    // ── Vida ──────────────────────────────────────────────────────────────────

    private int _dadoDeVida = 10; // d10 para Guerreiro
    public int DadoDeVida
    {
        get => _dadoDeVida;
        set
        {
            SetField(ref _dadoDeVida, value);
            RecalcularVidaMaxima();
        }
    }

    private int _vidaMaximaBonus;
    /// <summary>HP extra de itens mágicos ou dons raciais.</summary>
    public int VidaMaximaBonus
    {
        get => _vidaMaximaBonus;
        set
        {
            SetField(ref _vidaMaximaBonus, value);
            OnPropertyChanged(nameof(VidaMaxima));
        }
    }

    /// <summary>
    /// HP máximo = (DadoDeVida + ModCon) no nível 1,
    /// depois +( médio(dado) + ModCon ) por nível.
    /// </summary>
    public int VidaMaxima =>
        (DadoDeVida + ModConstituicao)                          // nível 1
        + ((Nivel - 1) * (DadoDeVida / 2 + 1 + ModConstituicao)) // níveis 2+
        + VidaMaximaBonus;

    private int _vidaAtual;
    public int VidaAtual
    {
        get => _vidaAtual;
        set
        {
            SetField(ref _vidaAtual, Math.Clamp(value, -VidaMaxima, VidaMaxima));
            OnPropertyChanged(nameof(EstaVivo));
            OnPropertyChanged(nameof(PercentualVida));
        }
    }

    private int _vidaTemporaria;
    public int VidaTemporaria
    {
        get => _vidaTemporaria;
        set => SetField(ref _vidaTemporaria, Math.Max(0, value));
    }

    // ── Estado de Morte (D&D 5e PHB p.197) ──────────────────────────────────────

    private bool _estaMorto;
    /// <summary>Morte permanente: 3 falhas de morte ou dano massivo instantâneo.</summary>
    public bool EstaMorto
    {
        get => _estaMorto;
        private set
        {
            SetField(ref _estaMorto, value);
            OnPropertyChanged(nameof(EstaVivo));
            OnPropertyChanged(nameof(EstaMorrendo));
        }
    }

    private bool _estabilizado;
    /// <summary>Atingiu 3 sucessos de morte: não rola mais testes, mas continua inconsciente.</summary>
    public bool Estabilizado
    {
        get => _estabilizado;
        set
        {
            SetField(ref _estabilizado, value);
            OnPropertyChanged(nameof(EstaMorrendo));
        }
    }

    private int _sucessosMorte;
    public int SucessosMorte
    {
        get => _sucessosMorte;
        set => SetField(ref _sucessosMorte, Math.Clamp(value, 0, 3));
    }

    private int _falhasMorte;
    public int FalhasMorte
    {
        get => _falhasMorte;
        set => SetField(ref _falhasMorte, Math.Clamp(value, 0, 3));
    }

    /// <summary>Vivo enquanto não morreu definitivamente (pode estar a 0 HP agonizando).</summary>
    public bool EstaVivo => !EstaMorto;

    /// <summary>Está a 0 HP, rolando testes de morte a cada turno.</summary>
    public bool EstaMorrendo => VidaAtual <= 0 && !EstaMorto && !Estabilizado;

    public double PercentualVida => VidaMaxima > 0 ? Math.Max(0, (double)VidaAtual / VidaMaxima) : 0;

    /// <summary>
    /// Registra um sucesso no teste de morte.
    /// 3 sucessos = personagem se estabiliza.
    /// </summary>
    public void RegistrarSucessoMorte()
    {
        if (!EstaMorrendo) return;
        SucessosMorte++;
        if (SucessosMorte >= 3)
        {
            Estabilizado = true;
            SucessosMorte = 0;
            FalhasMorte = 0;
        }
    }

    /// <summary>
    /// Registra uma falha no teste de morte.
    /// Natural 1 = 2 falhas. 3 falhas = morte.
    /// </summary>
    public void RegistrarFalhaMorte(bool critico = false)
    {
        if (!EstaMorrendo) return;
        FalhasMorte = Math.Min(3, FalhasMorte + (critico ? 2 : 1));
        if (FalhasMorte >= 3)
            EstaMorto = true;
    }

    private void ResetarTestesDeMorte()
    {
        SucessosMorte = 0;
        FalhasMorte   = 0;
        Estabilizado  = false;
    }

    // ── Classe de Armadura ────────────────────────────────────────────────────

    private int _caBase = 10;
    /// <summary>CA base (10 sem armadura, ou valor da armadura equipada).</summary>
    public int CABase
    {
        get => _caBase;
        set
        {
            SetField(ref _caBase, value);
            RecalcularCA();
        }
    }

    private bool _usaEscudo;
    public bool UsaEscudo
    {
        get => _usaEscudo;
        set
        {
            SetField(ref _usaEscudo, value);
            RecalcularCA();
        }
    }

    private int _classeArmadura;
    public int ClasseArmadura
    {
        get => _classeArmadura;
        private set => SetField(ref _classeArmadura, value);
    }

    private void RecalcularCA()
    {
        var armadura = ArmaduraEquipada;
        var capacete = CapaceteEquipado;
        var capa = CapaEquipada;
        var escudo = Inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Escudo);

        int caArmadura = (armadura != null && armadura.Base.BonusCA > 0) ? armadura.Base.BonusCA : CABase;
        int modDes = ModDestreza;
        
        if (armadura?.Base.LimiteDestreza.HasValue == true)
            modDes = Math.Min(modDes, armadura.Base.LimiteDestreza.Value);

        int bonusExtra = (escudo != null ? escudo.Base.BonusCA : (UsaEscudo ? 2 : 0))
                       + (capacete != null ? capacete.Base.BonusCA : 0)
                       + (capa != null ? capa.Base.BonusCA : 0)
                       + (armadura?.BonusMagico ?? 0);

        ClasseArmadura = caArmadura + modDes + bonusExtra;
    }

    private void RecalcularVidaMaxima()
    {
        OnPropertyChanged(nameof(VidaMaxima));
        // Garante que VidaAtual nunca excede o novo máximo
        if (VidaAtual > VidaMaxima) VidaAtual = VidaMaxima;
    }

    // ── Iniciativa & Movimento ─────────────────────────────────────────────────

    public int Iniciativa => ModDestreza;
    public int Movimento { get; set; } = 30; // em pés
    public int PercepcaoPassiva => 10 + GetPericia(TipoPericia.Percepcao);
    /// <summary>Alias para retrocompatibilidade com bindings que usavam o caractere acentuado.</summary>
    public int PercepçãoPassiva => PercepcaoPassiva;

    // ── Condições ─────────────────────────────────────────────────────────────

    private readonly List<CondicaoStatus> _condicoes = new();

    // FIX: IReadOnlyList não é deserializável — usar proxy writable para JSON
    [JsonIgnore]
    public IReadOnlyList<CondicaoStatus> Condicoes => _condicoes.AsReadOnly();

    /// <summary>Usado exclusivamente pela serialização JSON. Use Condicoes para leitura.</summary>
    [JsonPropertyName("Condicoes")]
    public List<CondicaoStatus> CondicoesJson
    {
        get => _condicoes;
        set { _condicoes.Clear(); _condicoes.AddRange(value ?? []); }
    }

    public void AdicionarCondicao(CondicaoStatus condicao)
    {
        if (!_condicoes.Contains(condicao))
        {
            _condicoes.Add(condicao);
            OnPropertyChanged(nameof(Condicoes));
        }
    }

    public void RemoverCondicao(CondicaoStatus condicao)
    {
        if (_condicoes.Remove(condicao))
            OnPropertyChanged(nameof(Condicoes));
    }

    public bool TemCondicao(CondicaoStatus condicao) => _condicoes.Contains(condicao);

    // ── Implementação ICriatura ───────────────────────────────────────────────

    public void ReceberDano(int quantidade, TipoDano tipo)
    {
        if (quantidade <= 0 || EstaMorto) return;

        // Vida temporária absorve o dano primeiro
        if (VidaTemporaria > 0)
        {
            int absorvido = Math.Min(VidaTemporaria, quantidade);
            VidaTemporaria -= absorvido;
            quantidade -= absorvido;
        }

        if (quantidade <= 0) return;

        // Já está agonizando: cada hit conta como falha (críticos contam 2 — ver CombateService)
        if (EstaMorrendo)
        {
            RegistrarFalhaMorte(critico: false); // CombateService passa critico:true se for crítico
            return;
        }

        VidaAtual -= quantidade;

        if (VidaAtual <= 0)
        {
            // Morte instantânea: dano excede HP atual + HP máximo em um único golpe
            if (-VidaAtual >= VidaMaxima)
            {
                VidaAtual  = 0;
                EstaMorto  = true;
                AdicionarCondicao(CondicaoStatus.Inconsciente);
                return;
            }

            VidaAtual = 0;
            ResetarTestesDeMorte();
            AdicionarCondicao(CondicaoStatus.Inconsciente);
        }
    }

    /// <summary>
    /// Cura o personagem. Funciona mesmo a 0 HP (inconsciente/agonizando).
    /// Não funciona em personagens mortos definitivamente.
    /// </summary>
    public void Curar(int quantidade)
    {
        if (quantidade <= 0 || EstaMorto) return;  // FIX: era !EstaVivo, bloqueava cura a 0 HP
        VidaAtual = Math.Min(VidaAtual + quantidade, VidaMaxima);
        if (VidaAtual > 0)
        {
            ResetarTestesDeMorte();
            RemoverCondicao(CondicaoStatus.Inconsciente);
        }
    }

    // ── Inventário ────────────────────────────────────────────────────────────

    private readonly List<ItemInstancia> _inventario = new();

    // FIX: propriedade JSON-serializável (IReadOnlyList não é deserializável pelo System.Text.Json)
    [JsonIgnore]
    public IReadOnlyList<ItemInstancia> Inventario => _inventario.AsReadOnly();

    [JsonIgnore] public ItemInstancia? ArmaEquipada => _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Arma);
    [JsonIgnore] public ItemInstancia? ArmaduraEquipada => _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Armadura);
    [JsonIgnore] public ItemInstancia? CapaceteEquipado => _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Capacete);
    [JsonIgnore] public ItemInstancia? CapaEquipada => _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Capa);
    [JsonIgnore] public ItemInstancia? AcessorioEquipado => _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Acessorio);
    [JsonIgnore] public ItemInstancia? MunicaoEquipada => _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == TipoItem.Municao);

    /// <summary>Usado exclusivamente pela serialização JSON. Use Inventario para leitura.</summary>
    [JsonPropertyName("Inventario")]
    public List<ItemInstancia> InventarioJson
    {
        get => _inventario;
        set { _inventario.Clear(); _inventario.AddRange(value ?? []); RecalcularCA(); }
    }

    public decimal CapacidadeCarga => Forca * 15m;
    public decimal PesoTotal => _inventario.Sum(i => i.PesoTotal);
    public bool EstaEncumbered => PesoTotal > CapacidadeCarga;

    public void AdicionarItem(ItemBase itemBase, int quantidade = 1, bool equipado = false)
        => AdicionarItem(new ItemInstancia { Base = itemBase, Quantidade = quantidade, Equipado = equipado });

    public void AdicionarItem(ItemInstancia item)
    {
        // Se empilhável, tenta agrupar
        if (item.Base.Tipo is TipoItem.Pocao or TipoItem.Municao or TipoItem.Ferramenta or TipoItem.Tesouro or TipoItem.Misc)
        {
            var existente = _inventario.FirstOrDefault(i => i.Base.Id == item.Base.Id);
            if (existente != null)
            {
                existente.Quantidade += item.Quantidade;
                OnPropertyChanged(nameof(Inventario));
                return;
            }
        }
        _inventario.Add(item);
        OnPropertyChanged(nameof(Inventario));
        OnPropertyChanged(nameof(PesoTotal));
        OnPropertyChanged(nameof(EstaEncumbered));
        if (item.Equipado) RecalcularCA();
    }

    public void EquiparItem(ItemInstancia item)
    {
        var slotAntigo = _inventario.FirstOrDefault(i => i.Equipado && i.Base.Tipo == item.Base.Tipo && i.Id != item.Id);
        if (slotAntigo != null) slotAntigo.Equipado = false;
        
        item.Equipado = true;
        RecalcularCA();
        OnPropertyChanged(nameof(Inventario));
    }

    public void DesequiparItem(ItemInstancia item)
    {
        item.Equipado = false;
        RecalcularCA();
        OnPropertyChanged(nameof(Inventario));
    }

    public bool RemoverItem(Guid instanciaId)
    {
        var item = _inventario.FirstOrDefault(i => i.Id == instanciaId);
        if (item is null) return false;
        bool eraArmadura = item.Equipado && item.Base.Tipo == TipoItem.Armadura;
        _inventario.Remove(item);
        OnPropertyChanged(nameof(Inventario));
        OnPropertyChanged(nameof(PesoTotal));
        OnPropertyChanged(nameof(EstaEncumbered));
        if (eraArmadura) RecalcularCA(); // FIX: recalcula CA ao remover armadura
        return true;
    }

    public bool TemItem(Guid itemBaseId) =>
        _inventario.Any(i => i.Base.Id == itemBaseId);

    // ── Recursos de Classe ────────────────────────────────────────────────────

    public int SlotsDeVida { get; set; }           // dados de vida restantes
    public Dictionary<int, int> SlotsDeMagia { get; set; } = new();

    // ── Sistema de Magia ──────────────────────────────────────────────────────

    /// <summary>Feitiços que o personagem conhece (Mago: aprendidos, Clérigo: todos da lista).</summary>
    public List<Feitico> FeiticosConhecidos { get; set; } = new();

    /// <summary>Feitiços preparados para o dia (Clérigo/Druida/Paladino).</summary>
    public List<Feitico> FeiticosPreparados { get; set; } = new();

    // ── Concentração ──────────────────────────────────────────────────────────

    [JsonIgnore]
    public Feitico? FeiticoConcentracao { get; private set; }

    /// <summary>Inicia concentração em um feitiço (cancela o anterior).</summary>
    public void IniciarConcentracao(Feitico feitico)
    {
        FeiticoConcentracao = feitico;
        OnPropertyChanged(nameof(FeiticoConcentracao));
    }

    /// <summary>Quebra a concentração ativa (se houver).</summary>
    public void QuebrarConcentracao()
    {
        if (FeiticoConcentracao is null) return;
        FeiticoConcentracao = null;
        OnPropertyChanged(nameof(FeiticoConcentracao));
    }

    // ── Economia de Ações (por turno) ─────────────────────────────────────────

    [JsonIgnore] public bool AcaoPrincipalUsada { get; set; }
    [JsonIgnore] public bool AcaoBonusUsada     { get; set; }
    [JsonIgnore] public bool ReacaoUsada        { get; set; }
    [JsonIgnore] public int  MovimentoRestante  { get; set; }

    // ── Habilidade Especial (Desbloqueia no Nível 3) ──────────────────────────

    public int UsosHabilidadeEspecialMaxima => Nivel >= 3 ? 1 : 0;
    
    private int _usosHabilidadeEspecial = 0;
    public int UsosHabilidadeEspecial
    {
        get => _usosHabilidadeEspecial;
        set => SetField(ref _usosHabilidadeEspecial, Math.Clamp(value, 0, UsosHabilidadeEspecialMaxima));
    }

    // ── Ação: Esquivar (D&D 5e Dodge) ────────────────────────────────────────

    /// <summary>
    /// D&D 5e PHB p.192: Enquanto Esquivando, ataques contra este personagem têm Desvantagem
    /// e ele tem Vantagem em Salvaguardas de Destreza. Resetado no início do seu próximo turno.
    /// Gasta a Ação Principal (não pode Atacar e Esquivar no mesmo turno).
    /// </summary>
    [JsonIgnore] public bool Esquivando { get; set; }

    // ── Ataque Extra (D&D 5e Extra Attack) ───────────────────────────────────

    /// <summary>
    /// D&D 5e PHB: Guerreiro, Paladino e Ranger ganham Ataque Extra no nível 5.
    /// Monge também (via Ação Bônus). Isso permite 2 ataques por Ação.
    /// </summary>
    [JsonIgnore]
    public bool TemAtaqueExtra => Nivel >= 5 && Classe is 
        ClassePersonagem.Guerreiro or 
        ClassePersonagem.Paladino or 
        ClassePersonagem.Ranger;

    /// <summary>Reinicia toda a economia de ações no início do turno.</summary>
    public void IniciarTurno()
    {
        AcaoPrincipalUsada = false;
        AcaoBonusUsada     = false;
        ReacaoUsada        = false;
        Esquivando         = false; // Esquivar dura apenas até o início do próximo turno (PHB p.192)
        MovimentoRestante  = EfeitosCondicao.VelocidadeEfetiva(Movimento, this);
        
        if (UsosHabilidadeEspecial > UsosHabilidadeEspecialMaxima)
            UsosHabilidadeEspecial = UsosHabilidadeEspecialMaxima;
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────────

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? nome = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));

    protected bool SetField<T>(ref T campo, T valor, [CallerMemberName] string? nome = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor)) return false;
        campo = valor;
        OnPropertyChanged(nome);
        return true;
    }
}

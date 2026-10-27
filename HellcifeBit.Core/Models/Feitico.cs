using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core.Models;

/// <summary>
/// Template de um feitiço. Personagens referenciam instâncias desta classe
/// em FeiticosConhecidos / FeiticosPreparados.
/// </summary>
public class Feitico
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Nome { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public EscolaMagia Escola { get; set; }

    /// <summary>0 = truque (cantrip), 1-9 = feitiço com slot.</summary>
    public int Circulo { get; set; }
    public bool EhTruque => Circulo == 0;

    // ── Conjuração ────────────────────────────────────────────────────────────

    public TipoAcao TipoAcao { get; set; } = TipoAcao.Principal;
    public bool RequereConcentracao { get; set; }
    public string Duracao { get; set; } = "Instantânea";
    public string Alcance { get; set; } = "9m";

    public bool ComponenteVerbal { get; set; } = true;
    public bool ComponenteSomatico { get; set; } = true;
    public string? ComponenteMaterial { get; set; }

    // ── Efeito ────────────────────────────────────────────────────────────────

    public EfeitoFeitico Efeito { get; set; }

    /// <summary>Expressão de dados base: "8d6", "1d8", "1d4" etc.</summary>
    public string? DadoEfeito { get; set; }

    public TipoDano? TipoDanoFeitico { get; set; }

    /// <summary>Atributo para salvaguarda do alvo. Null = rolagem de ataque.</summary>
    public Atributo? AtributoSalvaguarda { get; set; }

    /// <summary>Condição aplicada em falha na salvaguarda (ou sem salvaguarda).</summary>
    public CondicaoStatus? CondicaoAplicada { get; set; }

    /// <summary>Dado extra por círculo de upcast acima do mínimo.</summary>
    public string? DadoUpcast { get; set; }

    /// <summary>Modificador do atributo do conjurador somado ao efeito (ex: SAB para Clérigo).</summary>
    public Atributo? AtributoConjurador { get; set; }

    /// <summary>
    /// D&D 5e PHB: True se o feitiço usa uma ROLAGEM DE ATAQUE MÁGICO (spell attack roll).
    /// Esses feitiços somam o mod do atributo de conjuração ao dano.
    /// False para feitiços com salvaguarda (saving throw) — esses NÃO somam o mod ao dano.
    /// </summary>
    public bool UsaAtaqueMagico { get; set; } = false;

    // ── Feitiços Prontos ──────────────────────────────────────────────────────

    /// <summary>Curar Ferimentos — 1º círculo, cura 1d8 + mod SAB, toque.</summary>
    public static Feitico CurarFerimentos() => new()
    {
        Nome = "Curar Ferimentos",
        Descricao = "Toca uma criatura e recupera 1d8 + modificador de conjuração de HP.",
        Escola = EscolaMagia.Evocacao,
        Circulo = 1, Alcance = "Toque",
        Efeito = EfeitoFeitico.Cura,
        DadoEfeito = "1d8", DadoUpcast = "1d8",
        AtributoConjurador = Atributo.Sabedoria
    };

    /// <summary>MÍSSIL ARCANO — 1º círculo, 3 dardos de 1d4+1 força, acerto automático.</summary>
    public static Feitico MissilMagico() => new()
    {
        Nome = "Míssil Arcano",
        Descricao = "3 dardos de força que acertam automaticamente (1d4+1 cada). +1 dardo por upcast.",
        Escola = EscolaMagia.Evocacao,
        Circulo = 1, Alcance = "27m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "3d4+3", TipoDanoFeitico = TipoDano.Forca,
        AtributoSalvaguarda = null,  // sem salvaguarda — acerto garantido
        DadoUpcast = "1d4+1"         // +1 dardo por nível acima do 1º
    };

    /// <summary>Bola de Fogo — 3º círculo, 8d6 fogo, salvaguarda DES ou metade.</summary>
    public static Feitico BolaDeFogo() => new()
    {
        Nome = "Bola de Fogo",
        Descricao = "Explosão de 6m. DEX salva ou sofre 8d6 de dano de fogo (metade se passar).",
        Escola = EscolaMagia.Evocacao,
        Circulo = 3, Alcance = "45m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "8d6", TipoDanoFeitico = TipoDano.Fogo,
        AtributoSalvaguarda = Atributo.Destreza,
        DadoUpcast = "1d6",
        ComponenteMaterial = "bola de guano de morcego e enxofre"
    };

    /// <summary>Raio de Gelo — truque, 1d8 gelo, rolagem de ataque mágico.</summary>
    public static Feitico RaioDeGelo() => new()
    {
        Nome = "Raio de Gelo",
        Descricao = "Truque: raio de frio que causa 1d8 de dano de gelo. Rolagem de ataque mágico.",
        Escola = EscolaMagia.Evocacao,
        Circulo = 0, Alcance = "18m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "1d8", TipoDanoFeitico = TipoDano.Gelo,
        AtributoSalvaguarda = null,
        UsaAtaqueMagico = true   // PHB: truques de dano são ataques mágicos — somam o mod ao dano
    };

    // ── Magias das Trevas (Necromancer) ───────────────────────────────────────

    public static Feitico ToqueNecrotico() => new()
    {
        Nome = "Toque Necrótico",
        Descricao = "Canaliza as trevas do manguezal, drenando a alma do alvo com 2d10 de dano necrótico.",
        Escola = EscolaMagia.Necromancia,
        Circulo = 0, Alcance = "18m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "2d10", TipoDanoFeitico = TipoDano.Necrotico,
        AtributoSalvaguarda = null,
        UsaAtaqueMagico = true
    };

    public static Feitico RaioDaPodridao() => new()
    {
        Nome = "Raio da Podridão",
        Descricao = "Dispara um feixe de podridão pútrida causando 4d8 de dano necrótico e apodrecendo as carnes.",
        Escola = EscolaMagia.Necromancia,
        Circulo = 1, Alcance = "27m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "4d8", TipoDanoFeitico = TipoDano.Necrotico,
        CondicaoAplicada = CondicaoStatus.Envenenado,
        DadoUpcast = "1d8",
        UsaAtaqueMagico = true
    };

    public static Feitico FoiceEspectral() => new()
    {
        Nome = "Foice Espectral",
        Descricao = "Invoca uma foice translúcida de almas condenadas que decepa o espírito causando 6d8 de dano necrótico.",
        Escola = EscolaMagia.Necromancia,
        Circulo = 2, Alcance = "18m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "6d8", TipoDanoFeitico = TipoDano.Necrotico,
        DadoUpcast = "2d8",
        UsaAtaqueMagico = true
    };

    public static Feitico DedoDaMorte() => new()
    {
        Nome = "Dedo da Morte",
        Descricao = "Aponta para uma criatura e dispara energia necrótica terminal causando 10d10 de dano necrótico.",
        Escola = EscolaMagia.Necromancia,
        Circulo = 3, Alcance = "36m",
        Efeito = EfeitoFeitico.Dano,
        DadoEfeito = "10d10", TipoDanoFeitico = TipoDano.Necrotico,
        DadoUpcast = "2d10",
        UsaAtaqueMagico = true
    };

    public static Feitico ArmaduraDeOssos() => new()
    {
        Nome = "Armadura de Ossos",
        Descricao = "Ergue uma couraça de ossos espectrais que regenera 50 de vida e protege o Necromante.",
        Escola = EscolaMagia.Necromancia,
        Circulo = 1, Alcance = "Pessoal",
        Efeito = EfeitoFeitico.Cura,
        DadoEfeito = "5d10",
        DadoUpcast = "1d10",
        AtributoConjurador = Atributo.Inteligencia
    };
}

using System.Text.Json;
using System.Text.Json.Serialization;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;

namespace DungeonVTT.Core.Services;

/// <summary>
/// Responsável por criar personagens prontos e por serializar/deserializar
/// fichas em JSON (para export/import de arquivos .json pelos jogadores).
/// A camada Data (SQLite/EF Core) usará isso como complemento.
/// </summary>
public class FichaService
{
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        WriteIndented    = true,
        Converters       = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // ── Serialização ──────────────────────────────────────────────────────────

    public string Exportar(Personagem p) => JsonSerializer.Serialize(p, _jsonOpts);

    public Personagem? Importar(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Personagem>(json, _jsonOpts);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Ficha inválida: {ex.Message}", ex);
        }
    }

    public async Task SalvarArquivoAsync(Personagem p, string caminho)
    {
        string json = Exportar(p);
        await File.WriteAllTextAsync(caminho, json);
    }

    public async Task<Personagem> CarregarArquivoAsync(string caminho)
    {
        string json = await File.ReadAllTextAsync(caminho);
        return Importar(json)
            ?? throw new InvalidOperationException("Arquivo de ficha corrompido.");
    }

    // ── Factory de Personagens Pré-Configurados ───────────────────────────────

    /// <summary>
    /// Cria um Guerreiro Humano de nível 1 com atributos padrão.
    /// Ideal para tutoriais e testes.
    /// </summary>
    public static Personagem CriarGuerreiroBasico(string nome = "Guerreiro")
    {
        var p = new Personagem
        {
            Nome          = nome,
            Classe        = ClassePersonagem.Guerreiro,
            Raca          = Raca.Humano,
            Alinhamento   = Alinhamento.LegalBom,
            Nivel         = 1,
            Forca         = 16,
            Destreza      = 14,
            Constituicao  = 15,
            Inteligencia  = 10,
            Sabedoria     = 12,
            Carisma       = 8,
            DadoDeVida    = 10,
            CABase        = 16,   // Cota de Malha
            UsaEscudo     = true,
            Movimento     = 30,
        };

        p.ProficienciasSalvaguarda.Add(Atributo.Forca);
        p.ProficienciasSalvaguarda.Add(Atributo.Constituicao);

        p.Proficiencias.Add(TipoPericia.Atletismo);
        p.Proficiencias.Add(TipoPericia.Intimidacao);
        p.Proficiencias.Add(TipoPericia.Percepcao);
        p.Proficiencias.Add(TipoPericia.Sobrevivencia);

        p.VidaAtual = p.VidaMaxima;
        p.SlotsDeVida = p.Nivel;

        return p;
    }

    public static Personagem CriarMagoBasico(string nome = "Mago")
    {
        var p = new Personagem
        {
            Nome          = nome,
            Classe        = ClassePersonagem.Mago,
            Raca          = Raca.Elfo,
            Alinhamento   = Alinhamento.NeutralBom,
            Nivel         = 1,
            Forca         = 8,
            Destreza      = 14,
            Constituicao  = 13,
            Inteligencia  = 17,
            Sabedoria     = 12,
            Carisma       = 11,
            DadoDeVida    = 6,
            CABase        = 12,   // CA sem armadura: 10 + mod Des
            Movimento     = 30,
        };

        p.ProficienciasSalvaguarda.Add(Atributo.Inteligencia);
        p.ProficienciasSalvaguarda.Add(Atributo.Sabedoria);

        p.Proficiencias.Add(TipoPericia.Arcanismo);
        p.Proficiencias.Add(TipoPericia.Historia);
        p.Proficiencias.Add(TipoPericia.Insight);
        p.Proficiencias.Add(TipoPericia.Investigacao);

        p.VidaAtual = p.VidaMaxima;
        p.SlotsDeVida = p.Nivel;

        // Slots de magia nível 1 para conjurador nível 1
        var slots = Calcular.SlotsDeConjurador(1);
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] > 0) p.SlotsDeMagia[i + 1] = slots[i];

        return p;
    }

    public static Personagem CriarLadinoBasico(string nome = "Ladino")
    {
        var p = new Personagem
        {
            Nome          = nome,
            Classe        = ClassePersonagem.Ladino,
            Raca          = Raca.Halfling,
            Alinhamento   = Alinhamento.CaoticoNeutral,
            Nivel         = 1,
            Forca         = 10,
            Destreza      = 17,
            Constituicao  = 12,
            Inteligencia  = 14,
            Sabedoria     = 12,
            Carisma       = 14,
            DadoDeVida    = 8,
            CABase        = 13,
            Movimento     = 25, // Halflings se movem 25 pés
        };

        p.ProficienciasSalvaguarda.Add(Atributo.Destreza);
        p.ProficienciasSalvaguarda.Add(Atributo.Inteligencia);

        p.Proficiencias.Add(TipoPericia.Acrobacia);
        p.Proficiencias.Add(TipoPericia.Enganacao);
        p.Proficiencias.Add(TipoPericia.Furtividade);
        p.Proficiencias.Add(TipoPericia.Prestidigitacao);

        // Expertise em Furtividade e Prestidigitação (traço do Ladino)
        p.Expertises.Add(TipoPericia.Furtividade);
        p.Expertises.Add(TipoPericia.Prestidigitacao);

        p.VidaAtual = p.VidaMaxima;
        p.SlotsDeVida = p.Nivel;

        return p;
    }

    public static Personagem CriarDruidaBasico(string nome = "Druida")
    {
        var p = new Personagem
        {
            Nome          = nome,
            Classe        = ClassePersonagem.Druida,
            Raca          = Raca.Elfo,
            Alinhamento   = Alinhamento.NeutralBom,
            Nivel         = 1,
            Forca         = 10,
            Destreza      = 14,
            Constituicao  = 13,
            Inteligencia  = 12,
            Sabedoria     = 17,
            Carisma       = 11,
            DadoDeVida    = 8,
            CABase        = 11,   // Couro: 11 + ModDes (sem armadura de metal)
            Movimento     = 30,
        };

        p.ProficienciasSalvaguarda.Add(Atributo.Inteligencia);
        p.ProficienciasSalvaguarda.Add(Atributo.Sabedoria);

        p.Proficiencias.Add(TipoPericia.Natureza);
        p.Proficiencias.Add(TipoPericia.Percepcao);
        p.Proficiencias.Add(TipoPericia.Sobrevivencia);
        p.Proficiencias.Add(TipoPericia.Medicina);

        p.VidaAtual = p.VidaMaxima;
        p.SlotsDeVida = p.Nivel;

        // Conjurador completo — mesmos slots do Mago no nível 1
        var slots = Calcular.SlotsDeConjurador(1);
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] > 0) p.SlotsDeMagia[i + 1] = slots[i];

        return p;
    }
}

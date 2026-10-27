namespace DungeonVTT.Core.Enums;

public enum ClassePersonagem
{
    Guerreiro,
    Mago,
    Ladino,
    Clerigo,
    Paladino,
    Druida,
    Bardo,
    Monge,
    Ranger,
    Feiticeiro,
    Necromante
}

public enum Raca
{
    Humano,
    Elfo,
    MeioElfo,
    Anao,
    Halfling,
    Gnomo,
    Orc,
    Tiefling,
    Draconato
}

public enum Alinhamento
{
    LegalBom,
    NeutralBom,
    CaoticoBom,
    LegalNeutral,
    Neutro,
    CaoticoNeutral,
    LegalMau,
    NeutralMau,
    CaoticoMau
}

public enum TipoDano
{
    Cortante,
    Perfurante,
    Concussao,
    Fogo,
    Gelo,
    Raio,
    Acido,
    Veneno,
    Necrotico,
    Radiante,
    Psiquico,
    Trovao,
    Forca,
    Arcano,
    // Aliases para nomenclatura padrão D&D 5e
    Frio = Gelo,
    Eletrico = Raio,
    Trovejante = Trovao
}

public enum TipoItem
{
    Arma,
    Armadura,
    Capacete,
    Capa,
    Acessorio,
    Escudo,
    Pocao,
    Ferramenta,
    Municao,
    Tesouro,
    Misc
}

public enum CondicaoStatus
{
    Normal,
    Agarrado,
    Assustado,
    Atordoado,
    Caido,
    Cego,
    Enfeiticado,
    Enjoado,
    Envenenado,
    Exausto,
    Incapacitado,
    Invisivel,
    Paralisado,
    Petrificado,
    Surdo,
    Inconsciente,
    Sangrando,
    Imobilizado
}

public enum TipoPericia
{
    Acrobacia,
    AdestrarAnimais,
    Arcanismo,
    Atletismo,
    Enganacao,
    Furtividade,
    Historia,
    Insight,
    Intimidacao,
    Investigacao,
    Medicina,
    Natureza,
    Percepcao,
    Performance,
    Persuasao,
    Prestidigitacao,
    Religiao,
    Sobrevivencia
}

public enum Atributo
{
    Forca,
    Destreza,
    Constituicao,
    Inteligencia,
    Sabedoria,
    Carisma
}

public enum ResultadoAtaque
{
    Erro,
    Acerto,
    AcertoCritico,
    ErroCritico
}

public enum ResultadoTesteMorte
{
    NaoAplicavel,
    Sucesso,
    Falha,
    CriticoRecuperado
}

public enum EscolaMagia
{
    Abjuracao, Conjuracao, Adivinhacao, Encantamento,
    Evocacao, Ilusao, Necromancia, Transmutacao
}

public enum EfeitoFeitico { Dano, Cura, Condicao, Utilidade }

/// <summary>Economia de ações por turno (D&D 5e).</summary>
public enum TipoAcao { Principal, Bonus, Reacao, Livre }

public enum ResultadoMagia
{
    Sucesso,
    SemSlots,           // sem slot do círculo pedido
    CirculoInsuficiente,// slot menor que o mínimo do feitiço
    NaoPodeConjurar,    // condição impede (paralisado, inconsciente)
    SalvaguardaPassou,  // alvo resistiu (dano pela metade ainda aplicado)
    AtaqueErrou,        // rolagem de ataque mágico não atingiu a CA do alvo
    Erro
}

/// <summary>Status de uma sala online multiplayer.</summary>
public enum StatusSala
{
    Aguardando,   // Esperando jogadores
    Pronta,       // Todos prontos
    EmJogo,       // Campanha em andamento
    Finalizada    // Campanha concluída
}

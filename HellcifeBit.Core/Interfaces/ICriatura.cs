using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core.Interfaces;

/// <summary>
/// ContGabiru base para qualquer entidade que possa participar de combate.
/// Tanto Personagem quanto Monstro implementam esta interface.
/// </summary>
public interface ICriatura
{
    Guid Id { get; }
    string Nome { get; }
    int VidaAtual { get; set; }
    int VidaMaxima { get; }
    int ClasseArmadura { get; }
    int Iniciativa { get; }

    /// <summary>Criatura está de fato morta e fora de combate.</summary>
    bool EstaVivo { get; }

    /// <summary>
    /// Morta permanentemente (3 falhas de morte para PCs, VidaAtual=0 para monstros).
    /// Implementação padrão: !EstaVivo — monstros morrem a 0 HP.
    /// </summary>
    bool EstaMorto => !EstaVivo;

    /// <summary>
    /// Está agonizando (0 HP mas ainda não morta definitivamente).
    /// Só relevante para Personagens com sistema de testes de morte.
    /// </summary>
    bool EstaMorrendo => VidaAtual <= 0 && !EstaMorto;

    IReadOnlyList<CondicaoStatus> Condicoes { get; }

    void ReceberDano(int quantidade, TipoDano tipo);
    void Curar(int quantidade);
    void AdicionarCondicao(CondicaoStatus condicao);
    void RemoverCondicao(CondicaoStatus condicao);
    bool TemCondicao(CondicaoStatus condicao);
}

/// <summary>
/// Entidade que possui atributos no padrão D&D 5e (FOR/DES/CON/INT/SAB/CAR).
/// </summary>
public interface ITemAtributos
{
    int Forca { get; }
    int Destreza { get; }
    int Constituicao { get; }
    int Inteligencia { get; }
    int Sabedoria { get; }
    int Carisma { get; }

    int ModForca { get; }
    int ModDestreza { get; }
    int ModConstituicao { get; }
    int ModInteligencia { get; }
    int ModSabedoria { get; }
    int ModCarisma { get; }

    int GetModificador(Atributo atributo);
    int GetSalvaguarda(Atributo atributo);
}

/// <summary>
/// Entidade que possui um inventário de itens.
/// </summary>
public interface ITemInventario
{
    IReadOnlyList<ItemInstancia> Inventario { get; }
    decimal PesoTotal { get; }
    decimal CapacidadeCarga { get; }
    bool EstaEncumbered { get; }

    void AdicionarItem(ItemInstancia item);
    bool RemoverItem(Guid itemInstanciaId);
    bool TemItem(Guid itemBaseId);
}

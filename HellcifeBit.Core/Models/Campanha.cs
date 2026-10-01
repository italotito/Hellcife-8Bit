using System.Collections.Generic;
using System.Linq;

namespace DungeonVTT.Core.Models;

public class Campanha
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Nome { get; set; } = string.Empty;
    public List<Mapa> Mapas { get; set; } = new();
    public int MapaAtualIndex { get; set; } = 0;

    public Mapa? MapaAtual => MapaAtualIndex >= 0 && MapaAtualIndex < Mapas.Count ? Mapas[MapaAtualIndex] : null;

    public void AvancarMapa()
    {
        if (MapaAtualIndex < Mapas.Count - 1)
            MapaAtualIndex++;
    }

    /// <summary>Retorna true se todos os mapas e seus estágios finais foram concluídos.</summary>
    public bool CampanhaConcluida => Mapas.Count > 0 && 
                                     MapaAtualIndex >= Mapas.Count - 1 && 
                                     (MapaAtual?.MapaConcluido ?? false);
}

public class Mapa
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public List<Estagio> Estagios { get; set; } = new();
    public int EstagioAtualIndex { get; set; } = 0;

    public Estagio? EstagioAtual => EstagioAtualIndex >= 0 && EstagioAtualIndex < Estagios.Count ? Estagios[EstagioAtualIndex] : null;

    public void AvancarEstagio()
    {
        if (EstagioAtualIndex < Estagios.Count - 1)
            EstagioAtualIndex++;
    }

    /// <summary>
    /// Indica se o mapa atingiu ou concluiu seu estágio final.
    /// FIX: corrigido cálculo que comparava com Estagios.Count onde índice era limitado a Count - 1.
    /// </summary>
    public bool MapaConcluido => Estagios.Count > 0 && EstagioAtualIndex >= Estagios.Count - 1;
}

public class Estagio
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string ImagemFundo { get; set; } = string.Empty;
    public string? VideoCutscene { get; set; }
    public List<Monstro> Inimigos { get; set; } = new();
    public List<Npc> Npcs { get; set; } = new();
}

public class Npc
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string Dialogo { get; set; } = string.Empty;
    public bool AjudaDisponivel { get; set; } = true;
    public string? ImagemArquivo { get; set; }
    public string? ImagemCard => !string.IsNullOrEmpty(ImagemArquivo)
        ? ImagemArquivo.Replace("img/sprites/NPC/", "img/sprites/NPC/Cards/Card_")
        : null;
}


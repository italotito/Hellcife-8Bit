using System.Collections.Generic;
using System.Linq;

namespace DungeonVTT.Core.Models;

public class Campanha
{
    public string Nome { get; set; } = string.Empty;
    public List<Mapa> Mapas { get; set; } = new();
    public int MapaAtualIndex { get; set; } = 0;

    public Mapa? MapaAtual => MapaAtualIndex >= 0 && MapaAtualIndex < Mapas.Count ? Mapas[MapaAtualIndex] : null;

    public void AvancarMapa()
    {
        if (MapaAtualIndex < Mapas.Count - 1)
            MapaAtualIndex++;
    }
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

    public bool MapaConcluido => EstagioAtualIndex >= Estagios.Count;
}

public class Estagio
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string ImagemFundo { get; set; } = string.Empty;
    public string? VideoCutscene { get; set; }
    public List<Monstro> Inimigos { get; set; } = new();
    public List<Npc> Npcs { get; set; } = new();

    /// <summary>Se true, esta fase é oculta e só aparece com condição especial.</summary>
    public bool EhSecreto { get; set; } = false;

    /// <summary>Se definido, esta fase tem um minigame em vez de combate.</summary>
    public TipoMinigame? Minigame { get; set; }
}

public enum TipoMinigame { Domino }

public class Npc
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string Dialogo { get; set; } = string.Empty;
    public bool AjudaDisponivel { get; set; } = true;
}


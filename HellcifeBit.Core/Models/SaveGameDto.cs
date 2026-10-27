using System;
using System.Collections.Generic;

namespace DungeonVTT.Core.Models;

/// <summary>
/// DTO de persistência de progresso da campanha de Hellcife 8-Bit.
/// Contém o estado da campanha, mundo, mapas, diálogos e personagens.
/// </summary>
public class SaveGameDto
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int Versao { get; set; } = 1;
    public DateTime DataHora { get; set; } = DateTime.Now;
    
    // Títulos de exibição na UI
    public string Titulo { get; set; } = string.Empty;
    public string Subtitulo { get; set; } = string.Empty;

    // Estado da Campanha
    public string CampanhaNome { get; set; } = "Hellcife: Mangue Invertido";
    public int MapaAtualIndex { get; set; } = 0;
    public int EstagioAtualIndex { get; set; } = 0;
    public string MapaNome { get; set; } = string.Empty;
    public string EstagioNome { get; set; } = string.Empty;
    public List<string> DialogosNpcUsados { get; set; } = new();

    // Personagens do Grupo (com inventário, magias, atributos e status)
    public List<Personagem> Jogadores { get; set; } = new();

    // Contexto de Navegação e Estatísticas
    public string TelaAoSalvar { get; set; } = "Historia";
    public int UltimoXPGanho { get; set; }
    public int RodadaCombate { get; set; }
    public int DadosLancados { get; set; }

    /// <summary>
    /// Formata a data para visualização retrô.
    /// </summary>
    public string DataFormatada => DataHora.ToString("dd/MM/yyyy HH:mm");
}

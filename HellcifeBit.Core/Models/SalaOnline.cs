using DungeonVTT.Core.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonVTT.Core.Models;

public class SalaOnline
{
    public string Id { get; set; } = string.Empty; // Código de 6 caracteres (ex: "ABC123")
    public string NomeSala { get; set; } = string.Empty;
    public string HostConnectionId { get; set; } = string.Empty;
    public StatusSala Status { get; set; } = StatusSala.Aguardando;
    public List<JogadorOnline> Jogadores { get; set; } = new();
    public int MaxJogadores { get; set; } = 4;
    public Campanha? Campanha { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public bool TodosComClasse => Jogadores.Count > 0 && Jogadores.All(j => j.ClasseSelecionada != null);
    public bool TodosProntos => Jogadores.Count > 0 && Jogadores.All(j => j.Pronto);
    public bool SalaCheia => Jogadores.Count >= MaxJogadores;
    public bool PodeIniciar => TodosComClasse && Status == StatusSala.Aguardando;
}

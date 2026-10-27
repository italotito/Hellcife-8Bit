using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using DungeonVTT.Core.Models;

namespace DungeonVTT.Core.Services;

/// <summary>
/// Serviço de serialização, criação e restauração do progresso de campanha de Hellcife 8-Bit.
/// </summary>
public class SaveGameService
{
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Gera um DTO de save com base no estado atual da campanha e do grupo de aventureiros.
    /// </summary>
    public SaveGameDto CriarSave(
        Campanha? campanha, 
        List<Personagem> jogadores, 
        string tela = "Historia", 
        int dadosLancados = 0, 
        int rodadasCombate = 0,
        int ultimoXPGanho = 0)
    {
        var save = new SaveGameDto
        {
            DataHora = DateTime.Now,
            TelaAoSalvar = string.IsNullOrWhiteSpace(tela) ? "Historia" : tela,
            DadosLancados = dadosLancados,
            RodadaCombate = rodadasCombate,
            UltimoXPGanho = ultimoXPGanho
        };

        if (campanha != null)
        {
            save.CampanhaNome = campanha.Nome;
            save.MapaAtualIndex = campanha.MapaAtualIndex;
            save.MapaNome = campanha.MapaAtual?.Nome ?? $"Mapa {campanha.MapaAtualIndex + 1}";
            
            if (campanha.MapaAtual != null)
            {
                save.EstagioAtualIndex = campanha.MapaAtual.EstagioAtualIndex;
                save.EstagioNome = campanha.MapaAtual.EstagioAtual?.Nome ?? $"Estágio {campanha.MapaAtual.EstagioAtualIndex + 1}";
            }

            // Coleta IDs de opções de diálogos com NPCs já utilizadas
            foreach (var mapa in campanha.Mapas)
            {
                foreach (var estagio in mapa.Estagios)
                {
                    foreach (var npc in estagio.Npcs)
                    {
                        foreach (var op in npc.OpcoesDialogo.Where(o => o.FoiUsada))
                        {
                            save.DialogosNpcUsados.Add(op.Id);
                        }
                    }
                }
            }

            save.Titulo = !string.IsNullOrEmpty(save.EstagioNome) 
                ? $"{save.MapaNome} - {save.EstagioNome}" 
                : save.MapaNome;
        }
        else
        {
            save.Titulo = "Mangue Invertido - Ponto de Partida";
        }

        // Clona a lista de jogadores via serialização JSON para desacoplar referências
        if (jogadores != null && jogadores.Count > 0)
        {
            string jsonJogadores = JsonSerializer.Serialize(jogadores, _jsonOpts);
            var clones = JsonSerializer.Deserialize<List<Personagem>>(jsonJogadores, _jsonOpts);
            if (clones != null)
            {
                save.Jogadores = clones;
            }

            var sumarios = jogadores.Select(j => $"{j.Nome} (Lv.{j.Nivel} {j.Classe})");
            save.Subtitulo = string.Join(" & ", sumarios);
        }
        else
        {
            save.Subtitulo = "Nenhum aventureiro ativo";
        }

        return save;
    }

    /// <summary>
    /// Serializa um SaveGameDto para string JSON formatada.
    /// </summary>
    public string Serializar(SaveGameDto save) => JsonSerializer.Serialize(save, _jsonOpts);

    /// <summary>
    /// Desserializa uma string JSON para um SaveGameDto.
    /// </summary>
    public SaveGameDto? Desserializar(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<SaveGameDto>(json, _jsonOpts);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Restaura uma Campanha oficial e a lista de Personagens a partir de um SaveGameDto.
    /// </summary>
    public (Campanha campanha, List<Personagem> jogadores, string telaDestino) CarregarSave(SaveGameDto save)
    {
        var campanha = CampanhaService.CriarCampanhaHellcife();

        if (campanha.Mapas.Count > 0)
        {
            campanha.MapaAtualIndex = Math.Clamp(save.MapaAtualIndex, 0, Math.Max(0, campanha.Mapas.Count - 1));
            
            if (campanha.MapaAtual != null && campanha.MapaAtual.Estagios.Count > 0)
            {
                campanha.MapaAtual.EstagioAtualIndex = Math.Clamp(
                    save.EstagioAtualIndex, 
                    0, 
                    Math.Max(0, campanha.MapaAtual.Estagios.Count - 1));
            }
        }

        // Restaura status dos diálogos de NPCs
        if (save.DialogosNpcUsados != null && save.DialogosNpcUsados.Count > 0)
        {
            var setUsados = new HashSet<string>(save.DialogosNpcUsados);
            foreach (var mapa in campanha.Mapas)
            {
                foreach (var estagio in mapa.Estagios)
                {
                    foreach (var npc in estagio.Npcs)
                    {
                        var opcoes = npc.ObterOpcoes();
                        foreach (var op in opcoes)
                        {
                            if (setUsados.Contains(op.Id))
                            {
                                op.FoiUsada = true;
                                if (op.TipoRecompensa == TipoRecompensaDialogo.CuraHP)
                                {
                                    npc.AjudaDisponivel = false;
                                }
                            }
                        }
                    }
                }
            }
        }

        // Restaura jogadores e revalida estatísticas
        var jogadoresRestaurados = save.Jogadores ?? new List<Personagem>();
        foreach (var p in jogadoresRestaurados)
        {
            p.RecalcularCA();
            p.IniciarTurno();
        }

        string tela = string.IsNullOrWhiteSpace(save.TelaAoSalvar) ? "Historia" : save.TelaAoSalvar;

        return (campanha, jogadoresRestaurados, tela);
    }
}

using System;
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

public enum TipoRecompensaDialogo
{
    Nenhuma,
    CuraHP,
    XP,
    Item,
    Ouro,
    Bencao,
    IniciarDomino
}

public class OpcaoDialogo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Texto { get; set; } = string.Empty;
    public string RespostaNpc { get; set; } = string.Empty;
    public string? RecompensaTexto { get; set; }
    public TipoRecompensaDialogo TipoRecompensa { get; set; } = TipoRecompensaDialogo.Nenhuma;
    public int ValorRecompensa { get; set; }
    public string? ItemRecompensaNome { get; set; }
    public bool FoiUsada { get; set; }
}

public class Npc
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string Dialogo { get; set; } = string.Empty;
    public bool AjudaDisponivel { get; set; } = true;
    public string? ImagemArquivo { get; set; }
    public string? TituloOcupacao { get; set; }
    public List<OpcaoDialogo> OpcoesDialogo { get; set; } = new();

    public string? ImagemCard => !string.IsNullOrEmpty(ImagemArquivo)
        ? ImagemArquivo.Replace("img/sprites/NPC/", "img/sprites/NPC/Cards/Card_")
        : null;

    /// <summary>
    /// Retorna as opções de diálogo existentes ou gera automaticamente opções temáticas ricas.
    /// </summary>
    public List<OpcaoDialogo> ObterOpcoes()
    {
        if (OpcoesDialogo != null && OpcoesDialogo.Count > 0)
            return OpcoesDialogo;

        OpcoesDialogo = GerarOpcoesPadrao();
        return OpcoesDialogo;
    }

    private List<OpcaoDialogo> GerarOpcoesPadrao()
    {
        var lista = new List<OpcaoDialogo>
        {
            new OpcaoDialogo
            {
                Texto = "Quem é você e o que aconteceu aqui?",
                RespostaNpc = $"{Descricao} A Fenda do Mangue Invertido abriu no asfalto e a lama cósmica começou a escorrer pelas galerias pluviais. Cuidado com cada passo!",
                TipoRecompensa = TipoRecompensaDialogo.Nenhuma
            },
            new OpcaoDialogo
            {
                Texto = "Que conselho você tem contra os perigos à frente?",
                RespostaNpc = "Não deixem as aberrações cercarem seus passos. O ritmo do Recife vive em vocês: fiquem juntos e destruam as matrizes de corrupção!",
                TipoRecompensa = TipoRecompensaDialogo.XP,
                ValorRecompensa = 35,
                RecompensaTexto = "+35 XP obtido por sabedoria bairrista!"
            }
        };

        if (AjudaDisponivel)
        {
            lista.Add(new OpcaoDialogo
            {
                Texto = "Você tem suprimentos ou alguma bênção para nosso grupo?",
                RespostaNpc = "Tomem isso! É uma garrafada de ervas sagradas e reza forte. Que a força das águas limpas do Capibaribe proteja vocês!",
                TipoRecompensa = TipoRecompensaDialogo.CuraHP,
                ValorRecompensa = 30,
                RecompensaTexto = "O grupo recuperou 30 HP e renovou suas forças!"
            });
        }

        return lista;
    }
}

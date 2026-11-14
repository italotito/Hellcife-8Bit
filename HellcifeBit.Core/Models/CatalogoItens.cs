using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core.Models;

/// <summary>
/// Catálogo mestre de itens temáticos do Mangue Invertido (Níveis 1 ao 10)
/// com balanceamento D&D 5e e temática bairrista recifense, D&D, Stranger Things e Lovecraft.
/// </summary>
public static class CatalogoItens
{
    /// <summary>
    /// Cria uma arma balanceada temática do Mangue Invertido para a classe e nível especificados (1 a 10).
    /// </summary>
    public static ItemBase CriarArma(ClassePersonagem classe, int nivel)
    {
        nivel = Math.Clamp(nivel, 1, 10);

        return classe switch
        {
            ClassePersonagem.Guerreiro => CriarArmaGuerreiro(nivel),
            ClassePersonagem.Mago => CriarArmaMago(nivel),
            ClassePersonagem.Ladino => CriarArmaLadino(nivel),
            ClassePersonagem.Clerigo => CriarArmaClerigo(nivel),
            ClassePersonagem.Paladino => CriarArmaPaladino(nivel),
            ClassePersonagem.Druida => CriarArmaDruida(nivel),
            ClassePersonagem.Bardo => CriarArmaBardo(nivel),
            ClassePersonagem.Monge => CriarArmaMonge(nivel),
            ClassePersonagem.Ranger => CriarArmaRanger(nivel),
            ClassePersonagem.Feiticeiro => CriarArmaFeiticeiro(nivel),
            ClassePersonagem.Necromante => CriarArmaNecromante(nivel),
            _ => CriarArmaGuerreiro(nivel)
        };
    }

    #region Armas por Classe (Níveis 1 a 10)

    private static ItemBase CriarArmaGuerreiro(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Facão de Caranguejeiro",
            Descricao = "Lâmina pesada de ferro forjada artesanalmente para abrir carapaças nos mangues da Bacia do Pina.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 3.0m,
            Preco = 15,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Machete de Trilho da RFFSA",
            Descricao = "Forjada a partir de um dormente e trilho de trem das antigas oficinas ferroviárias de Afogados.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 3.5m,
            Preco = 45,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Espada Barroca de Olinda",
            Descricao = "Lâmina restaurada dos conflitos coloniais, encantada pelo Mago Rossi com óleo alquímico.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 3.2m,
            Preco = 120,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Montante Abissal do Ibura",
            Descricao = "Espadão maciço banhado na lama cósmica sob os morros do Ibura. Corta blindagens como papel.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 6.0m,
            Preco = 500,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Cutelo de Sucata Blindada",
            Descricao = "Lâmina brutal soldada com blindagem de guindaste e dentes de caranguejo monstro. Causa concussão pesada.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 5.5m,
            Preco = 850,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Lâmina de Aço Naval do Estelita",
            Descricao = "Forjada nos estaleiros do Cais José Estelita. Carregada eletricamente com condutores de alta-tensão.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Raio,
            Peso = 4.5m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Alabarda dos Dragões da Restauração",
            Descricao = "Arma cerimonial pesada de Pernambuco imbuída com o calor escaldante do Sol dos Arrecifes.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Fogo,
            Peso = 6.0m,
            Preco = 2200,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Glaive da Maré Negra do Tejipió",
            Descricao = "Glaive colossal impregnada do lodo necrótico e das águas profundas do Rio Tejipió corrompido.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 6.5m,
            Preco = 3500,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Machado do Mangue Voraz",
            Descricao = "Machado de duas mãos vivo, com raízes e garras de guaiamum pulsando. Exala peçonha biológica abissal.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Veneno,
            Peso = 7.0m,
            Preco = 5500,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "A Guilhotina do Juízo de Recife",
            Descricao = "Arma lendária suprema forjada no Marco Zero Invertido. Rasga o tecido da realidade entre Recife e o Vazio.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d10",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 7.5m,
            Preco = 10000,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Guerreiro-Arma-Nivel-10.png"
        },
        _ => CriarArmaGuerreiro(1)
    };

    private static ItemBase CriarArmaMago(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Cajado do Estudante de Olinda",
            Descricao = "Haste de madeira de lei entalhada com runas básicas pelos aprendizes das ladeiras históricas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 2.0m,
            Preco = 15,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Vara de Cobre Magnético",
            Descricao = "Cajado enrolado em bobinas de cobre resgatadas de transformadores. Canaliza centelhas arcanas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Raio,
            Peso = 2.5m,
            Preco = 45,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Cajado da Antena Pirata",
            Descricao = "Antena FM pirata convertida em foco mágico. Sintoniza frequências dimensionais estranhas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Raio,
            Peso = 2.2m,
            Preco = 120,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Cajado das Marés de Lodo",
            Descricao = "Cajado lendário das profundezas da bacia fluvial, que dobra as correntes de lodo e água.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 3.0m,
            Preco = 500,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Bastão do Cristal da Lagoa do Araçá",
            Descricao = "Encimado por um cristal fóssil ciano que condensa o frio sobrenatural da névoa da Lagoa.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Gelo,
            Peso = 2.8m,
            Preco = 850,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Sintetizador Arcano de Cromo",
            Descricao = "Cajado cibernético em cromo puro de Vampiro Valança. Dispara ondas trovejantes ensurdecedoras.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 3.0m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Cetro da Xilogravura Viva",
            Descricao = "Entalhado em madeira sagrada do Museu. As figuras gravadas ganham vida espectral ao redor do conjurador.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Arcano,
            Peso = 2.5m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Vara do Vórtice de Afogados",
            Descricao = "Canaliza as torrentes ácidas e o turbilhão das enchentes do Tejipió.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Acido,
            Peso = 3.2m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Bastão da Fenda Cósmica de Boa Viagem",
            Descricao = "Ponta estilhaçada que emite radiação psíquica pura vinda dos abismos marítimos do Recife.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 3.0m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "Cajado do Mangue Invertido Primordial",
            Descricao = "A relíquia máxima dos arcanistas de Hellcife. Concede controle absoluto sobre as energias arcanas da fenda.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Arcano,
            Peso = 3.5m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Mago-Arma-Nivel-10.png"
        },
        _ => CriarArmaMago(1)
    };

    private static ItemBase CriarArmaLadino(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Peixeira de Aço Batido",
            Descricao = "A lâmina tradicional dos becos recifenses. Afiada na pedra de esmeril até cortar pensamento.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d4",
            TipoDanoArma = TipoDano.Perfurante,
            Peso = 1.0m,
            Preco = 10,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Navalha da Rua da Guia",
            Descricao = "Navalha de barbeiro dobrável de alta precisão. Extremamente silenciosa e letal nas artérias.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 0.8m,
            Preco = 40,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Dente de Caranguejo Furtivo",
            Descricao = "Pinça afiada como estilete banhada em secreção cáustica de caranguejos de mangue profundo.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Veneno,
            Peso = 1.2m,
            Preco = 110,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Adaga Dente de Gabiru",
            Descricao = "Presa incisiva colossal de roedor mutante das galerias de Afogados. Penetra couros espessos.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Perfurante,
            Peso = 1.5m,
            Preco = 500,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Gilete da Névoa do Araçá",
            Descricao = "Lâmina etérea que parece desaparecer na penumbra. O corte infecta a alma do alvo com frio necrótico.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 1.0m,
            Preco = 850,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Espeto de Cobre Alta-Tensão",
            Descricao = "Ponta de para-raios miniaturizada dos guindastes do cais. Descarrega centelhas paralisantes.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Raio,
            Peso = 1.4m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Estilete do Espelho Barroco",
            Descricao = "Lâmina polida de prata barroca que reflete apenas os medos mais profundos do alvo atacado.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 1.1m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Adaga Espinha de Bagre do Tejipió",
            Descricao = "Forjada da coluna dorsal de um monstro marinho fluvial. Seu veneno necrosa carne em segundos.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Acido,
            Peso = 1.2m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Lâmina da Sombra dos Arrecifes",
            Descricao = "Adaga negra esculpida em rocha vulcânica submarina. Sussurra horrores do abismo a cada golpe furtivo.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 1.3m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "Presa do Tubarão das Trevas",
            Descricao = "Dente fossilizado do Leviatã Primordial de Boa Viagem. Uma lenda viva nas mãos de um mestre assassino.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Veneno,
            Peso = 1.5m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Ladino-Arma-Nivel-10.png"
        },
        _ => CriarArmaLadino(1)
    };

    private static ItemBase CriarArmaClerigo(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Maça de Madeira do Rosário",
            Descricao = "Maça rústica pesada com nós de madeira abençoados nas igrejas históricas do centro do Recife.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 3.5m,
            Preco = 15,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Martelo da Reza Forte",
            Descricao = "Martelo de carpinteiro sagrado consagrado com ramos de guiné e orações de Dona Mocinha.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 4.0m,
            Preco = 45,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Maça de Bronze dos Navegantes",
            Descricao = "Bronze marinho reluzente que repele espectros e afasta assombrações dos manguezais.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 4.5m,
            Preco = 120,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Maça Esmagadora de Carapaças",
            Descricao = "Cabeça de ferro maciço com cravos anti-blindagem capaz de triturar o exoesqueleto de monstros mutantes.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 5.0m,
            Preco = 500,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Mangual de Búzios Consagrados",
            Descricao = "Corrente com esfera envolta em búzios sacros de terreiro consagrados por Pai Tobias. Emite bênçãos radiantes.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 5.5m,
            Preco = 850,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Martelo da Forja de São José",
            Descricao = "Martelo colossal abençoado na histórica paróquia de São José. Incendeia hereges e corrupções do mangue.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Fogo,
            Peso = 6.0m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Cetro da Virgem do Carmo",
            Descricao = "Relíquia dourada decorada com água benta sagrada. Queima com fogo celestial qualquer presença necrótica.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 3.8m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Maça do Batismo de Afogados",
            Descricao = "Consagrada nas águas purificadas pelo terreiro de Xangô. Lava o mal do mundo através de golpes devastadores.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 5.8m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Marreta do Trovão de Xangô",
            Descricao = "Arma dos juízes dos orixás. Cada impacto soa como o trovejar da tempestade no céu do Nordeste.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 6.5m,
            Preco = 5500,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "Estandarte Solar da Purificação do Mangue",
            Descricao = "O farol divino final contra a escuridão do Mangue Invertido. Purifica áreas inteiras com glória celestial.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 6.0m,
            Preco = 10000,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Clerigo-Arma-Nivel-10.png"
        },
        _ => CriarArmaClerigo(1)
    };

    private static ItemBase CriarArmaPaladino(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Gládio de Ferro dos Lanceiros",
            Descricao = "Espada curta reforçada de guarda reta dos guardiões das pontes do Recife.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 3.0m,
            Preco = 15,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Lâmina do Sol Nascente de Olinda",
            Descricao = "Reflete os primeiros raios sobre a orla, imbuindo a ponta da espada com bênçãos de justiça.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 3.2m,
            Preco = 45,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Espada da Aliança dos Guararapes",
            Descricao = "Inspirada na resistência pernambucana histórica. Protege o portador e castiga os traidores da pátria.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 3.5m,
            Preco = 120,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Montante Abissal da Fé",
            Descricao = "Montante consagrado que expurga monstros e aberrações das galerias alagadas do Ibura.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 6.0m,
            Preco = 500,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Espada da Rosa dos Ventos",
            Descricao = "Espada bastarda que guia o guerreiro santo pelas trevas do labirinto vegetal da Lagoa do Araçá.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 4.8m,
            Preco = 850,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Montante do Farol do Recife",
            Descricao = "Ilumina as sombras do Cais Estelita com o calor escaldante de chamas santas.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Fogo,
            Peso = 6.2m,
            Preco = 1400,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Lâmina do Leão do Norte",
            Descricao = "Gládio heróico forjado com a honra imortal das revoluções de Pernambuco. Não vacila perante o terror.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 4.5m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Espadão do Santo Sepulcro da Lama",
            Descricao = "Arma abençoada para ceifar necromantes e demônios que emergem dos esgotos profundos de Afogados.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 6.5m,
            Preco = 3500,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Espada Cósmica da Redenção",
            Descricao = "Lâmina estelar dourada cintilante que estilhaça a mente de criaturas lovecraftianas do Vazio.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 5.0m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "A Justiceira do Marco Zero",
            Descricao = "A lendária espada solar de Recife. O monumento vivo que fecha portais e expulsa o Mangue Invertido.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d10",
            TipoDanoArma = TipoDano.Radiante,
            Peso = 6.5m,
            Preco = 10000,
            Requer2Maos = true,
            ImagemArquivo = "../Armas/Paladino-Arma-Nivel-10.png"
        },
        _ => CriarArmaPaladino(1)
    };

    private static ItemBase CriarArmaDruida(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Machadinha Indígena de Raiz",
            Descricao = "Lâmina afiada de pedra de rio polida e fixada com cipós a um cabo de raiz de manguezal. Tradição guerreira e rústica.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Cortante,
            Peso = 2.2m,
            Preco = 15,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Cajado de Raiz de Mangue",
            Descricao = "Bordão feito de rizóforo de mangue-vermelho ainda entrelaçado com lodo fértil e cristal de quartzo canalizador.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 2.5m,
            Preco = 45,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Cajado de Raiz com Flores de Vitória-Régia",
            Descricao = "Cajado retorcido de madeira de siribeira adornado com flores vivas de vitória-régia que destilam névoas espirituais e esporos mágicos.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Acido,
            Peso = 2.8m,
            Preco = 120,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Cetro da Raiz Primordial",
            Descricao = "Cetro sagrado tecido por raízes cósmicas do Mangue Invertido que abraçam um orbe de pura energia elemental e ancestral.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 3.5m,
            Preco = 500,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Cajado da Flor de Vitórias-Régias Sombrias",
            Descricao = "Pétalas sombrias da Lagoa do Araçá que destilam venenos alucinógenos sobre os inimigos.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Acido,
            Peso = 3.0m,
            Preco = 850,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Bastão Eletrostático das Águas Doces",
            Descricao = "Feito com espinho dorsal de poraquê do Rio Capibaribe. Descarrega relâmpagos ao atingir alvos molhados.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Raio,
            Peso = 2.8m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Foice de Chifre de Boi da Noite",
            Descricao = "Arma druídica cerimonial do Bumba Meu Boi espectral. Rasga a carne com a fúria da terra ancestral.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Veneno,
            Peso = 2.5m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Bordão das Marés do Tejipió",
            Descricao = "Comanda as águas geladas da maré cheia e do pântano urbano de Afogados.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Gelo,
            Peso = 3.2m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Cajado do Guardião do Arrecife Abissal",
            Descricao = "Formado por coral vivo infectado pelo Mangue Invertido. Protege o círculo da vida contra as aberrações cósmicas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Veneno,
            Peso = 3.5m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "Coração Vivo da Raiz Primordial",
            Descricao = "O núcleo senciente de toda a vegetação de Pernambuco. Transmuta o ambiente e esmaga o mal com a mãe natureza.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Acido,
            Peso = 4.0m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Druida-Arma-Nivel-10.png"
        },
        _ => CriarArmaDruida(1)
    };

    private static ItemBase CriarArmaBardo(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Flauta Doce do Capibaribe",
            Descricao = "Flauta artesanal de bambu que emite melodias melancólicas sobre as pontes da cidade.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d4",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 1.0m,
            Preco = 15,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Cavaquinho de Cedro Sonoro",
            Descricao = "Instrumento de cordas de aço com acústica potente, ótimo para acordes que desestabilizam o equilíbrio dos monstros.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 2.0m,
            Preco = 45,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Pandeiro do Maracatu Sombrio",
            Descricao = "Pandeiro com platinelas de bronze e pele de cabra tratada em óleo místico. Emite ondas sonoras cortantes.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 1.8m,
            Preco = 120,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Flauta do Eco Sombrio",
            Descricao = "Flauta de osso de peixe colossal que reverbera os sussurros do outro lado nas ladeiras do Ibura.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 2.0m,
            Preco = 500,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Alfaia do Trovão de Baque Virado",
            Descricao = "Tambor de maracatu colossal. Cada batida no couro ribomba como um trovão ancestral sobre a Lagoa do Araçá.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 4.5m,
            Preco = 850,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Guitarra Distorcida Manguebeat",
            Descricao = "Guitarra elétrica artesanal ligada em pedais de fuzz abissais. Riffs ensurdecedores de Zé Corisco no Cais.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 4.0m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Trombone de Prata das Ruas de Frevo",
            Descricao = "Instrumento de sopro brilhante resgatado das orquestras de frevo. Dispara rajadas sônicas devastadoras.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 3.5m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Rabeca Espectral dos Afogados",
            Descricao = "Feita com madeira afundada há cem anos nas cheias de Afogados. Emite notas que desestruturam a matéria.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 2.5m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Alfaia Quântica do Caos Rítmico",
            Descricao = "Tambor de couro cósmico que altera a passagem do tempo e desintegra a mente dos servos do Vazio.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 5.0m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "O Acorde do Fim do Mundo (Relíquia de Chico)",
            Descricao = "A guitarra suprema do Manguebeat. Um único riff fecha fendas temporais e liberta Recife do caos dimensional.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 4.5m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Bardo-Arma-Nivel-10.png"
        },
        _ => CriarArmaBardo(1)
    };

    private static ItemBase CriarArmaMonge(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Bastão de Cana-de-Açúcar Seca",
            Descricao = "Haste fibrosa endurecida e tratada, usada pelos capoeiristas e lutadores de rua do cais.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 2.0m,
            Preco = 10,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Soqueira de Couro e Chumbo",
            Descricao = "Luvas sem dedos reforçadas com lâminas de chumbo para socos secos e fulminantes nas vielas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 1.2m,
            Preco = 40,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Bastão de Trilha Férrea",
            Descricao = "Barra de aço balanceada retirada das antigas linhas do bonde elétrico de Olinda e Recife.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 2.8m,
            Preco = 110,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Soqueiras de Quitina do Ibura",
            Descricao = "Exoesqueleto reforçado de caranguejos gigantes acoplado às articulações dos nós dos dedos.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 1.8m,
            Preco = 500,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Nunchaku de Correntes Portuárias",
            Descricao = "Dois bastões curtos unidos por elos de aço naval forjado a fogo nos armazéns do porto.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Trovao,
            Peso = 2.2m,
            Preco = 850,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Manoplas Hidráulicas da Estação",
            Descricao = "Pistões a vapor e condutores elétricos que multiplicam a força do golpe monástico por dez.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Raio,
            Peso = 3.0m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Soqueira de Casco de Tartaruga-do-Mar",
            Descricao = "Carapaça ancestral polida e encantada. Converte a energia cinética do inimigo em pura força de impacto.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Forca,
            Peso = 1.6m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Bastão de Madeira de Naufrágio",
            Descricao = "Bordão extraído da quilha de um galeão naufragado nos arrecifes. Frio e resistente como gelo eterno.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Gelo,
            Peso = 2.6m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Garras de Caranguejo Monstro Abissal",
            Descricao = "Pinças titânicas do fundo da Fenda que retalham a matéria física e a estabilidade mental dos inimigos.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 2.5m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "Manoplas do Punho Cósmico do Capibaribe",
            Descricao = "O segredo marcial do fluxo dos rios recifenses. Golpes que vibram na frequência exata para banir aberrações.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Forca,
            Peso = 2.8m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Monge-Arma-Nivel-10.png"
        },
        _ => CriarArmaMonge(1)
    };

    private static ItemBase CriarArmaRanger(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Arco Curto de Tala de Palmeira",
            Descricao = "Arco flexível entalhado em tala de dendezeiro com corda de fibra vegetal encerada.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Perfurante,
            EhArmaDeDistancia = true,
            AlcanceCurto = 80,
            AlcanceLongo = 320,
            Peso = 2.0m,
            Preco = 15,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Arco Composto dos Manguezais",
            Descricao = "Lâminas de madeira de lei e tendão de peixe boi que garantem precisão letal nas várzeas e lamaçais.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Perfurante,
            EhArmaDeDistancia = true,
            AlcanceCurto = 150,
            AlcanceLongo = 600,
            Peso = 2.5m,
            Preco = 45,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Balestra de Arpão de Pesca",
            Descricao = "Besta compacta modificada com carretilha para disparar arpões com poder de perfuração devastador.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Perfurante,
            EhArmaDeDistancia = true,
            AlcanceCurto = 100,
            AlcanceLongo = 400,
            Peso = 3.5m,
            Preco = 120,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Arco do Caçador de Mangue",
            Descricao = "O temido arco longo dos batedores do Ibura, capaz de derrubar gabirus gigantes com um único disparo.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d12",
            TipoDanoArma = TipoDano.Perfurante,
            EhArmaDeDistancia = true,
            AlcanceCurto = 150,
            AlcanceLongo = 600,
            Peso = 3.0m,
            Preco = 500,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Arco Longo da Coruja das Trevas",
            Descricao = "Arco silencioso da Lagoa do Araçá. Suas flechas são revestidas com seiva corrosiva ácida.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Acido,
            EhArmaDeDistancia = true,
            AlcanceCurto = 150,
            AlcanceLongo = 600,
            Peso = 2.8m,
            Preco = 850,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Besta Pesada Mecatrônica do Cais",
            Descricao = "Engrenagens de bronze e molas de aço naval do Estelita para disparos com poder de perfuração elétrico.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d12",
            TipoDanoArma = TipoDano.Raio,
            EhArmaDeDistancia = true,
            AlcanceCurto = 120,
            AlcanceLongo = 480,
            Peso = 5.0m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Arco dos Ventos Uivantes de Olinda",
            Descricao = "Encantado com a brisa oceânica do Alto da Sé. As flechas ganham velocidade hipersônica no ar.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Perfurante,
            EhArmaDeDistancia = true,
            AlcanceCurto = 180,
            AlcanceLongo = 700,
            Peso = 2.6m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Balestra Lança-Arpão de Leviatã",
            Descricao = "Arma pesada de Afogados feita para arpoar monstros fluviais sob as cheias do Tejipió.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d12",
            TipoDanoArma = TipoDano.Gelo,
            EhArmaDeDistancia = true,
            AlcanceCurto = 120,
            AlcanceLongo = 500,
            Peso = 5.5m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Arco de Tendão de Caranguejo Cósmico",
            Descricao = "Fibras de criatura abissal retorcidas em arco. Flechas perfuram armaduras físicas e a sanidade do inimigo.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Psiquico,
            EhArmaDeDistancia = true,
            AlcanceCurto = 160,
            AlcanceLongo = 650,
            Peso = 3.2m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "O Atirador do Véu Invertido",
            Descricao = "O arco mítico que dispara através das dobras da realidade. Nenhuma assombração em Recife escapa da sua mira.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d10",
            TipoDanoArma = TipoDano.Perfurante,
            EhArmaDeDistancia = true,
            AlcanceCurto = 200,
            AlcanceLongo = 800,
            Peso = 3.5m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Ranger-Arma-Nivel-10.png"
        },
        _ => CriarArmaRanger(1)
    };

    private static ItemBase CriarArmaFeiticeiro(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Tomo Arcano de Fórmulas de Rua",
            Descricao = "Caderno surrado com feitiços populares, rezas em rima e anotações sobre as assombrações do Recife.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 1.5m,
            Preco = 15,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Orbe de Vidro de Lamparina Antiga",
            Descricao = "Bulbo de vidro que contém uma chama alquímica perpétua das noites de vigília de Olinda.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Fogo,
            Peso = 1.8m,
            Preco = 45,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-2.png"
        },
        3 => new ItemBase
        {
            Nome = "Amuleto de Plasma de Névoa",
            Descricao = "Cristal que armazena a névoa ácida dos pântanos e projeta rajadas arcanas cáusticas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d6",
            TipoDanoArma = TipoDano.Acido,
            Peso = 1.2m,
            Preco = 120,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-3.png"
        },
        4 => new ItemBase
        {
            Nome = "Cajado das Marés de Sangue",
            Descricao = "Cajado pulsante que reage ao calor vital e amplia o poder de destruição nos morros do Ibura.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Concussao,
            Peso = 2.5m,
            Preco = 500,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-4.png"
        },
        5 => new ItemBase
        {
            Nome = "Tomo de Xilogravuras Proibidas",
            Descricao = "Encadernação em couro com xilogravuras de monstros da Lagoa do Araçá. Dispara fogo arcano de suas páginas.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Fogo,
            Peso = 2.0m,
            Preco = 850,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-5.png"
        },
        6 => new ItemBase
        {
            Nome = "Bobina de Cromo Ressonante",
            Descricao = "Bobina tesla portátil de alta frequência criada no Cais Estelita. Converte a energia dos trilhos em raios cósmicos.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Raio,
            Peso = 2.8m,
            Preco = 1400,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-6.png"
        },
        7 => new ItemBase
        {
            Nome = "Cetro do Fogo-Fátuo dos Canaviais",
            Descricao = "Cetro que canaliza as almas penadas e chamas fantasmagóricas dos canaviais da zona da mata pernambucana.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 2.2m,
            Preco = 2200,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-7.png"
        },
        8 => new ItemBase
        {
            Nome = "Tomo da Inundação Eterna",
            Descricao = "Grimório ensopado que nunca seca, transbordando feitiços aquáticos e lodo necrótico de Afogados.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10",
            TipoDanoArma = TipoDano.Acido,
            Peso = 2.6m,
            Preco = 3500,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-8.png"
        },
        9 => new ItemBase
        {
            Nome = "Relíquia do Olho do Vazio",
            Descricao = "Artefato que abriga uma pupila cósmica pulsante, sussurrando os mistérios do Mangue Invertido.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d6",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 2.0m,
            Preco = 5500,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-9.png"
        },
        10 => new ItemBase
        {
            Nome = "O Tomo do Apocalipse Manguebeat",
            Descricao = "O grimório final do Recife sobrenatural. Suas páginas rasgam o tecido de espaço-tempo entre as dimensões.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8",
            TipoDanoArma = TipoDano.Psiquico,
            Peso = 2.5m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Feiticeiro-Arma-Nivel-10.png"
        },
        _ => CriarArmaFeiticeiro(1)
    };

    private static ItemBase CriarArmaNecromante(int nivel) => nivel switch
    {
        1 => new ItemBase
        {
            Nome = "Foice de Ossos do Pina",
            Descricao = "Foice curvada esculpida a partir de ossadas profanadas da Bacia do Pina, envolta em energia necrótica.",
            Tipo = TipoItem.Arma,
            DadoDano = "1d10+3",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 2.0m,
            Preco = 50,
            ImagemArquivo = "../Armas/Necromante-Arma-Nivel-1.png"
        },
        2 => new ItemBase
        {
            Nome = "Foice Espectral de Santo Amaro",
            Descricao = "Lâmina gélida que corta entre os mundos dos vivos e dos mortos, drenando o vigor inimigo.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d8+4",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 2.2m,
            Preco = 200,
            ImagemArquivo = "../Armas/Foice_Necromante_Nivel2.png"
        },
        3 => new ItemBase
        {
            Nome = "Cajado das Almas do Capibaribe",
            Descricao = "Cajado de madeira escura com crânio fossilizado que canaliza os lamentos dos afogados.",
            Tipo = TipoItem.Arma,
            DadoDano = "2d10+5",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 2.5m,
            Preco = 800,
            ImagemArquivo = "../Armas/Foice_Necromante_Nivel3.png"
        },
        4 => new ItemBase
        {
            Nome = "Foice Ceifadora do Mangue Maldito",
            Descricao = "Arma cerimonial das profundezas do manguezal oculto, capaz de colher espíritos instantaneamente.",
            Tipo = TipoItem.Arma,
            DadoDano = "3d10+6",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 2.5m,
            Preco = 2500,
            ImagemArquivo = "../Armas/Foice_Necromante_Nivel4.png"
        },
        _ => new ItemBase
        {
            Nome = "Ceifador Supremo de Hellcife",
            Descricao = "A foice lendária do arauto da morte de Hellcife, rasgando o tecido da realidade com poder absoluto.",
            Tipo = TipoItem.Arma,
            DadoDano = "4d12+8",
            TipoDanoArma = TipoDano.Necrotico,
            Peso = 3.0m,
            Preco = 10000,
            ImagemArquivo = "../Armas/Foice_Necromante_Nivel5.png"
        }
    };

    #endregion

    #region Armaduras por Classe e Nível (1 a 10)

    /// <summary>
    /// Cria uma armadura apropriada para a classe e nível especificados (1 a 10).
    /// </summary>
    public static ItemBase CriarArmadura(ClassePersonagem classe, int nivel)
    {
        nivel = Math.Clamp(nivel, 1, 10);

        return classe switch
        {
            ClassePersonagem.Guerreiro or ClassePersonagem.Paladino => CriarArmaduraPesada(nivel),
            ClassePersonagem.Clerigo or ClassePersonagem.Druida => CriarArmaduraMedia(nivel),
            ClassePersonagem.Ladino or ClassePersonagem.Bardo or ClassePersonagem.Ranger or ClassePersonagem.Monge => CriarArmaduraLeve(nivel),
            ClassePersonagem.Necromante => CriarMantoNecromanteOuArcano(nivel),
            ClassePersonagem.Mago or ClassePersonagem.Feiticeiro => CriarMantoArcano(nivel),
            _ => CriarArmaduraMedia(nivel)
        };
    }

    public static ItemBase CriarArmaduraPesada(int nivel)
    {
        if (nivel <= 2)
            return new ItemBase { Nome = "Cota de Malha de Sucata da Oficina", Descricao = "Placas de ferro e malha de correntes montadas em oficinas do Ibura.", Tipo = TipoItem.Armadura, BonusCA = 16, ForcaMinima = 13, ImpoePenalidade = true, Peso = 25m, Preco = 75, ImagemArquivo = "../Armaduras/Armadura-Pesada-Nivel-1.png" };
        if (nivel <= 4)
            return new ItemBase { Nome = "Placas de Ferroviário Reforçadas", Descricao = "Blindagem espessa feita de dormentes de trem e peças da RFFSA.", Tipo = TipoItem.Armadura, BonusCA = 17, ForcaMinima = 15, ImpoePenalidade = true, Peso = 28m, Preco = 300, ImagemArquivo = "../Armaduras/Armadura-Pesada-Nivel-3.png" };
        if (nivel <= 6)
            return new ItemBase { Nome = "Armadura de Aço Naval dos Estaleiros", Descricao = "Chapas tratadas contra corrosão salina do Cais Estelita.", Tipo = TipoItem.Armadura, BonusCA = 18, ForcaMinima = 15, ImpoePenalidade = true, Peso = 30m, Preco = 1200, ImagemArquivo = "../Armaduras/Armadura-Pesada-Nivel-5.png" };
        if (nivel <= 8)
            return new ItemBase { Nome = "Armadura do Cavaleiro do Sol de Olinda", Descricao = "Armadura de placas completas abençoada no Alto da Sé.", Tipo = TipoItem.Armadura, BonusCA = 19, ForcaMinima = 16, ImpoePenalidade = true, Peso = 32m, Preco = 3000, ImagemArquivo = "../Armaduras/Armadura-Pesada-Nivel-7.png" };
        
        return new ItemBase { Nome = "Armadura Titânica do Leviatã de Ferro", Descricao = "Blindagem lendária forjada no Marco Zero Invertido, inquebrável contra monstros cósmicos.", Tipo = TipoItem.Armadura, BonusCA = 20, ForcaMinima = 17, ImpoePenalidade = false, Peso = 35m, Preco = 8000, ImagemArquivo = "../Armaduras/Armadura-Pesada-Nivel-10.png" };
    }

    public static ItemBase CriarArmaduraMedia(int nivel)
    {
        if (nivel <= 2)
            return new ItemBase { Nome = "Gibão de Peles dos Alagados", Descricao = "Couro curtido com ceras de mangue para não encharcar na lama.", Tipo = TipoItem.Armadura, BonusCA = 12, LimiteDestreza = 2, Peso = 12m, Preco = 45, ImagemArquivo = "../Armaduras/Armadura-Media-Nivel-1.png" };
        if (nivel <= 4)
            return new ItemBase { Nome = "Peitoral de Carapaça de Guaiamum", Descricao = "Placas de quitina polidas que oferecem proteção rígida e flexibilidade.", Tipo = TipoItem.Armadura, BonusCA = 14, LimiteDestreza = 2, Peso = 14m, Preco = 250, ImagemArquivo = "../Armaduras/Armadura-Media-Nivel-3.png" };
        if (nivel <= 6)
            return new ItemBase { Nome = "Armadura de Escamas de Bagre Gigante", Descricao = "Escamas imbricadas hidrodinâmicas retiradas dos monstros da bacia do Tejipió.", Tipo = TipoItem.Armadura, BonusCA = 15, LimiteDestreza = 2, Peso = 15m, Preco = 900, ImagemArquivo = "../Armaduras/Armadura-Media-Nivel-5.png" };
        if (nivel <= 8)
            return new ItemBase { Nome = "Peitoral de Bronze e Cedro Sagrado", Descricao = "Trabalho esculpido por artesãos de Olinda com incrustações protetoras.", Tipo = TipoItem.Armadura, BonusCA = 16, LimiteDestreza = 2, Peso = 16m, Preco = 2400, ImagemArquivo = "../Armaduras/Armadura-Media-Nivel-7.png" };

        return new ItemBase { Nome = "Armadura de Quitina Abissal da Fenda", Descricao = "Armadura lendária criada com o exoesqueleto das maiores criaturas do Vazio de Recife.", Tipo = TipoItem.Armadura, BonusCA = 17, LimiteDestreza = 2, Peso = 16m, Preco = 7000, ImagemArquivo = "../Armaduras/Armadura-Media-Nivel-10.png" };
    }

    public static ItemBase CriarArmaduraLeve(int nivel)
    {
        if (nivel <= 2)
            return new ItemBase { Nome = "Camisa de Algodão Cru Reforçado", Descricao = "Tecido grosso com forro de couro batido para agilidade nos becos.", Tipo = TipoItem.Armadura, BonusCA = 11, LimiteDestreza = null, Peso = 5m, Preco = 20, ImagemArquivo = "../Armaduras/Armadura-Leve-Nivel-1.png" };
        if (nivel <= 4)
            return new ItemBase { Nome = "Colete de Couro de Bode de Feira", Descricao = "Couro de caprino resistente e flexível popular nas feiras livres de Afogados.", Tipo = TipoItem.Armadura, BonusCA = 12, LimiteDestreza = null, Peso = 6m, Preco = 150, ImagemArquivo = "../Armaduras/Armadura-Leve-Nivel-3.png" };
        if (nivel <= 6)
            return new ItemBase { Nome = "Gibão de Couro de Jacaré do Capibaribe", Descricao = "Couro impermeável que repele cortes superficiais e ácidos das marés.", Tipo = TipoItem.Armadura, BonusCA = 13, LimiteDestreza = null, Peso = 7m, Preco = 600, ImagemArquivo = "../Armaduras/Armadura-Leve-Nivel-5.png" };
        if (nivel <= 8)
            return new ItemBase { Nome = "Traje de Seda Noturna dos Passistas", Descricao = "Tecido encantado que se funde às sombras durante movimentos rápidos.", Tipo = TipoItem.Armadura, BonusCA = 14, LimiteDestreza = null, Peso = 5m, Preco = 1800, ImagemArquivo = "../Armaduras/Armadura-Leve-Nivel-7.png" };

        return new ItemBase { Nome = "Manto das Sombras do Marco Zero", Descricao = "Tecido primordial confeccionado com a própria escuridão do Mangue Invertido.", Tipo = TipoItem.Armadura, BonusCA = 15, LimiteDestreza = null, Peso = 4m, Preco = 6000, ImagemArquivo = "../Armaduras/Armadura-Leve-Nivel-10.png" };
    }

    public static ItemBase CriarMantoNecromanteOuArcano(int nivel)
    {
        if (nivel <= 3)
            return new ItemBase { Nome = "Manto do Senhor das Trevas", Descricao = "Manto sombrio com runas espectrais que pulsam com a energia dos mortos.", Tipo = TipoItem.Armadura, BonusCA = 14, LimiteDestreza = null, Peso = 2.5m, Preco = 100, ImagemArquivo = "../Armaduras/Manto_Necromante_Nivel1.png" };
        
        return new ItemBase { Nome = "Vestes Eternas da Morte de Hellcife", Descricao = "Tecido etéreo forjado com as almas perdidas da Bacia do Pina.", Tipo = TipoItem.Armadura, BonusCA = 18, LimiteDestreza = null, Peso = 2m, Preco = 5000, ImagemArquivo = "../Armaduras/Manto_Necromante_Nivel4.png" };
    }

    public static ItemBase CriarMantoArcano(int nivel)
    {
        if (nivel <= 2)
            return new ItemBase { Nome = "Manto do Alquimista Aprendiz", Descricao = "Túnica com bolsos para componentes e proteção básica contra faíscas.", Tipo = TipoItem.Armadura, BonusCA = 10, LimiteDestreza = null, Peso = 3m, Preco = 25, ImagemArquivo = "../Armaduras/Manto-Arcano-Nivel-1.png" };
        if (nivel <= 4)
            return new ItemBase { Nome = "Túnica de Linho dos Manguezais", Descricao = "Linho banhado em infusões aromáticas que aumentam a concentração mágica.", Tipo = TipoItem.Armadura, BonusCA = 11, LimiteDestreza = null, Peso = 3.5m, Preco = 180, ImagemArquivo = "../Armaduras/Manto-Arcano-Nivel-3.png" };
        if (nivel <= 6)
            return new ItemBase { Nome = "Manto de Névoa Ciana do Araçá", Descricao = "Gira como vapor luminoso, desviando projéteis e feitiços hostis.", Tipo = TipoItem.Armadura, BonusCA = 12, LimiteDestreza = null, Peso = 3m, Preco = 750, ImagemArquivo = "../Armaduras/Manto-Arcano-Nivel-5.png" };
        if (nivel <= 8)
            return new ItemBase { Nome = "Vestes de Seda Estelar da Torre Malakoff", Descricao = "Bordadas sob as cartas astrais do observatório histórico do Recife.", Tipo = TipoItem.Armadura, BonusCA = 13, LimiteDestreza = null, Peso = 2.5m, Preco = 2000, ImagemArquivo = "../Armaduras/Manto-Arcano-Nivel-7.png" };

        return new ItemBase { Nome = "Túnica do Mago Supremo do Mangue Invertido", Descricao = "A vestimenta cósmica dos mestres arcanos que dominaram a fronteira entre as realidades.", Tipo = TipoItem.Armadura, BonusCA = 14, LimiteDestreza = null, Peso = 2m, Preco = 7500, ImagemArquivo = "../Armaduras/Manto-Arcano-Nivel-10.png" };
    }

    #endregion

    #region Acessórios e Consumíveis do Mangue Invertido (1 a 10)

    public static ItemBase CriarAcessorio(int nivel) => nivel switch
    {
        1 => new ItemBase { Nome = "Patuá de Arruda e Sal Grosso", Descricao = "Acessório: protege contra olhares invejosos e dá +1 em salvaguardas contra medo.", Tipo = TipoItem.Acessorio, Peso = 0.1m, Preco = 30, ImagemArquivo = "Patua-Arruda.png" },
        2 => new ItemBase { Nome = "Anel de Cobre Torcido", Descricao = "Acessório: drena eletricidade estática concedendo +1 em Iniciativa.", Tipo = TipoItem.Acessorio, Peso = 0.1m, Preco = 70, ImagemArquivo = "Anel-Cobre.png" },
        3 or 4 => new ItemBase { Nome = "Óculos Escuros do Manguebeat", Descricao = "Acessório: +2 em RAC (Sabedoria/Inteligência) e imunidade a cegueira.", Tipo = TipoItem.Acessorio, Peso = 0.2m, Preco = 300, ImagemArquivo = "OculosManguebeat.png" },
        5 => new ItemBase { Nome = "Colar de Búzios dos Orixás", Descricao = "Acessório consagrado: concede +5 pontos de Vida Máxima permanente enquanto equipado.", Tipo = TipoItem.Acessorio, Peso = 0.3m, Preco = 600, ImagemArquivo = "Colar-Buzios.png" },
        6 => new ItemBase { Nome = "Amuleto da Turbina Portuária", Descricao = "Acessório: concede +1 na CA e resistência a dano de Trovão e Concussão.", Tipo = TipoItem.Acessorio, Peso = 0.5m, Preco = 1200, ImagemArquivo = "Amuleto-Turbina.png" },
        7 => new ItemBase { Nome = "Estandarte em Miniatura do Galo", Descricao = "Acessório: concede +2 em Carisma e inspira aliados em combate.", Tipo = TipoItem.Acessorio, Peso = 0.4m, Preco = 2000, ImagemArquivo = "Galo-Miniatura.png" },
        8 => new ItemBase { Nome = "Fragmento de Cromo da Fenda", Descricao = "Acessório: ressoa com frequências dimensionais, aumentando todo dano mágico em +2.", Tipo = TipoItem.Acessorio, Peso = 0.2m, Preco = 3200, ImagemArquivo = "Fragmento-Cromo.png" },
        9 => new ItemBase { Nome = "Olho do Caranguejo Cósmico", Descricao = "Acessório: visão irrestrita através de ilusões e escuridão mágica total.", Tipo = TipoItem.Acessorio, Peso = 0.3m, Preco = 5000, ImagemArquivo = "Olho-Caranguejo.png" },
        10 => new ItemBase { Nome = "Relíquia do Marco Zero do Recife", Descricao = "Acessório supremo: canaliza a alma da cidade. Permite realizar uma ação adicional por combate.", Tipo = TipoItem.Acessorio, Peso = 0.5m, Preco = 10000, ImagemArquivo = "Reliquia-Marco-Zero.png" },
        _ => CriarAcessorio(1)
    };

    public static ItemBase CriarPocaoVidaGrande() => new ItemBase
    {
        Nome = "Poção de Vida Maior",
        Descricao = "Restaura 4d4+4 pontos de vida.",
        Tipo = TipoItem.Pocao,
        Peso = 0.5m,
        Preco = 120,
        ImagemArquivo = "Pocao-Vida-Grande.png"
    };

    public static ItemBase CriarGarrafadaRezadeira() => new ItemBase
    {
        Nome = "Garrafada Sagrada das Rezadeiras",
        Descricao = "Garrafada com raízes do mangue e ervas sagradas. Recupera 75 HP e remove venenos e cegueira.",
        Tipo = TipoItem.Pocao,
        Peso = 0.8m,
        Preco = 250,
        ImagemArquivo = "Garrafada-Rezadeira.png"
    };

    public static ItemBase CriarElixirCapibaribe() => new ItemBase
    {
        Nome = "Elixir das Águas Profundas do Capibaribe",
        Descricao = "Elixir místico abissal que restaura 100 HP e concede 20 HP temporário.",
        Tipo = TipoItem.Pocao,
        Peso = 1.0m,
        Preco = 500,
        ImagemArquivo = "Elixir-Capibaribe.png"
    };

    public static ItemBase CriarCachacaAlquimia() => new ItemBase
    {
        Nome = "Dose de Cachaça da Alquimia",
        Descricao = "Consumível: concede +2 em testes de Força e Dano por 3 turnos, com aroma inconfundível de cana.",
        Tipo = TipoItem.Pocao,
        Peso = 0.4m,
        Preco = 80,
        ImagemArquivo = "Cachaca-Alquimia.png"
    };

    #endregion

    /// <summary>
    /// Retorna todos os itens do jogo disponíveis no catálogo para buscas, lojas e inventários.
    /// </summary>
    public static List<ItemBase> TodosOsItens()
    {
        var lista = new List<ItemBase>();

        // Armas (10 classes * 10 níveis = 100 armas)
        foreach (ClassePersonagem classe in Enum.GetValues<ClassePersonagem>())
        {
            for (int lvl = 1; lvl <= 10; lvl++)
            {
                lista.Add(CriarArma(classe, lvl));
            }
        }

        // Armaduras (4 tipos * 5 tiers = 20 armaduras)
        for (int lvl = 1; lvl <= 10; lvl += 2)
        {
            lista.Add(CriarArmaduraPesada(lvl));
            lista.Add(CriarArmaduraMedia(lvl));
            lista.Add(CriarArmaduraLeve(lvl));
            lista.Add(CriarMantoArcano(lvl));
        }

        // Acessórios (10 níveis)
        for (int lvl = 1; lvl <= 10; lvl++)
        {
            lista.Add(CriarAcessorio(lvl));
        }

        // Consumíveis e Poções
        lista.Add(ItemBase.CriarPocaoCura());
        lista.Add(CriarPocaoVidaGrande());
        lista.Add(ItemBase.CriarCaldoCanaMutante());
        lista.Add(CriarGarrafadaRezadeira());
        lista.Add(CriarElixirCapibaribe());
        lista.Add(CriarCachacaAlquimia());

        return lista;
    }

    /// <summary>
    /// Busca um item no catálogo por nome aproximado ou exato.
    /// </summary>
    public static ItemBase? BuscarPorNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return null;
        var todos = TodosOsItens();
        return todos.FirstOrDefault(i => i.Nome.Equals(nome, StringComparison.OrdinalIgnoreCase))
            ?? todos.FirstOrDefault(i => i.Nome.Contains(nome, StringComparison.OrdinalIgnoreCase));
    }
}

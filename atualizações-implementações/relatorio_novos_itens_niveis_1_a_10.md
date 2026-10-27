# Relatório de Expansão: Novos Itens do Nível 1 ao 10 (Mangue Invertido)

> **Hellcife-8Bit** — RPG Retro 8-bit ambientado no Recife com temáticas de D&D 5e, Stranger Things, Manguebeat e horror cósmico Lovecraftiano.

---

## 1. Resumo Executivo
Nesta etapa foram desenvolvidos e integrados:
1. **100 Armas de Classe (Níveis 1 a 10 para todas as 10 classes):**
   - Guerreiro, Mago, Ladino, Clérigo, Paladino, Druida, Bardo, Monge, Ranger e Feiticeiro.
   - Cada arma possui dano balanceado progressivo de D&D 5e, tipos de dano temáticos (Cortante, Perfurante, Concussão, Raio, Fogo, Gelo, Ácido, Veneno, Radiante, Trovão, Psíquico e Arcano) e descrições profundas enraizadas na mitologia e bairros recifenses.
2. **20 Armaduras por Tiers (Níveis 1 a 10):**
   - Armaduras Leves, Médias, Pesadas e Mantos Arcanos, com escalonamento de Classe de Armadura (CA 10 a 20), restrições de Destreza/Força e penalidades realistas.
3. **10 Acessórios Mágicos de Nível 1 a 10:**
   - Patuás, anéis de cobre, óculos escuros de manguebeat, amuletos portuários, colares de búzios, estandarte do Galo da Madrugada e a Relíquia do Marco Zero.
4. **Novos Consumíveis e Poções do Recife:**
   - *Poção de Vida Maior* (4d4+4), *Garrafada Sagrada das Rezadeiras* (75 HP + cura veneno/cegueira), *Elixir do Capibaribe* (100 HP + 20 HP temporário) e *Dose de Cachaça da Alquimia* (+15 HP temporário e bônus de combate).
5. **Todas as Novas Artes de Ícones Geradas em Pixel Art 8-bit Retro:**
   - 101 ícones em `wwwroot/img/Armas/`
   - 20 ícones em `wwwroot/img/Armaduras/`
   - 17 ícones em `wwwroot/img/Itens/`
   - Todos renderizados com paletas vibrantes de 8-bit/16-bit e contornos pixelados nítidos (`image-rendering: pixelated`).
6. **Compilação e Testes Unitários:**
   - Solução compilada com **0 Erros**.
   - **82 de 82 testes unitários aprovados (100%)**, incluindo a nova suíte [`CatalogoItensTests`](file:///c:/Users/Italo%20Rodrigues/Documents/GitHub/Hellcife-8Bit/HellcifeBit.Core/Tests/CoreTests.cs#L839-L913).

---

## 2. Tabela de Armas por Classe e Nível (1 a 10)

| Classe | Nível | Nome da Arma | Dado de Dano | Tipo de Dano | Arquivo de Ícone |
| :--- | :---: | :--- | :---: | :---: | :--- |
| **Guerreiro** | 1 | Facão de Caranguejeiro | 1d8 | Cortante | `../Armas/EspadaGuerreiro-nivel-1.png` |
| **Guerreiro** | 2 | Machete de Trilho da RFFSA | 1d8 | Cortante | `../Armas/Guerreiro-Arma-Nivel-2.png` |
| **Guerreiro** | 3 | Espada Barroca de Olinda | 1d8 | Cortante | `../Armas/Guerreiro-Arma-Nivel-3.png` |
| **Guerreiro** | 4 | Montante Abissal do Ibura | 2d6 | Cortante | `../Armas/Guerreiro-Arma-Nivel-4.png` |
| **Guerreiro** | 5 | Cutelo de Sucata Blindada | 2d6 | Cortante | `../Armas/Guerreiro-Arma-Nivel-5.png` |
| **Guerreiro** | 6 | Lâmina de Aço Naval do Estelita | 2d6 | Raio | `../Armas/Guerreiro-Arma-Nivel-6.png` |
| **Guerreiro** | 7 | Alabarda dos Dragões da Restauração | 1d10 | Fogo | `../Armas/Guerreiro-Arma-Nivel-7.png` |
| **Guerreiro** | 8 | Glaive da Maré Negra do Tejipió | 2d6 | Necrótico | `../Armas/Guerreiro-Arma-Nivel-8.png` |
| **Guerreiro** | 9 | Machado do Mangue Voraz | 2d8 | Veneno | `../Armas/Guerreiro-Arma-Nivel-9.png` |
| **Guerreiro** | 10 | A Guilhotina do Juízo de Recife | 2d10 | Psíquico | `../Armas/Guerreiro-Arma-Nivel-10.png` |
| **Mago** | 1 | Cajado do Estudante de Olinda | 1d6 | Concussão | `../Armas/CajadoMago-nivel-1.png` |
| **Mago** | 2 | Vara de Cobre Magnético | 1d6 | Raio | `../Armas/Mago-Arma-Nivel-2.png` |
| **Mago** | 3 | Cajado da Antena Pirata | 1d6 | Raio | `../Armas/Mago-Arma-Nivel-3.png` |
| **Mago** | 4 | Cajado das Marés de Lodo | 1d10 | Concussão | `../Armas/Mago-Arma-Nivel-4.png` |
| **Mago** | 5 | Bastão do Cristal da Lagoa do Araçá | 1d8 | Gelo | `../Armas/Mago-Arma-Nivel-5.png` |
| **Mago** | 6 | Sintetizador Arcano de Cromo | 1d8 | Trovão | `../Armas/Mago-Arma-Nivel-6.png` |
| **Mago** | 7 | Cetro da Xilogravura Viva | 1d8 | Arcano | `../Armas/Mago-Arma-Nivel-7.png` |
| **Mago** | 8 | Vara do Vórtice de Afogados | 1d10 | Ácido | `../Armas/Mago-Arma-Nivel-8.png` |
| **Mago** | 9 | Bastão da Fenda Cósmica de Boa Viagem | 1d10 | Psíquico | `../Armas/Mago-Arma-Nivel-9.png` |
| **Mago** | 10 | Cajado do Mangue Invertido Primordial | 2d8 | Arcano | `../Armas/Mago-Arma-Nivel-10.png` |
| **Ladino** | 1 | Peixeira de Aço Batido | 1d4 | Perfurante | `../Armas/Adaga-nivel-1.png` |
| **Ladino** | 2 | Navalha da Rua da Guia | 1d6 | Cortante | `../Armas/Ladino-Arma-Nivel-2.png` |
| **Ladino** | 3 | Dente de Caranguejo Furtivo | 1d6 | Veneno | `../Armas/Ladino-Arma-Nivel-3.png` |
| **Ladino** | 4 | Adaga Dente de Gabiru | 1d8 | Perfurante | `../Armas/Ladino-Arma-Nivel-4.png` |
| **Ladino** | 5 | Gilete da Névoa do Araçá | 1d8 | Necrótico | `../Armas/Ladino-Arma-Nivel-5.png` |
| **Ladino** | 6 | Espeto de Cobre Alta-Tensão | 1d8 | Raio | `../Armas/Ladino-Arma-Nivel-6.png` |
| **Ladino** | 7 | Estilete do Espelho Barroco | 1d8 | Psíquico | `../Armas/Ladino-Arma-Nivel-7.png` |
| **Ladino** | 8 | Adaga Espinha de Bagre do Tejipió | 1d8 | Ácido | `../Armas/Ladino-Arma-Nivel-8.png` |
| **Ladino** | 9 | Lâmina da Sombra dos Arrecifes | 1d10 | Psíquico | `../Armas/Ladino-Arma-Nivel-9.png` |
| **Ladino** | 10 | Presa do Tubarão das Trevas | 2d6 | Veneno | `../Armas/Ladino-Arma-Nivel-10.png` |
| **Clérigo** | 1 | Maça de Madeira do Rosário | 1d6 | Concussão | `../Armas/Maca-nivel-1.png` |
| **Clérigo** | 2 | Martelo da Reza Forte | 1d6 | Radiante | `../Armas/Clerigo-Arma-Nivel-2.png` |
| **Clérigo** | 3 | Maça de Bronze dos Navegantes | 1d8 | Radiante | `../Armas/Clerigo-Arma-Nivel-3.png` |
| **Clérigo** | 4 | Maça Esmagadora de Carapaças | 1d10 | Concussão | `../Armas/Clerigo-Arma-Nivel-4.png` |
| **Clérigo** | 5 | Mangual de Búzios Consagrados | 1d10 | Radiante | `../Armas/Clerigo-Arma-Nivel-5.png` |
| **Clérigo** | 6 | Martelo da Forja de São José | 1d10 | Fogo | `../Armas/Clerigo-Arma-Nivel-6.png` |
| **Clérigo** | 7 | Cetro da Virgem do Carmo | 1d8 | Radiante | `../Armas/Clerigo-Arma-Nivel-7.png` |
| **Clérigo** | 8 | Maça do Batismo de Afogados | 1d10 | Radiante | `../Armas/Clerigo-Arma-Nivel-8.png` |
| **Clérigo** | 9 | Marreta do Trovão de Xangô | 2d6 | Trovão | `../Armas/Clerigo-Arma-Nivel-9.png` |
| **Clérigo** | 10 | Estandarte Solar da Purificação do Mangue | 2d8 | Radiante | `../Armas/Clerigo-Arma-Nivel-10.png` |
| **Paladino** | 1 | Gládio de Ferro dos Lanceiros | 1d8 | Cortante | `../Armas/EspadaPaladino-nivel-1.png` |
| **Paladino** | 2 | Lâmina do Sol Nascente de Olinda | 1d8 | Radiante | `../Armas/Paladino-Arma-Nivel-2.png` |
| **Paladino** | 3 | Espada da Aliança dos Guararapes | 1d8 | Radiante | `../Armas/Paladino-Arma-Nivel-3.png` |
| **Paladino** | 4 | Montante Abissal da Fé | 2d6 | Cortante | `../Armas/Paladino-Arma-Nivel-4.png` |
| **Paladino** | 5 | Espada da Rosa dos Ventos | 2d6 | Radiante | `../Armas/Paladino-Arma-Nivel-5.png` |
| **Paladino** | 6 | Montante do Farol do Recife | 2d6 | Fogo | `../Armas/Paladino-Arma-Nivel-6.png` |
| **Paladino** | 7 | Lâmina do Leão do Norte | 2d6 | Radiante | `../Armas/Paladino-Arma-Nivel-7.png` |
| **Paladino** | 8 | Espadão do Santo Sepulcro da Lama | 2d8 | Radiante | `../Armas/Paladino-Arma-Nivel-8.png` |
| **Paladino** | 9 | Espada Cósmica da Redenção | 2d8 | Radiante | `../Armas/Paladino-Arma-Nivel-9.png` |
| **Paladino** | 10 | A Justiceira do Marco Zero | 2d10 | Radiante | `../Armas/Paladino-Arma-Nivel-10.png` |
| **Druida** | 1 | Cajado de Raiz de Mangue | 1d6 | Concussão | `../Armas/CajadoDruida-nivel-1.png` |
| **Druida** | 2 | Vara do Caranguejo Ancião | 1d6 | Veneno | `../Armas/Druida-Arma-Nivel-2.png` |
| **Druida** | 3 | Foice de Casca de Siriba | 1d6 | Ácido | `../Armas/Druida-Arma-Nivel-3.png` |
| **Druida** | 4 | Bordão da Raiz Parasita | 1d10 | Concussão | `../Armas/Druida-Arma-Nivel-4.png` |
| **Druida** | 5 | Cajado da Flor de Vitórias-Régias Sombrias | 1d8 | Ácido | `../Armas/Druida-Arma-Nivel-5.png` |
| **Druida** | 6 | Bastão Eletrostático das Águas Doces | 1d8 | Raio | `../Armas/Druida-Arma-Nivel-6.png` |
| **Druida** | 7 | Foice de Chifre de Boi da Noite | 1d8 | Veneno | `../Armas/Druida-Arma-Nivel-7.png` |
| **Druida** | 8 | Bordão das Marés do Tejipió | 1d10 | Gelo | `../Armas/Druida-Arma-Nivel-8.png` |
| **Druida** | 9 | Cajado do Guardião do Arrecife Abissal | 1d10 | Veneno | `../Armas/Druida-Arma-Nivel-9.png` |
| **Druida** | 10 | Coração Vivo da Raiz Primordial | 2d8 | Ácido | `../Armas/Druida-Arma-Nivel-10.png` |
| **Bardo** | 1 | Flauta Doce do Capibaribe | 1d4 | Concussão | `../Armas/Flauta-nivel-1.png` |
| **Bardo** | 2 | Cavaquinho de Cedro Sonoro | 1d6 | Trovão | `../Armas/Bardo-Arma-Nivel-2.png` |
| **Bardo** | 3 | Pandeiro do Maracatu Sombrio | 1d6 | Trovão | `../Armas/Bardo-Arma-Nivel-3.png` |
| **Bardo** | 4 | Flauta do Eco Sombrio | 1d10 | Concussão | `../Armas/Bardo-Arma-Nivel-4.png` |
| **Bardo** | 5 | Alfaia do Trovão de Baque Virado | 1d8 | Trovão | `../Armas/Bardo-Arma-Nivel-5.png` |
| **Bardo** | 6 | Guitarra Distorcida Manguebeat | 1d8 | Psíquico | `../Armas/Bardo-Arma-Nivel-6.png` |
| **Bardo** | 7 | Trombone de Prata das Ruas de Frevo | 1d8 | Trovão | `../Armas/Bardo-Arma-Nivel-7.png` |
| **Bardo** | 8 | Rabeca Espectral dos Afogados | 1d10 | Necrótico | `../Armas/Bardo-Arma-Nivel-8.png` |
| **Bardo** | 9 | Alfaia Quântica do Caos Rítmico | 2d6 | Psíquico | `../Armas/Bardo-Arma-Nivel-9.png` |
| **Bardo** | 10 | O Acorde do Fim do Mundo (Relíquia de Chico) | 2d8 | Trovão | `../Armas/Bardo-Arma-Nivel-10.png` |
| **Monge** | 1 | Bastão de Cana-de-Açúcar Seca | 1d6 | Concussão | `../Armas/Bastao-nivel-1.png` |
| **Monge** | 2 | Soqueira de Couro e Chumbo | 1d6 | Concussão | `../Armas/Monge-Arma-Nivel-2.png` |
| **Monge** | 3 | Bastão de Trilha Férrea | 1d8 | Concussão | `../Armas/Monge-Arma-Nivel-3.png` |
| **Monge** | 4 | Soqueiras de Quitina do Ibura | 1d10 | Concussão | `../Armas/Monge-Arma-Nivel-4.png` |
| **Monge** | 5 | Nunchaku de Correntes Portuárias | 1d8 | Trovão | `../Armas/Monge-Arma-Nivel-5.png` |
| **Monge** | 6 | Manoplas Hidráulicas da Estação | 1d10 | Raio | `../Armas/Monge-Arma-Nivel-6.png` |
| **Monge** | 7 | Soqueira de Casco de Tartaruga-do-Mar | 1d10 | Força | `../Armas/Monge-Arma-Nivel-7.png` |
| **Monge** | 8 | Bastão de Madeira de Naufrágio | 1d10 | Gelo | `../Armas/Monge-Arma-Nivel-8.png` |
| **Monge** | 9 | Garras de Caranguejo Monstro Abissal | 2d6 | Psíquico | `../Armas/Monge-Arma-Nivel-9.png` |
| **Monge** | 10 | Manoplas do Punho Cósmico do Capibaribe | 2d8 | Força | `../Armas/Monge-Arma-Nivel-10.png` |
| **Ranger** | 1 | Arco Curto de Tala de Palmeira | 1d6 | Perfurante | `../Armas/Arco-nivel-1.png` |
| **Ranger** | 2 | Arco Composto dos Manguezais | 1d8 | Perfurante | `../Armas/Ranger-Arma-Nivel-2.png` |
| **Ranger** | 3 | Balestra de Arpão de Pesca | 1d8 | Perfurante | `../Armas/Ranger-Arma-Nivel-3.png` |
| **Ranger** | 4 | Arco do Caçador de Mangue | 1d12 | Perfurante | `../Armas/Ranger-Arma-Nivel-4.png` |
| **Ranger** | 5 | Arco Longo da Coruja das Trevas | 1d10 | Ácido | `../Armas/Ranger-Arma-Nivel-5.png` |
| **Ranger** | 6 | Besta Pesada Mecatrônica do Cais | 1d12 | Raio | `../Armas/Ranger-Arma-Nivel-6.png` |
| **Ranger** | 7 | Arco dos Ventos Uivantes de Olinda | 1d10 | Perfurante | `../Armas/Ranger-Arma-Nivel-7.png` |
| **Ranger** | 8 | Balestra Lança-Arpão de Leviatã | 1d12 | Gelo | `../Armas/Ranger-Arma-Nivel-8.png` |
| **Ranger** | 9 | Arco de Tendão de Caranguejo Cósmico | 2d8 | Psíquico | `../Armas/Ranger-Arma-Nivel-9.png` |
| **Ranger** | 10 | O Atirador do Véu Invertido | 2d10 | Perfurante | `../Armas/Ranger-Arma-Nivel-10.png` |
| **Feiticeiro** | 1 | Tomo Arcano de Fórmulas de Rua | 1d6 | Concussão | `../Armas/TomoArcano-nivel-1.png` |
| **Feiticeiro** | 2 | Orbe de Vidro de Lamparina Antiga | 1d6 | Fogo | `../Armas/Feiticeiro-Arma-Nivel-2.png` |
| **Feiticeiro** | 3 | Amuleto de Plasma de Névoa | 1d6 | Ácido | `../Armas/Feiticeiro-Arma-Nivel-3.png` |
| **Feiticeiro** | 4 | Cajado das Marés de Sangue | 1d10 | Concussão | `../Armas/Feiticeiro-Arma-Nivel-4.png` |
| **Feiticeiro** | 5 | Tomo de Xilogravuras Proibidas | 1d8 | Fogo | `../Armas/Feiticeiro-Arma-Nivel-5.png` |
| **Feiticeiro** | 6 | Bobina de Cromo Ressonante | 1d8 | Raio | `../Armas/Feiticeiro-Arma-Nivel-6.png` |
| **Feiticeiro** | 7 | Cetro do Fogo-Fátuo dos Canaviais | 1d8 | Necrótico | `../Armas/Feiticeiro-Arma-Nivel-7.png` |
| **Feiticeiro** | 8 | Tomo da Inundação Eterna | 1d10 | Ácido | `../Armas/Feiticeiro-Arma-Nivel-8.png` |
| **Feiticeiro** | 9 | Relíquia do Olho do Vazio | 2d6 | Psíquico | `../Armas/Feiticeiro-Arma-Nivel-9.png` |
| **Feiticeiro** | 10 | O Tomo do Apocalipse Manguebeat | 2d8 | Psíquico | `../Armas/Feiticeiro-Arma-Nivel-10.png` |

---

## 3. Armaduras por Tiers de Nível

- **Armaduras Pesadas (Guerreiro, Paladino):**
  - Níveis 1-2: *Cota de Malha de Sucata da Oficina* (CA 16, Força 13) — `Armadura-Pesada-Nivel-1.png`
  - Níveis 3-4: *Placas de Ferroviário Reforçadas* (CA 17, Força 15) — `Armadura-Pesada-Nivel-3.png`
  - Níveis 5-6: *Armadura de Aço Naval dos Estaleiros* (CA 18, Força 15) — `Armadura-Pesada-Nivel-5.png`
  - Níveis 7-8: *Armadura do Cavaleiro do Sol de Olinda* (CA 19, Força 16) — `Armadura-Pesada-Nivel-7.png`
  - Níveis 9-10: *Armadura Titânica do Leviatã de Ferro* (CA 20, Força 17) — `Armadura-Pesada-Nivel-10.png`

- **Armaduras Médias (Clérigo, Druida):**
  - Níveis 1-2: *Gibão de Peles dos Alagados* (CA 12 + Des máx 2) — `Armadura-Media-Nivel-1.png`
  - Níveis 3-4: *Peitoral de Carapaça de Guaiamum* (CA 14 + Des máx 2) — `Armadura-Media-Nivel-3.png`
  - Níveis 5-6: *Armadura de Escamas de Bagre Gigante* (CA 15 + Des máx 2) — `Armadura-Media-Nivel-5.png`
  - Níveis 7-8: *Peitoral de Bronze e Cedro Sagrado* (CA 16 + Des máx 2) — `Armadura-Media-Nivel-7.png`
  - Níveis 9-10: *Armadura de Quitina Abissal da Fenda* (CA 17 + Des máx 2) — `Armadura-Media-Nivel-10.png`

- **Armaduras Leves (Ladino, Bardo, Ranger, Monge):**
  - Níveis 1-2: *Camisa de Algodão Cru Reforçado* (CA 11 + Des) — `Armadura-Leve-Nivel-1.png`
  - Níveis 3-4: *Colete de Couro de Bode de Feira* (CA 12 + Des) — `Armadura-Leve-Nivel-3.png`
  - Níveis 5-6: *Gibão de Couro de Jacaré do Capibaribe* (CA 13 + Des) — `Armadura-Leve-Nivel-5.png`
  - Níveis 7-8: *Traje de Seda Noturna dos Passistas* (CA 14 + Des) — `Armadura-Leve-Nivel-7.png`
  - Níveis 9-10: *Manto das Sombras do Marco Zero* (CA 15 + Des) — `Armadura-Leve-Nivel-10.png`

- **Mantos Arcanos (Mago, Feiticeiro):**
  - Níveis 1-2: *Manto do Alquimista Aprendiz* (CA 10 + Des) — `Manto-Arcano-Nivel-1.png`
  - Níveis 3-4: *Túnica de Linho dos Manguezais* (CA 11 + Des) — `Manto-Arcano-Nivel-3.png`
  - Níveis 5-6: *Manto de Névoa Ciana do Araçá* (CA 12 + Des) — `Manto-Arcano-Nivel-5.png`
  - Níveis 7-8: *Vestes de Seda Estelar da Torre Malakoff* (CA 13 + Des) — `Manto-Arcano-Nivel-7.png`
  - Níveis 9-10: *Túnica do Mago Supremo do Mangue Invertido* (CA 14 + Des) — `Manto-Arcano-Nivel-10.png`

---

## 4. Acessórios e Consumíveis Especiais do Mangue Invertido

1. **Patuá de Arruda e Sal Grosso (Nível 1):** Protege contra olhares invejosos e dá +1 em salvaguardas contra medo (`Patua-Arruda.png`).
2. **Anel de Cobre Torcido (Nível 2):** Drena eletricidade estática concedendo +1 em Iniciativa (`Anel-Cobre.png`).
3. **Óculos Escuros do Manguebeat (Níveis 3-4):** +2 em RAC (Sabedoria/Inteligência) e imunidade a cegueira (`OculosManguebeat.png`).
4. **Colar de Búzios dos Orixás (Nível 5):** +5 de Vida Máxima permanente (`Colar-Buzios.png`).
5. **Amuleto da Turbina Portuária (Nível 6):** +1 CA e resistência a dano de Trovão e Concussão (`Amuleto-Turbina.png`).
6. **Estandarte em Miniatura do Galo (Nível 7):** +2 em Carisma e inspiração aos aliados (`Galo-Miniatura.png`).
7. **Fragmento de Cromo da Fenda (Nível 8):** +2 em todo dano mágico elemental (`Fragmento-Cromo.png`).
8. **Olho do Caranguejo Cósmico (Nível 9):** Visão no escuro total e através de ilusões (`Olho-Caranguejo.png`).
9. **Relíquia do Marco Zero do Recife (Nível 10):** Permite realizar uma ação adicional por combate (`Reliquia-Marco-Zero.png`).
10. **Poções e Elixires de Níveis Elevados:**
    - *Poção de Vida Maior*: Restaura 4d4+4 HP (`Pocao-Vida-Grande.png`).
    - *Garrafada Sagrada das Rezadeiras*: Cura 75 HP e neutraliza envenenamento e cegueira (`Garrafada-Rezadeira.png`).
    - *Elixir das Águas Profundas do Capibaribe*: Cura 100 HP e concede 20 HP temporário (`Elixir-Capibaribe.png`).
    - *Dose de Cachaça da Alquimia*: Cura 15 HP e concede 15 HP temporário de euforia (+2 Força) (`Cachaca-Alquimia.png`).

---

## 5. Como Utilizar no Código

```csharp
// Obter a arma ideal para a classe e nível:
var armaNivel7 = CatalogoItens.CriarArma(ClassePersonagem.Guerreiro, 7);

// Obter a armadura escalonada:
var armadura = CatalogoItens.CriarArmadura(ClassePersonagem.Paladino, 5);

// Obter consumível ou acessório:
var garrafada = CatalogoItens.CriarGarrafadaRezadeira();
var amuleto = CatalogoItens.CriarAcessorio(6);

// Buscar no catálogo mestre:
var itemBuscado = CatalogoItens.BuscarPorNome("Guilhotina");
```

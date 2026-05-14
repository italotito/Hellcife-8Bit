# Task: Corrigir Lacunas Incompletas de 5e — HellcifeBit.Core

## Fase 3: Lacunas Incompletas de 5e ✅

Resumo — Fase 3 concluída
🪄 Sistema de Magia (MagiaService.cs + Feitico.cs)
Validação de slots por círculo + consumo automático ao conjurar
Upcasting: dado extra por círculo acima do mínimo
Salvaguardas de magia com dano pela metade em sucesso
Concentração: novo feitiço cancela o anterior; teste de CON quando sofre dano
4 feitiços prontos: CurarFerimentos, MissilMagico, BolaDeFogo, RaioDeGelo

🛌 Descanso (DescansoService.cs)
Curto: gasta dados de vida (rola dado + CON) para recuperar HP
Longo: HP completo, metade dos dados de vida de volta, todos os slots recarregados, concentração quebrada

🎭 Condições com Efeitos Reais (EfeitosCondicao.cs)
Cego → desvantagem em ataques; dá vantagem ao atacante
Paralisado/Inconsciente → não age; crítico automático; falha automática FOR/DES
Envenenado/Assustado → desvantagem em todos os testes
Agarrado/Paralisado → velocidade zero
Totalmente integrado em ResolverAtaque() e ResolverSalvaguarda()

🐉 Proficiências de Monstros em Salvaguardas (Monstro.cs)
ProficienciasSalvaguarda HashSet por atributo
BonusProficiencia calculado pelo CR (DMG p.274: CR 21 = +7)
GetSalvaguarda() corrigido: Lich agora resiste a Charm Person como deveria

⚡ Economia de Ações (CombateService.cs + EntradaIniciativa)
TipoAcao em AcaoMonstro: Principal / Bônus / Reação
PrepararTurno(): reseta ações a cada turno, reações a cada rodada
UsarAcaoBonus(): bloqueia duplo uso no mesmo turno
AtaqueDeOportunidade(): consome Reação, validado por Invisível

## Fase 4: Testes


✅ O que está funcionando (63/63 testes)
Camada	Implementado
Dados	Rolar, vantagem/desvantagem, expressões textuais, histórico
Personagem	HP, testes de morte, cura a 0 HP, CA com limite DES, inventário JSON, magia, concentração, economia de ações
Combate	Iniciativa, turnos com anti-loop, ataque crítico/fumble, condições integradas (cego → desvantagem, paralisado → crítico automático + falha FOR/DES), ação bônus, ataque de oportunidade
Magia	Slots, upcasting, salvaguarda (metade do dano), cura, concentração, CD por classe
Descanso	Curto (dados de vida + CON) e Longo (HP + slots + dados de vida)
Monstros	Imunidades/resistências/vulnerabilidades, proficiências de salvaguarda por CR, ações bônus e reações
🔴 Único bloqueador real
O projeto é uma biblioteca — não há entrypoint executável. Para jogar, precisamos de um Console App de demonstração que orquestre os serviços num encontro real.

Quer que eu crie esse Console Demo agora? Seria um projeto .csproj separado em t:\estudos\code\C#\HellcifeBit.Demo\ com um combate completo: Guerreiro + Mago vs Goblin + Esqueleto, executando turnos automáticos e imprimindo os logs — pronto para rodar com dotnet run.
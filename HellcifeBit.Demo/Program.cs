// HellcifeBit.Demo — Simulação de combate completa
// Thorin (Guerreiro) + Gandalf (Mago) vs Grak (Goblin) + Kragg (Esqueleto)
// dotnet run --project t:\estudos\code\C#\HellcifeBit.Demo

using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.Title = "⚔ HellcifeBit VTT — Demo de Combate";

// ── Serviços ──────────────────────────────────────────────────────────────────
var motor    = new MotorRpg();
var combate  = new CombateService(motor);
var magia    = new MagiaService(motor);
var descanso = new DescansoService(motor);

combate.AoLogar  += log => LogMsg(log.Mensagem);
magia.AoLogar    += LogMsg;
descanso.AoLogar += LogMsg;

// ── Heróis ────────────────────────────────────────────────────────────────────
var thorin  = FichaService.CriarGuerreiroBasico("Thorin");
var gandalf = FichaService.CriarMagoBasico("Gandalf");
gandalf.FeiticosConhecidos.AddRange(
[
    Feitico.RaioDeGelo(),
    Feitico.MissilMagico(),
    Feitico.CurarFerimentos()
]);

// ── Inimigos ──────────────────────────────────────────────────────────────────
var grak  = Monstro.CriarGoblin();   grak.Nome  = "Grak o Goblin";
var kragg = Monstro.CriarEsqueleto(); kragg.Nome = "Kragg";

// ── Tela inicial ──────────────────────────────────────────────────────────────
DesenharTitulo();
PrintStatus(thorin, gandalf, grak, kragg);
Console.WriteLine();
Pausar("▶  Pressione qualquer tecla para iniciar o combate...");
if (Environment.UserInteractive && !Console.IsInputRedirected)
    Console.Clear();

// ── Encontro ──────────────────────────────────────────────────────────────────
combate.IniciarEncontro([thorin, gandalf, grak, kragg]);
int rodadaAtual = 0;

while (combate.EmCombate)
{
    var entrada = combate.CriaturaDaVez!;

    if (combate.Rodada != rodadaAtual)
    {
        rodadaAtual = combate.Rodada;
        Console.WriteLine();
        Separador($"══════════ RODADA {combate.Rodada} ══════════");
        PrintStatus(thorin, gandalf, grak, kragg);
        Console.WriteLine();
    }

    combate.PrepararTurno(entrada);

    switch (entrada.Criatura)
    {
        case Personagem pc when pc.EstaMorto:
            LogMsg($"☠  {pc.Nome} está morto. Pulando turno.");
            break;

        case Personagem pc when pc.EstaMorrendo:
            LogMsg($"💀  {pc.Nome} está agonizando — teste de morte!");
            combate.RealizarTesteDeMorte(pc);
            break;

        case Personagem pc:
            TurnoPersonagem(pc, thorin, gandalf, grak, kragg);
            break;

        case Monstro m when !m.EstaVivo:
            LogMsg($"☠  {m.Nome} já está morto. Pulando.");
            break;

        case Monstro m:
            TurnoMonstro(m, thorin, gandalf);
            break;
    }

    Thread.Sleep(180);
    if (!combate.EmCombate) break;

    try { combate.FinalizarTurno(); }
    catch (InvalidOperationException) { break; }
}

// ── Resultado ─────────────────────────────────────────────────────────────────
Console.WriteLine();
Separador("══════════ FIM DO COMBATE ══════════");
PrintStatus(thorin, gandalf, grak, kragg);
Console.WriteLine();

bool vitoria = thorin.EstaVivo || gandalf.EstaVivo;
if (vitoria)
{
    Banner("  🏆  VITÓRIA! Os heróis sobreviveram!  ", ConsoleColor.Green);
    Console.WriteLine();
    LogMsg("🌅 O grupo acampa e faz um Descanso Longo...\n");
    if (thorin.EstaVivo)  descanso.DescansoLongo(thorin);
    if (gandalf.EstaVivo) descanso.DescansoLongo(gandalf);
}
else
{
    Banner("  💀  DERROTA! O grupo foi aniquilado...  ", ConsoleColor.DarkRed);
}

Console.WriteLine();
LogMsg($"📜 Dados lançados: {motor.Historico.Count} | Rodadas: {combate.Rodada}");
Console.WriteLine("\n[Pressione qualquer tecla para sair]");
if (Environment.UserInteractive && !Console.IsInputRedirected)
    Console.ReadKey(true);

// ═════════════════════════════════════════════════════════════════════════════
// Lógica de Turnos
// ═════════════════════════════════════════════════════════════════════════════

static void TurnoPersonagem(Personagem pc,
    Personagem thorin, Personagem gandalf,
    Monstro grak, Monstro kragg)
{
    var inimigos = AlvosVivos(grak, kragg);
    if (inimigos.Count == 0) return;

    if (pc == gandalf)
    {
        var motor2 = new MotorRpg(); // motor local só para dardos extras
        var magia2 = new MagiaService(motor2);
        magia2.AoLogar += LogMsg;

        // Prioridade 1: curar aliado ferido (<40% HP)
        var ferido = new[] { thorin, gandalf }
            .FirstOrDefault(a => a.EstaVivo && !a.EstaMorrendo
                              && a.VidaAtual < (int)(a.VidaMaxima * 0.4));
        if (ferido != null && gandalf.SlotsDeMagia.TryGetValue(1, out int s) && s > 0)
        {
            magia2.Conjurar(gandalf, Feitico.CurarFerimentos(), 1, alvo: ferido);
            return;
        }

        var alvo = inimigos[0];

        // Prioridade 2: Míssil Mágico (slot 1) — 3 dardos de 1d4+1
        if (gandalf.SlotsDeMagia.TryGetValue(1, out int slots) && slots > 0)
        {
            gandalf.SlotsDeMagia[1]--;
            LogMsg($"✨ Gandalf conjura Míssil Mágico (círculo 1)! Slots restantes: {gandalf.SlotsDeMagia[1]}");
            int totalDano = 0;
            for (int i = 1; i <= 3; i++)
            {
                int d = motor2.Rolar(4, 1, 1, $"Dardo {i}").Total;
                totalDano += d;
                LogMsg($"   🎯 Dardo {i}: {d} de dano de força.");
            }
            alvo.ReceberDano(totalDano, TipoDano.Forca);
            LogMsg($"💥 {alvo.Nome} sofre {totalDano} de dano total → HP {alvo.VidaAtual}/{alvo.VidaMaxima}");
            if (!alvo.EstaVivo) LogMsg($"☠ {alvo.Nome} foi derrotado!");
            return;
        }

        // Prioridade 3: Raio de Gelo (truque)
        magia2.Conjurar(gandalf, Feitico.RaioDeGelo(), 0, alvo: alvo);
        return;
    }

    // Guerreiro: ataque corpo a corpo
    var alvoG = inimigos[0];
    var combate2 = new CombateService(new MotorRpg());
    combate2.AoLogar += log => LogMsg(log.Mensagem);
    combate2.IniciarEncontro([pc, alvoG]);

    // Resolve ataque direto via método estático de conveniência
    AttackerAttacks(pc, alvoG);
}

static void AttackerAttacks(Personagem pc, ICriatura alvo)
{
    // Recria um micro-motor só para este ataque (mantém estado externo limpo)
    var m = new MotorRpg();
    var c = new CombateService(m);
    c.AoLogar += log => LogMsg(log.Mensagem);
    c.IniciarEncontro([pc, alvo]);
    c.ResolverAtaque(
        atacante: pc, alvo: alvo,
        dadoDano: "1d8",
        bonusAtaque: pc.ModForca + pc.BonusProficiencia,
        modificadorDano: pc.ModForca,
        tipoDano: TipoDano.Cortante);
}

static void TurnoMonstro(Monstro m, Personagem thorin, Personagem gandalf)
{
    var alvos = AlvosVivos(thorin, gandalf);
    if (alvos.Count == 0) return;

    // Monstros atacam o herói com menos HP (tática predatória)
    var alvo = alvos.MinBy(c => c.VidaAtual)!;
    var acao = m.Acoes[0];

    // Usa micro-combate para o ataque
    var mot = new MotorRpg();
    var cmb = new CombateService(mot);
    cmb.AoLogar += log => LogMsg(log.Mensagem);
    cmb.IniciarEncontro([m, alvo]);
    cmb.ResolverAtaque(
        atacante: m, alvo: alvo,
        dadoDano: acao.DadoDano,
        bonusAtaque: acao.BonusAtaque,
        modificadorDano: acao.ModificadorDano,
        tipoDano: acao.TipoDano);
}

// ═════════════════════════════════════════════════════════════════════════════
// UI Helpers
// ═════════════════════════════════════════════════════════════════════════════

static List<ICriatura> AlvosVivos(params ICriatura[] criaturas) =>
    criaturas.Where(c => c.EstaVivo).ToList();

static void LogMsg(string msg)
{
    ConsoleColor cor =
        msg.Contains("CRÍTICO") || msg.StartsWith("★")   ? ConsoleColor.Yellow  :
        msg.Contains("☠")  || msg.Contains("FALHA FATAL") ? ConsoleColor.Red     :
        msg.Contains("💀") || msg.Contains("agoniz")      ? ConsoleColor.DarkRed :
        msg.Contains("💚") || msg.Contains("recupera")    ? ConsoleColor.Green   :
        msg.Contains("✨") || msg.Contains("conjura")     ? ConsoleColor.Magenta :
        msg.Contains("▶")  || msg.Contains("Rodada")      ? ConsoleColor.Cyan    :
        msg.Contains("VITÓRIA") || msg.Contains("SUCESSO") ? ConsoleColor.Green  :
        ConsoleColor.Gray;

    Console.ForegroundColor = cor;
    Console.WriteLine($"  {msg}");
    Console.ResetColor();
}

static void PrintStatus(Personagem thorin, Personagem gandalf, Monstro grak, Monstro kragg)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("  ┌─ HERÓIS ──────────────────────────────────────────┐");
    PrintCriatura(thorin);
    PrintCriatura(gandalf);
    Console.WriteLine("  ├─ INIMIGOS ─────────────────────────────────────────┤");
    PrintMonstro(grak);
    PrintMonstro(kragg);
    Console.WriteLine("  └────────────────────────────────────────────────────┘");
    Console.ResetColor();
}

static void PrintCriatura(Personagem p)
{
    string status = p.EstaMorto     ? "☠ MORTO"    :
                    p.EstaMorrendo  ? "💀 AGONIZ."  :
                    p.Estabilizado  ? "💤 ESTAVEL"  : "✅ OK";
    string hpBar  = HpBar(p.VidaAtual, p.VidaMaxima);
    string slots  = p.SlotsDeMagia.Count > 0
        ? $" | Slots: {string.Join(" ", p.SlotsDeMagia.Select(s => $"C{s.Key}×{s.Value}"))}"
        : "";
    Console.WriteLine($"  │  {p.Nome,-10} {hpBar} {p.VidaAtual,3}/{p.VidaMaxima,-3} HP  [{status}]{slots}");
}

static void PrintMonstro(Monstro m)
{
    string status = m.EstaVivo ? "✅ VIVO" : "☠ MORTO";
    string hpBar  = HpBar(m.VidaAtual, m.VidaMaxima);
    Console.WriteLine($"  │  {m.Nome,-10} {hpBar} {m.VidaAtual,3}/{m.VidaMaxima,-3} HP  [{status}]");
}

static string HpBar(int atual, int max)
{
    if (max <= 0) return "[          ]";
    int filled = (int)Math.Round(10.0 * atual / max);
    return $"[{new string('█', filled)}{new string('░', 10 - filled)}]";
}

static void Separador(string texto)
{
    Console.ForegroundColor = ConsoleColor.DarkYellow;
    Console.WriteLine($"\n  {texto}");
    Console.ResetColor();
}

static void Banner(string texto, ConsoleColor cor)
{
    string borda = new string('═', texto.Length);
    Console.ForegroundColor = cor;
    Console.WriteLine($"\n  ╔{borda}╗");
    Console.WriteLine($"  ║{texto}║");
    Console.WriteLine($"  ╚{borda}╝");
    Console.ResetColor();
}

static void DesenharTitulo()
{
    Console.ForegroundColor = ConsoleColor.DarkYellow;
    Console.WriteLine(@"
  ██╗  ██╗███████╗██╗     ██╗      ██████╗██╗███████╗███████╗██████╗ ██╗████████╗
  ██║  ██║██╔════╝██║     ██║     ██╔════╝██║██╔════╝██╔════╝██╔══██╗██║╚══██╔══╝
  ███████║█████╗  ██║     ██║     ██║     ██║█████╗  █████╗  ██████╔╝██║   ██║   
  ██╔══██║██╔══╝  ██║     ██║     ██║     ██║██╔══╝  ██╔══╝  ██╔══██╗██║   ██║   
  ██║  ██║███████╗███████╗███████╗╚██████╗██║██║     ███████╗██████╔╝██║   ██║   
  ╚═╝  ╚═╝╚══════╝╚══════╝╚══════╝ ╚═════╝╚═╝╚═╝     ╚══════╝╚═════╝ ╚═╝   ╚═╝   

              ⚔  Virtual Tabletop RPG — D&D 5e Engine Demo  ⚔
    ");
    Console.ResetColor();
    Console.WriteLine("  ┌── ENCONTRO: Taverna das Sombras (Dificuldade: Média) ────────────┐");
    Console.WriteLine("  │  🛡 Thorin (Guerreiro Nv1)  +  🧙 Gandalf (Mago Nv1)            │");
    Console.WriteLine("  │              VS                                                  │");
    Console.WriteLine("  │  👺 Grak (Goblin CR0)  +  💀 Kragg (Esqueleto CR0)              │");
    Console.WriteLine("  └──────────────────────────────────────────────────────────────────┘");
}

static void Pausar(string msg)
{
    Console.ForegroundColor = ConsoleColor.DarkCyan;
    Console.WriteLine($"\n  {msg}");
    Console.ResetColor();
    if (Environment.UserInteractive && !Console.IsInputRedirected)
        Console.ReadKey(true);
}

namespace HellcifeBit.Client3D.Audio;

/// <summary>
/// Fachada estática conveniente para disparar qualquer SFX 32-bit de qualquer cena ou script
/// (com variação sutil de pitch 0.95-1.05 e prioridade para arquivos .ogg/.wav em Assets/Audio/SFX/).
/// </summary>
public static class RetroSfxPlayer
{
    public static void Play(SfxId id, float volumeDb = 0.0f)
    {
        AudioDirector3D.Instance?.PlaySfx(id, volumeDb);
    }
}

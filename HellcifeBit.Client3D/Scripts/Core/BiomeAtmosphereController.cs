using Godot;

namespace HellcifeBit.Client3D.Core;

/// <summary>
/// Controla automaticamente a atmosfera HD-2D de cada um dos 6 biomas de Recife
/// (WorldEnvironment, DirectionalLight3D, densidade de névoa, Bloom, relâmpagos periódicos
/// no Ibura / Cais Estelita e iluminação acolhedora nos Safe Hubs).
/// </summary>
public partial class BiomeAtmosphereController : Node
{
    [Export]
    public NodePath WorldEnvironmentPath { get; set; } = new("../WorldEnvironment");

    [Export]
    public NodePath DirectionalLightPath { get; set; } = new("../Iluminacao/LuaVorticeLight");

    private WorldEnvironment? _worldEnv;
    private DirectionalLight3D? _dirLight;

    private bool _relampagosAtivos;
    private float _lightningTimer = 4.0f;
    private float _baseLightEnergy = 1.15f;
    private Color _baseLightColor = new(0.46f, 0.74f, 1.0f);

    public override void _Ready()
    {
        _worldEnv = GetNodeOrNull<WorldEnvironment>(WorldEnvironmentPath);
        _dirLight = GetNodeOrNull<DirectionalLight3D>(DirectionalLightPath);
        if (_dirLight != null)
        {
            _baseLightEnergy = _dirLight.LightEnergy;
            _baseLightColor = _dirLight.LightColor;
        }
    }

    public override void _Process(double delta)
    {
        if (!_relampagosAtivos || _dirLight == null) return;

        _lightningTimer -= (float)delta;
        if (_lightningTimer <= 0.0f)
        {
            _lightningTimer = (float)GD.RandRange(4.5, 10.5);
            DispararRelampago();
        }
    }

    public void AplicarAtmosferaBioma(int mapaIndex, bool ehSafeHub, int estagioIndex = 0)
    {
        _worldEnv ??= GetNodeOrNull<WorldEnvironment>(WorldEnvironmentPath);
        _dirLight ??= GetNodeOrNull<DirectionalLight3D>(DirectionalLightPath);

        if (_worldEnv?.Environment == null) return;
        var env = _worldEnv.Environment;

        // Safe Hub: clima acolhedor com luz esmeralda/dourada e névoa suave
        if (ehSafeHub)
        {
            _relampagosAtivos = false;
            env.BackgroundColor = mapaIndex == 2
                ? new Color(0.04f, 0.14f, 0.14f)   // Oásis dos Druidas (esmeralda/cristal)
                : new Color(0.11f, 0.06f, 0.14f);  // Terreiro / Museu Trem / Jardim Secreto
            env.AmbientLightColor = mapaIndex == 2
                ? new Color(0.18f, 0.56f, 0.45f)
                : new Color(0.55f, 0.36f, 0.22f);
            env.AmbientLightEnergy = 0.85f;
            env.FogEnabled = true;
            env.FogLightColor = mapaIndex == 2
                ? new Color(0.14f, 0.65f, 0.58f)
                : new Color(0.48f, 0.32f, 0.20f);
            env.FogDensity = 0.008f;
            env.GlowBloom = 0.26f;

            ConfigurarLuzDirecional(
                mapaIndex == 2 ? new Color(0.52f, 1.0f, 0.82f) : new Color(1.0f, 0.82f, 0.52f),
                1.25f);
            return;
        }

        switch (mapaIndex)
        {
            case 0: // Mapa 1: Ipsep — atmosfera fiel por sub-área (Oficina, Boqueirão, Sudene, Av. Recife)
                if (estagioIndex == 2) // Praça da Sudene (ciano abissal + nuvens verde-tóxico/roxo)
                {
                    _relampagosAtivos = false;
                    env.BackgroundColor = new Color(0.035f, 0.06f, 0.11f);
                    env.AmbientLightColor = new Color(0.14f, 0.36f, 0.42f);
                    env.AmbientLightEnergy = 0.72f;
                    env.FogLightColor = new Color(0.08f, 0.36f, 0.38f);
                    env.FogDensity = 0.012f;
                    env.GlowBloom = 0.32f;
                    ConfigurarLuzDirecional(new Color(0.36f, 0.90f, 0.84f), 1.15f);
                }
                else if (estagioIndex == 3) // Avenida Recife (lodo verde-ácido + tempestade cósmica)
                {
                    _relampagosAtivos = true;
                    env.BackgroundColor = new Color(0.04f, 0.03f, 0.11f);
                    env.AmbientLightColor = new Color(0.22f, 0.34f, 0.28f);
                    env.AmbientLightEnergy = 0.72f;
                    env.FogLightColor = new Color(0.14f, 0.34f, 0.22f);
                    env.FogDensity = 0.012f;
                    env.GlowBloom = 0.34f;
                    ConfigurarLuzDirecional(new Color(0.55f, 0.96f, 0.52f), 1.15f);
                }
                else // Área 1 Oficina & Área 2 Praça do Boqueirão
                {
                    _relampagosAtivos = false;
                    env.BackgroundColor = new Color(0.05f, 0.028f, 0.12f);
                    env.AmbientLightColor = new Color(0.28f, 0.18f, 0.46f);
                    env.AmbientLightEnergy = 0.72f;
                    env.FogLightColor = new Color(0.14f, 0.20f, 0.36f);
                    env.FogDensity = 0.011f;
                    env.GlowBloom = 0.25f;
                    ConfigurarLuzDirecional(new Color(0.56f, 0.76f, 1.0f), 1.18f);
                }
                break;

            case 1: // Mapa 2: Ibura (Ladeiras chuvosas com relâmpagos periódicos)
                _relampagosAtivos = true;
                env.BackgroundColor = new Color(0.03f, 0.025f, 0.09f);
                env.AmbientLightColor = new Color(0.22f, 0.16f, 0.38f);
                env.AmbientLightEnergy = 0.58f;
                env.FogLightColor = new Color(0.16f, 0.14f, 0.34f);
                env.FogDensity = 0.018f;
                env.GlowBloom = 0.25f;
                ConfigurarLuzDirecional(new Color(0.62f, 0.68f, 1.0f), 1.05f);
                break;

            case 2: // Mapa 3: Lagoa do Araçá (Névoa alucinógena espessa ciano/roxo)
                _relampagosAtivos = false;
                env.BackgroundColor = new Color(0.03f, 0.08f, 0.12f);
                env.AmbientLightColor = new Color(0.14f, 0.42f, 0.46f);
                env.AmbientLightEnergy = 0.72f;
                env.FogLightColor = new Color(0.06f, 0.52f, 0.54f);
                env.FogDensity = 0.032f;
                env.GlowBloom = 0.30f;
                ConfigurarLuzDirecional(new Color(0.32f, 0.92f, 0.85f), 1.0f);
                break;

            case 3: // Mapa 4: Inundação em Afogados (Água reflexiva + neon urbano)
                _relampagosAtivos = false;
                env.BackgroundColor = new Color(0.03f, 0.05f, 0.13f);
                env.AmbientLightColor = new Color(0.18f, 0.28f, 0.52f);
                env.AmbientLightEnergy = 0.68f;
                env.FogLightColor = new Color(0.14f, 0.30f, 0.48f);
                env.FogDensity = 0.016f;
                env.GlowBloom = 0.28f;
                ConfigurarLuzDirecional(new Color(0.48f, 0.82f, 1.0f), 1.1f);
                break;

            case 4: // Mapa 5: Cais José Estelita (Cyberpunk portuário ciano/magenta + relâmpagos)
                _relampagosAtivos = true;
                env.BackgroundColor = new Color(0.05f, 0.02f, 0.11f);
                env.AmbientLightColor = new Color(0.36f, 0.12f, 0.44f);
                env.AmbientLightEnergy = 0.66f;
                env.FogLightColor = new Color(0.42f, 0.10f, 0.46f);
                env.FogDensity = 0.015f;
                env.GlowBloom = 0.34f;
                ConfigurarLuzDirecional(new Color(0.95f, 0.42f, 0.82f), 1.15f);
                break;

            default: // Mapa 6: Museu de Arte do Nordeste (Santuário Cósmico roxo/dourado)
                _relampagosAtivos = false;
                env.BackgroundColor = new Color(0.06f, 0.02f, 0.14f);
                env.AmbientLightColor = new Color(0.38f, 0.18f, 0.56f);
                env.AmbientLightEnergy = 0.75f;
                env.FogLightColor = new Color(0.32f, 0.16f, 0.54f);
                env.FogDensity = 0.014f;
                env.GlowBloom = 0.36f;
                ConfigurarLuzDirecional(new Color(0.86f, 0.68f, 1.0f), 1.25f);
                break;
        }
    }

    private void ConfigurarLuzDirecional(Color cor, float energia)
    {
        if (_dirLight == null) return;
        _baseLightColor = cor;
        _baseLightEnergy = energia;
        _dirLight.LightColor = cor;
        _dirLight.LightEnergy = energia;
    }

    private void DispararRelampago()
    {
        if (_dirLight == null) return;

        var tween = CreateTween();
        tween.TweenProperty(_dirLight, "light_color", Colors.White, 0.03f);
        tween.Parallel().TweenProperty(_dirLight, "light_energy", 4.6f, 0.04f);
        tween.TweenProperty(_dirLight, "light_energy", _baseLightEnergy, 0.12f);
        tween.TweenProperty(_dirLight, "light_energy", 3.4f, 0.04f);
        tween.TweenProperty(_dirLight, "light_energy", _baseLightEnergy, 0.28f);
        tween.Parallel().TweenProperty(_dirLight, "light_color", _baseLightColor, 0.28f);
    }
}

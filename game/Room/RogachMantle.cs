using Godot;

namespace Dialoid.Game.Room;

/// <summary>The Warden's furnace glows through the mask and breastplate as it winds up.</summary>
internal sealed class RogachMantle
{
    private readonly List<StandardMaterial3D> _cores = [];

    public RogachMantle(CharacterModel model, AssetLibrary assets)
    {
        var grit = assets.Surface("stone").AlbedoTexture;
        var patina = new Shader { Code = """
            shader_type spatial;
            uniform sampler2D wear : source_color,repeat_enable,filter_linear_mipmap;
            uniform vec4 alloy : source_color;
            uniform float metal;
            uniform float rough;
            void fragment() {
                vec2 p = vec2(UV.x+.51*UV2.x, UV.y-.33*UV2.x);
                float patina = texture(wear, p*1.72).r;
                float scars = texture(wear, UV2*4.6+UV*1.3).g;
                float pit = smoothstep(.053,.21, .65*scars+.35*patina);
                vec3 base = alloy.rgb*COLOR.rgb;
                vec3 verdigris = vec3(.024,.081,.072);
                ALBEDO = mix(base,verdigris,metal*.53*(1.-pit))*(.42+pit*.44+scars*.41);
                METALLIC = metal*(.58+.42*pit);
                ROUGHNESS = clamp(rough+.17-.16*pit+.29*(.26-scars),.4,.93);
                SPECULAR = .26;
            }
            """ };
        foreach (var piece in model.Meshes)
        {
            if (piece.Mesh == null) continue;
            for (int i = 0; i < piece.Mesh.GetSurfaceCount(); i++)
            {
                if (piece.GetActiveMaterial(i) is not StandardMaterial3D source) continue;
                if (!source.EmissionEnabled)
                {
                    if (grit == null) continue;
                    var mat = new ShaderMaterial { Shader = patina };
                    mat.SetShaderParameter("wear", grit);
                    mat.SetShaderParameter("alloy", source.AlbedoColor);
                    mat.SetShaderParameter("metal", source.Metallic);
                    mat.SetShaderParameter("rough", source.Roughness);
                    piece.SetSurfaceOverrideMaterial(i, mat);
                    continue;
                }
                var fire = (StandardMaterial3D)source.Duplicate();
                fire.Emission = new Color("ff430a");
                piece.SetSurfaceOverrideMaterial(i, fire);
                _cores.Add(fire);
            }
        }
    }

    public void Pulse(float heat)
    {
        foreach (var core in _cores)
            core.EmissionEnergyMultiplier = heat;
    }
}

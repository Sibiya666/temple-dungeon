using Godot;

namespace Dialoid.Game.Room;

public partial class BelfryHall
{
    // Soft contact and the long penumbra cast away from the back wall. The two
    // characters share the material and can move independently of the tiled mesh.
    private readonly ShaderMaterial _contact = new() { RenderPriority = -12, Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded,depth_draw_never;
        void fragment() {
            vec2 p = (UV-.5)*3.2;
            float contact = exp(-dot(p,p)*3.9);
            p.x += .25*p.y;
            p.y = (p.y-.52)*.51;
            float cast = exp(-dot(p,p)*6.);
            ALBEDO = vec3(.001,.002,.003);
            ALPHA = min(.91,.82*contact+.42*cast)*(1.-smoothstep(.41,.5,abs(UV.y-.5)));
        }
        """ } };

    internal MeshInstance3D ContactShadow()
    {
        var node = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new(3.2f,3.2f) }, MaterialOverride = _contact,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(node);
        return node;
    }

    // Reconstruct height from the camera depth so the veil settles below the walkway.
    // A very light vignette only affects the world, leaving the overlay/HUD untouched.
    internal void ShaftMist()
    {
        var atmosphere = new ShaderMaterial { RenderPriority = 80, Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded,depth_draw_never,depth_test_disabled,cull_disabled,fog_disabled;
            uniform sampler2D depth : hint_depth_texture,filter_nearest,repeat_disable;
            void vertex() {
                POSITION = vec4(VERTEX.xy,1.,1.);
            }
            void fragment() {
                float d = textureLod(depth,SCREEN_UV,0.).x;
                vec4 pos = INV_PROJECTION_MATRIX * vec4(SCREEN_UV*2.-1.,d,1.);
                vec3 world = (INV_VIEW_MATRIX * vec4(pos.xyz/pos.w,1.)).xyz;
                float drift = sin(.7*world.x+TIME*.23+sin(world.z*.46)) + .5*cos(world.z*1.5+TIME*.28);
                float haze = smoothstep(.1,6.8,-world.y+.52*drift);
                float vignette = smoothstep(.27,.75,length(SCREEN_UV-.5));
                vec3 fog = vec3(.008,.025,.034)*(.68+.23*drift);
                ALBEDO = mix(fog,vec3(.001,.003,.004),vignette);
                ALPHA = clamp(.56*vignette+.77*haze,0.,.94);
            }
            """ } };
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One * 2 }, MaterialOverride = atmosphere,
            Position = new(46,0,0), ExtraCullMargin = 100,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private readonly QuadMesh _billboard = new() { Size = Vector2.One };
    private readonly ShaderMaterial _leadedGlass = new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded;
        void fragment() {
            vec2 p = vec2(UV.x-.5, UV.y*4.8);
            float border = abs(p.x);
            vec2 v = vec2(p.x+p.y,p.x-p.y) * 3.;
            vec2 pane = floor(v);
            float tint = fract(sin(dot(pane,vec2(13.71,42.355)))*24567.);
            vec2 seam = abs(fract(v)-.5);
            float frame = 1.-smoothstep(.415,.49,max(seam.x,seam.y));
            float arc = abs(length(vec2(p.x,p.y-.95))-.34);
            float lead = smoothstep(.016,.039,min(abs(border-.356),arc));
            vec3 glass = mix(vec3(.09,.23,.33), vec3(.91,1.52,1.68), tint);
            if(border>.36 || arc<.036) glass = vec3(.96,.57,.17);
            float fade = smoothstep(.0,.48,UV.y)*(1.-smoothstep(.62,1.,UV.y));
            ALBEDO = glass*(.16+1.6*fade)*(.14+.86*frame)*(.07+.93*lead);
        }
        """ } };

    private readonly ShaderMaterial _halo = new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode blend_add,unshaded,depth_draw_never;
        void vertex() {
            MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0]*2.35,
                INV_VIEW_MATRIX[1]*2.35,INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
        }
        void fragment() {
            float d = length(UV-.5);
            ALBEDO = vec3(1.,.34,.075);
            ALPHA = (.42*exp(-16.*d)+.056*(1.-smoothstep(.0,.49,d)))*(.91+.09*sin(TIME*9.));
        }
        """ } };

    private void Paving(float x, int index)
    {
        if (_floor.AlbedoTexture == null || _stone.AlbedoTexture == null)
        {
            Piece(_floor, new(x,-.08f,0), new(14,.16f,14));
            return;
        }
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Room/BelfryStone.gdshader") };
        mat.SetShaderParameter("origin", x);
        mat.SetShaderParameter("gallery", index);
        mat.SetShaderParameter("flagstone", _floor.AlbedoTexture);
        mat.SetShaderParameter("relief", _floor.NormalTexture);
        mat.SetShaderParameter("grain", _floor.RoughnessTexture);
        mat.SetShaderParameter("rubble", _stone.AlbedoTexture);
        Piece(mat, new(x,-.08f,0), new(14,.16f,14));
    }

    private readonly ShaderMaterial _rays = new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded,blend_add,cull_disabled,depth_draw_never;
        void fragment() {
            float t = UV.y;
            float x = (UV.x-.5)*(1.36-.61*t);
            float veil = (1.-smoothstep(.0,.47,abs(x))) * (1.-smoothstep(.01,.95,t));
            float slit = .4+.6*smoothstep(.01,.42+t*.54,abs(sin(x*19.)));
            float dust = .84+.16*sin(TIME*.4+t*19.+sin(x*42.+TIME*.28));
            ALBEDO = vec3(.32,.68,1.);
            ALPHA = veil * dust * (.08+.18*mix(slit,.7,t)+.02*cos(x*120.));
        }
        """ } };

    private void Moonlight(float x, int index, GraphicsQuality quality)
    {
        // The beam is a vertical sheet through the window and its pool of light.
        var down = new Vector3(-.8f, -4.5f, 9.6f);
        var across = Vector3.Right * 5.3f;
        var basis = new Basis(across, -down, down.Cross(across).Normalized());
        foreach (var shift in index == 1 ? new[] { -4, 0, 4 } : new[] { 0 })
        {
            var start = new Vector3(x + shift, 3.97f, -6.73f);
            AddChild(new MeshInstance3D
            {
                Mesh = _billboard, MaterialOverride = _rays,
                Transform = new Transform3D(basis, start + down * .5f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        if (quality != GraphicsQuality.High) return;
        var dust = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded,blend_add,cull_disabled,depth_draw_never;
            varying float lit;
            void vertex() {
                float phase = TIME*.41 + float(INSTANCE_ID)*4.37;
                lit = pow(.5+.5*cos(phase), 4.);
                VERTEX += vec3(11.*sin(phase),20.*sin(.57*phase),6.*cos(.6*phase));
            }
            void fragment() {
                ALBEDO = vec3(1.05,1.,.79);
                ALPHA = lit*(1.-smoothstep(.03,.49,length(UV-.5)));
            }
            """ } };
        var rng = new Random((int)x);
        for (int i = 0; i < 430; i++)
        {
            float size = .016f + .037f*rng.NextSingle();
            var pos = new Vector3(x + rng.NextSingle()*10-5, rng.NextSingle()*4, rng.NextSingle()*11-6);
            Piece(dust, pos, Vector3.One*size, Mathf.Pi/4, mesh: _billboard);
        }
    }
}

using Godot;
using System;

using Environment = Godot.Environment;

[GlobalClass]
public partial class ArenaBuilder : Node3D
{
    private StandardMaterial3D _floorMaterial;
    private StandardMaterial3D _pillarMaterial;

    private StandardMaterial3D CreatePBRMaterial(string albedoPath, string normalPath, string roughPath, Vector3 uvScale)
    {
        var mat = new StandardMaterial3D();
        mat.AlbedoTexture = GD.Load<Texture2D>(albedoPath);
        mat.NormalEnabled = true;
        mat.NormalTexture = GD.Load<Texture2D>(normalPath);
        mat.RoughnessTexture = GD.Load<Texture2D>(roughPath);
        mat.Uv1Scale = uvScale;
        mat.Uv1Triplanar = true;
        return mat;
    }

    public override void _Ready()
    {
        _floorMaterial = CreatePBRMaterial(
            "res://assets/textures/asphalt_02_1K-JPG_Color.jpg",
            "res://assets/textures/asphalt_02_1K-JPG_NormalGL.jpg",
            "res://assets/textures/asphalt_02_1K-JPG_Rough.jpg",
            new Vector3(6, 6, 1)
        );

        _pillarMaterial = CreatePBRMaterial(
            "res://assets/textures/mossy_rock_1K-JPG_Color.jpg",
            "res://assets/textures/mossy_rock_1K-JPG_NormalGL.jpg",
            "res://assets/textures/mossy_rock_1K-JPG_Rough.jpg",
            new Vector3(2, 2, 1)
        );

        BuildArenaEnvironment();
    }

    private void BuildArenaEnvironment()
    {
        ConfigureWorldEnvironment();
        CreateArenaFloor();
        CreateGothicPillars(); PopulateArenaProps();
        CreateBraziers();
        CreateAmbientAshParticles();
    }

    private void ConfigureWorldEnvironment()
    {
        WorldEnvironment envNode = GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
        if (envNode == null)
        {
            envNode = new WorldEnvironment();
            envNode.Name = "WorldEnvironment";
            AddChild(envNode);
        }

        Environment env = envNode.Environment;
        if (env == null)
        {
            env = new Environment();
            envNode.Environment = env;
        }

        env.BackgroundMode = Environment.BGMode.Sky;
        
        ProceduralSkyMaterial skyMat = new ProceduralSkyMaterial();
        skyMat.SkyTopColor = new Color(0.04f, 0.06f, 0.09f);
        skyMat.SkyHorizonColor = new Color(0.12f, 0.16f, 0.22f);
        skyMat.GroundBottomColor = new Color(0.02f, 0.03f, 0.04f);
        skyMat.GroundHorizonColor = new Color(0.08f, 0.10f, 0.14f);
        
        Sky sky = new Sky();
        sky.SkyMaterial = skyMat;
        env.Sky = sky;

        env.AmbientLightSource = Godot.Environment.AmbientSource.Sky;
        env.AmbientLightColor = new Color(0.10f, 0.13f, 0.18f);
        env.AmbientLightEnergy = 0.5f;

        env.TonemapMode = Godot.Environment.ToneMapper.Aces;

        env.TonemapExposure = 1.05f;
        env.TonemapWhite = 1.15f;

        env.SsaoEnabled = true;
        env.SsaoRadius = 0.8f;
        env.SsaoIntensity = 2.5f;

        env.GlowEnabled = true;
        env.GlowNormalized = true;
        env.GlowIntensity = 0.7f;
        env.GlowStrength = 1.0f;
        env.GlowHdrThreshold = 0.9f;

        env.FogEnabled = true;
        env.FogLightColor = new Color(0.09f, 0.12f, 0.17f);
        env.FogLightEnergy = 0.9f;
        env.FogDensity = 0.03f;
        env.FogAerialPerspective = 0.6f;

        DirectionalLight3D moonLight = GetNodeOrNull<DirectionalLight3D>("MoonLight");
        if (moonLight == null)
        {
            moonLight = new DirectionalLight3D();
            moonLight.Name = "MoonLight";
            moonLight.LightColor = new Color(0.65f, 0.78f, 0.95f);
            moonLight.LightEnergy = 1.2f;
            moonLight.ShadowEnabled = true;
            moonLight.Rotation = new Vector3(Mathf.DegToRad(-55.0f), Mathf.DegToRad(35.0f), 0);
            AddChild(moonLight);
        }
    }

    private void CreateArenaFloor()
    {
        StaticBody3D floor = new StaticBody3D();
        floor.Name = "GothicArenaFloor";

        CollisionShape3D col = new CollisionShape3D();
        CylinderShape3D cylShape = new CylinderShape3D();
        cylShape.Radius = 14.0f;
        cylShape.Height = 1.2f;
        col.Shape = cylShape;
        floor.AddChild(col);

        MeshInstance3D meshInst = new MeshInstance3D();
        CylinderMesh cylMesh = new CylinderMesh();
        cylMesh.TopRadius = 14.0f;
        cylMesh.BottomRadius = 14.5f;
        cylMesh.Height = 1.2f;
        meshInst.Mesh = cylMesh;
        if (_floorMaterial != null)
        {
            meshInst.MaterialOverride = _floorMaterial;
        }
        floor.AddChild(meshInst);

        floor.Position = new Vector3(0, -0.6f, 0);
        AddChild(floor);
    }

    private void CreateGothicPillars()
    {
        Node3D pillarsRoot = new Node3D();
        pillarsRoot.Name = "GothicPillarsRing";
        AddChild(pillarsRoot);

        int pillarCount = 8;
        float radius = 11.5f;
        Random rnd = new Random(1337);

        for (int i = 0; i < pillarCount; i++)
        {
            float angle = i * (Mathf.Pi * 2.0f / pillarCount);
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;

            Node3D pillarGroup = new Node3D();
            pillarGroup.Position = new Vector3(x, 0, z);

            bool isBroken = (i % 3 == 0);
            float height = isBroken ? 3.5f + (float)rnd.NextDouble() * 1.5f : 7.0f;
            float tiltX = isBroken ? (float)(rnd.NextDouble() - 0.5) * 0.25f : (float)(rnd.NextDouble() - 0.5) * 0.05f;
            float tiltZ = isBroken ? (float)(rnd.NextDouble() - 0.5) * 0.25f : (float)(rnd.NextDouble() - 0.5) * 0.05f;
            pillarGroup.Rotation = new Vector3(tiltX, angle, tiltZ);

            StaticBody3D pillarBody = new StaticBody3D();
            
            CollisionShape3D pCol = new CollisionShape3D();
            CylinderShape3D pCyl = new CylinderShape3D();
            pCyl.Radius = 0.7f;
            pCyl.Height = height;
            pCol.Shape = pCyl;
            pCol.Position = new Vector3(0, height * 0.5f, 0);
            pillarBody.AddChild(pCol);

            MeshInstance3D pMesh = new MeshInstance3D();
            CylinderMesh pCylinderMesh = new CylinderMesh();
            pCylinderMesh.TopRadius = 0.6f;
            pCylinderMesh.BottomRadius = 0.75f;
            pCylinderMesh.Height = height;
            pMesh.Mesh = pCylinderMesh;
            pMesh.Position = new Vector3(0, height * 0.5f, 0);
            if (_pillarMaterial != null)
            {
                pMesh.MaterialOverride = _pillarMaterial;
            }
            pillarBody.AddChild(pMesh);

            pillarGroup.AddChild(pillarBody);
            pillarsRoot.AddChild(pillarGroup);
        }
    }
    private void CreateBraziers()
    {
        Node3D braziersRoot = new Node3D();
        braziersRoot.Name = "BraziersRoot";
        AddChild(braziersRoot);

        Vector3[] brazierPositions = new Vector3[]
        {
            new Vector3(5.0f, 0, 5.0f),
            new Vector3(-5.0f, 0, 5.0f),
            new Vector3(5.0f, 0, -5.0f),
            new Vector3(-5.0f, 0, -5.0f)
        };

        foreach (var pos in brazierPositions)
        {
            Node3D brazierNode = new Node3D();
            brazierNode.Position = pos;

            MeshInstance3D pedestal = new MeshInstance3D();
            CylinderMesh pedMesh = new CylinderMesh();
            pedMesh.TopRadius = 0.6f;
            pedMesh.BottomRadius = 0.8f;
            pedMesh.Height = 1.2f;
            pedMesh.RadialSegments = 8;
            pedMesh.Rings = 1;
            pedestal.Mesh = pedMesh;
            pedestal.Position = new Vector3(0, 0.6f, 0);
            if (_pillarMaterial != null)
            {
                pedestal.MaterialOverride = _pillarMaterial;
            }
            brazierNode.AddChild(pedestal);

            GpuParticles3D flameParticles = new GpuParticles3D();
            flameParticles.Name = "FlameParticles";
            flameParticles.Position = new Vector3(0, 1.4f, 0);
            
            flameParticles.Amount = 16;
            flameParticles.Lifetime = 0.6f;
            
            ParticleProcessMaterial particleProc = new ParticleProcessMaterial();
            particleProc.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere;
            particleProc.EmissionSphereRadius = 0.3f;
            particleProc.Direction = new Vector3(0, 1, 0);
            particleProc.Spread = 20.0f;
            particleProc.InitialVelocityMin = 1.5f;
            particleProc.InitialVelocityMax = 2.5f;
            particleProc.Gravity = new Vector3(0, 2.0f, 0);
            
            Gradient colorGrad = new Gradient();
            colorGrad.AddPoint(0.0f, new Color(1.0f, 1.0f, 0.8f, 1.0f));
            colorGrad.AddPoint(0.3f, new Color(1.0f, 0.8f, 0.0f, 0.5f));
            colorGrad.AddPoint(1.0f, new Color(1.0f, 0.3f, 0.0f, 0.0f));
            
            GradientTexture1D gradTex = new GradientTexture1D();
            gradTex.Gradient = colorGrad;
            particleProc.ColorRamp = gradTex;
            flameParticles.ProcessMaterial = particleProc;

            var gradientTexture = new GradientTexture2D();
            gradientTexture.Fill = GradientTexture2D.FillEnum.Radial;
            gradientTexture.FillFrom = new Vector2(0.5f, 0.5f);
            gradientTexture.FillTo = new Vector2(0.5f, 0.0f);
            gradientTexture.Gradient = new Gradient();
            gradientTexture.Gradient.AddPoint(0.0f, new Color(1, 1, 0.8f, 1));
            gradientTexture.Gradient.AddPoint(1.0f, new Color(1, 0.3f, 0, 0));

            QuadMesh quadMesh = new QuadMesh();
            quadMesh.Size = new Vector2(0.4f, 0.4f);
            
            StandardMaterial3D flameMat = new StandardMaterial3D();
            flameMat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            flameMat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            flameMat.BlendMode = BaseMaterial3D.BlendModeEnum.Add;
            flameMat.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
            flameMat.DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled;
            flameMat.AlbedoTexture = gradientTexture;
            flameMat.VertexColorUseAsAlbedo = true;
            
            quadMesh.Material = flameMat;
            flameParticles.DrawPass1 = quadMesh;
            brazierNode.AddChild(flameParticles);

            OmniLight3D amberLight = new OmniLight3D();
            amberLight.Name = "BrazierLight";
            amberLight.Position = new Vector3(0, 1.6f, 0);
            amberLight.LightColor = new Color(1.0f, 0.55f, 0.2f);
            amberLight.LightEnergy = 2.5f;
            amberLight.OmniRange = 8.0f;
            amberLight.ShadowEnabled = true;
            brazierNode.AddChild(amberLight);

            braziersRoot.AddChild(brazierNode);
        }
    }

    private void PopulateArenaProps() {
        Vector3[] brazierPositions = new Vector3[] { new Vector3(5.0f, 0, 5.0f), new Vector3(-5.0f, 0, 5.0f), new Vector3(5.0f, 0, -5.0f), new Vector3(-5.0f, 0, -5.0f) };
        foreach (var pos in brazierPositions) { CreateProp("res://assets/models/props/Barrel_01/Barrel_01.gltf", pos + new Vector3(1.5f, 0, 1.5f), Vector3.Zero); }
        CreateProp("res://assets/models/props/Barrel_01/Barrel_01.gltf", new Vector3(8.0f, 0, 0.0f), Vector3.Zero);
        CreateProp("res://assets/models/props/Barrel_01/Barrel_01.gltf", new Vector3(-8.0f, 0, 0.0f), Vector3.Zero);
        CreateProp("res://assets/models/props/painted_wooden_bench/painted_wooden_bench.gltf", new Vector3(0, 0, 10.0f), new Vector3(0, 0, 0));
        CreateProp("res://assets/models/props/painted_wooden_bench/painted_wooden_bench.gltf", new Vector3(0, 0, -10.0f), new Vector3(0, (float)Mathf.Pi, 0));
        for (int i = 0; i < 8; i++) { float angle = i * (Mathf.Pi * 2.0f / 8.0f); float x = Mathf.Cos(angle) * 10.5f; float z = Mathf.Sin(angle) * 10.5f; CreateProp("res://assets/models/props/rock_moss_set_01/rock_moss_set_01.gltf", new Vector3(x, 0, z), new Vector3(0, angle, 0)); }
    }

    private void CreateProp(string modelPath, Vector3 position, Vector3 rotation, bool staticBody = true)
    {
        var scene = GD.Load<PackedScene>(modelPath); if (scene == null) { GD.PrintErr("Falha ao carregar " + modelPath); return; }
        var instance = scene.Instantiate<Node3D>();
        instance.Position = position;
        instance.Rotation = rotation;
        AddChild(instance);
        
        if (staticBody)
        {
            var body = new StaticBody3D();
            var col = new CollisionShape3D();
            col.Shape = new BoxShape3D();
            body.AddChild(col);
            instance.AddChild(body);
        }
    }
    private void CreateAmbientAshParticles()
    {
        GpuParticles3D ashParticles = new GpuParticles3D();
        ashParticles.Name = "AmbientAshParticles";
        ashParticles.Position = new Vector3(0, 6.0f, 0);
        ashParticles.Amount = 150;
        ashParticles.Lifetime = 8.0f;
        ashParticles.VisibilityAabb = new Aabb(new Vector3(-20, -10, -20), new Vector3(40, 20, 40));

        ParticleProcessMaterial ashProc = new ParticleProcessMaterial();
        ashProc.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
        ashProc.EmissionBoxExtents = new Vector3(18.0f, 8.0f, 18.0f);
        ashProc.Direction = new Vector3(-0.3f, -1.0f, 0.2f);
        ashProc.Spread = 45.0f;
        ashProc.InitialVelocityMin = 0.3f;
        ashProc.InitialVelocityMax = 0.8f;
        ashProc.Gravity = new Vector3(0, -0.15f, 0);
        ashProc.ScaleMin = 0.5f;
        ashProc.ScaleMax = 1.5f;

        Gradient ashGrad = new Gradient();
        ashGrad.AddPoint(0.0f, new Color(0.8f, 0.8f, 0.85f, 0.0f));
        ashGrad.AddPoint(0.2f, new Color(0.7f, 0.7f, 0.75f, 0.8f));
        ashGrad.AddPoint(0.8f, new Color(0.5f, 0.5f, 0.55f, 0.6f));
        ashGrad.AddPoint(1.0f, new Color(0.3f, 0.3f, 0.35f, 0.0f));

        GradientTexture1D ashGradTex = new GradientTexture1D();
        ashGradTex.Gradient = ashGrad;
        ashProc.ColorRamp = ashGradTex;
        ashParticles.ProcessMaterial = ashProc;

        SphereMesh ashMesh = new SphereMesh();
        ashMesh.Radius = 0.04f;
        ashMesh.Height = 0.08f;
        
        StandardMaterial3D ashMat = new StandardMaterial3D();
        ashMat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        ashMat.VertexColorUseAsAlbedo = true;
        ashMesh.Material = ashMat;

        ashParticles.DrawPass1 = ashMesh;
        AddChild(ashParticles);
    }
}







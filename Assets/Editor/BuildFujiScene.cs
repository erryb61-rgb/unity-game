using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildFujiScene
{
    private static readonly System.Random Rng = new System.Random(241214);
    private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    private static Mesh coneMesh;
    private static Transform root;

    [MenuItem("Fuji Scene/Rebuild Complete Scene")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
        Mats.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("Fuji Spring World").transform;
        MakeMaterials();
        MakeTerrain();
        MakeLake();
        MakeFuji();
        MakePaths();
        MakeStreamAndBridge();
        MakePagoda();
        MakeVillage();
        MakeTrees();
        MakeFlowerFields();
        MakeLighting();
        MakePlayer();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/FujiSpringWorld.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/FujiSpringWorld.unity", true) };
        AssetDatabase.SaveAssets();
        Debug.Log("FUJI_SCENE_BUILD_SUCCESS: Assets/Scenes/FujiSpringWorld.unity");
    }

    private static Material Mat(string name, Color color, float smooth = 0f, bool transparent = false)
    {
        var m = new Material(Shader.Find("Standard"));
        m.name = name;
        m.color = color;
        m.SetFloat("_Glossiness", smooth);
        if (transparent)
        {
            m.SetFloat("_Mode", 3);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
        }
        string path = "Assets/Materials/" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        Mats[name] = m;
        return m;
    }

    private static void MakeMaterials()
    {
        Mat("Meadow", new Color(.22f, .43f, .17f));
        Mat("DarkGrass", new Color(.20f, .40f, .22f));
        Mat("DirtPath", new Color(.72f, .64f, .46f));
        Mat("Water", new Color(.12f, .42f, .66f), .92f);
        Mat("Mountainside", new Color(.25f, .38f, .52f));
        Mat("Snow", new Color(.93f, .96f, .98f), .35f);
        Mat("Pine", new Color(.10f, .32f, .24f));
        Mat("PineLight", new Color(.16f, .40f, .27f));
        Mat("Trunk", new Color(.24f, .16f, .11f));
        Mat("Cherry", new Color(.96f, .70f, .79f));
        Mat("CherryLight", new Color(1f, .83f, .88f));
        Mat("FlowerPink", new Color(.90f, .12f, .49f));
        Mat("FlowerLight", new Color(1f, .45f, .67f));
        Mat("FlowerWhite", new Color(1f, .79f, .85f));
        Mat("PagodaRed", new Color(.68f, .09f, .06f), .15f);
        Mat("PagodaWhite", new Color(.88f, .83f, .75f));
        Mat("Roof", new Color(.15f, .20f, .22f), .18f);
        Mat("Stone", new Color(.44f, .45f, .43f));
        Mat("Wood", new Color(.39f, .27f, .16f));
        Mat("RoofVillage", new Color(.23f, .26f, .27f));
    }

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static float Height(float x, float z)
    {
        float noise = Mathf.Sin(x * .027f) * Mathf.Cos(z * .032f) * 1.35f + Mathf.Sin(x * .061f + z * .043f) * .45f;
        float lakeD = Mathf.Sqrt(x * x / (153f * 153f) + (z - 82f) * (z - 82f) / (93f * 93f));
        float basin = -5f * (1f - Smooth(.82f, 1.09f, lakeD));
        float eastHill = 19f * Mathf.Exp(-((x - 205f) * (x - 205f) / 8500f + (z - 95f) * (z - 95f) / 11500f));
        float lookoutHill = 14f * Mathf.Exp(-(x * x / 6500f + (z + 85f) * (z + 85f) / 2600f)) * (1f - Smooth(-30f, 10f, z));
        float rim = 14f * Smooth(225f, 310f, Mathf.Abs(x)) + 11f * Smooth(230f, 310f, Mathf.Abs(z));
        return noise + basin + eastHill + lookoutHill + rim;
    }

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        mesh.name = name;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = "Assets/Meshes/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent, bool collider = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    private static void MakeTerrain()
    {
        const int n = 120;
        var v = new Vector3[(n + 1) * (n + 1)];
        var uv = new Vector2[v.Length];
        var t = new int[n * n * 6];
        for (int z = 0; z <= n; z++)
        for (int x = 0; x <= n; x++)
        {
            float px = -320f + x * (640f / n), pz = -320f + z * (640f / n);
            int i = z * (n + 1) + x;
            v[i] = new Vector3(px, Height(px, pz), pz);
            uv[i] = new Vector2(x / 8f, z / 8f);
        }
        int k = 0;
        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            int i = z * (n + 1) + x;
            t[k++] = i; t[k++] = i + n + 1; t[k++] = i + 1;
            t[k++] = i + 1; t[k++] = i + n + 1; t[k++] = i + n + 2;
        }
        var m = new Mesh { indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, triangles = t };
        MeshObject("Walkable Terrain", SaveMesh(m, "Terrain"), Mats["Meadow"], root, true);
    }

    private static void MakeLake()
    {
        var v = new List<Vector3> { new Vector3(0, 1.2f, 82f) };
        var t = new List<int>();
        for (int i = 0; i <= 96; i++)
        {
            float a = i * Mathf.PI * 2f / 96f;
            v.Add(new Vector3(Mathf.Cos(a) * 149f, 1.2f, 82f + Mathf.Sin(a) * 89f));
            if (i > 0) { t.Add(0); t.Add(i + 1); t.Add(i); }
        }
        var m = new Mesh { vertices = v.ToArray(), triangles = t.ToArray() };
        MeshObject("Lake surface", SaveMesh(m, "Lake"), Mats["Water"], root);
    }

    private static void MakeFuji()
    {
        const int sides = 96, rings = 16;
        var mountain = new List<Vector3>();
        var snow = new List<Vector3>();
        for (int r = 0; r <= rings; r++)
        {
            float u = r / (float)rings;
            float radius = Mathf.Lerp(230f, 0f, u);
            float h = 5f + 214f * Mathf.Pow(u, 1.42f);
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                float ridge = Mathf.Sin(a * 11f + 1f) * 4f * (1f - u) + Mathf.Sin(a * 23f) * 2f * (1f - u);
                mountain.Add(new Vector3(Mathf.Cos(a) * radius, h + ridge, 450f + Mathf.Sin(a) * radius));
            }
        }
        var tri = new List<int>();
        for (int r = 0; r < rings; r++)
        for (int s = 0; s < sides; s++)
        {
            int i = r * (sides + 1) + s;
            tri.Add(i); tri.Add(i + sides + 1); tri.Add(i + 1);
            tri.Add(i + 1); tri.Add(i + sides + 1); tri.Add(i + sides + 2);
        }
        var m = new Mesh { indexFormat = IndexFormat.UInt32, vertices = mountain.ToArray(), triangles = tri.ToArray() };
        MeshObject("Mount Fuji volcanic slopes", SaveMesh(m, "FujiMountain"), Mats["Mountainside"], root);
        // A separate upper shell keeps the silhouette snowy from every direction.
        var sv = new List<Vector3>(); var st = new List<int>();
        for (int r = 8; r <= rings; r++)
        for (int s = 0; s <= sides; s++)
        {
            var p = mountain[r * (sides + 1) + s];
            p.y += .35f;
            sv.Add(p);
        }
        for (int r = 0; r < rings - 8; r++)
        for (int s = 0; s < sides; s++)
        {
            int i = r * (sides + 1) + s;
            st.Add(i); st.Add(i + sides + 1); st.Add(i + 1);
            st.Add(i + 1); st.Add(i + sides + 1); st.Add(i + sides + 2);
        }
        MeshObject("Mount Fuji snowcap", SaveMesh(new Mesh { indexFormat = IndexFormat.UInt32, vertices = sv.ToArray(), triangles = st.ToArray() }, "FujiSnow"), Mats["Snow"], root);
    }

    private static GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.SetParent(parent); g.transform.position = pos; g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = name; g.transform.SetParent(parent); g.transform.position = pos; g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static void Ribbon(string name, Vector2[] points, float width, float raise, Material mat, bool flat = false)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 a = points[i], b = points[i + 1];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 3f));
            for (int j = 0; j < steps; j++)
            {
                float q = j / (float)steps;
                Vector2 p = Vector2.Lerp(a, b, q);
                Vector2 d = (b - a).normalized;
                Vector2 side = new Vector2(-d.y, d.x) * width * .5f;
                float y1 = flat ? raise : Height(p.x - side.x, p.y - side.y) + raise;
                float y2 = flat ? raise : Height(p.x + side.x, p.y + side.y) + raise;
                v.Add(new Vector3(p.x - side.x, y1, p.y - side.y));
                v.Add(new Vector3(p.x + side.x, y2, p.y + side.y));
            }
        }
        var last = points[points.Length - 1];
        var dir = (last - points[points.Length - 2]).normalized;
        var n = new Vector2(-dir.y, dir.x) * width * .5f;
        v.Add(new Vector3(last.x - n.x, flat ? raise : Height(last.x - n.x, last.y - n.y) + raise, last.y - n.y));
        v.Add(new Vector3(last.x + n.x, flat ? raise : Height(last.x + n.x, last.y + n.y) + raise, last.y + n.y));
        for (int i = 0; i < v.Count / 2 - 1; i++)
        {
            int k = i * 2; t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3);
        }
        MeshObject(name, SaveMesh(new Mesh { vertices = v.ToArray(), triangles = t.ToArray() }, name.Replace(' ', '_')), mat, root);
    }

    private static void MakePaths()
    {
        var p = Mats["DirtPath"];
        Ribbon("South village to central terrace", new[] { new Vector2(-85,-285), new Vector2(-74,-211), new Vector2(-48,-142), new Vector2(-16,-77), new Vector2(0,-35) }, 7f, .22f, p);
        Ribbon("Lakeside loop", new[] { new Vector2(0,-35), new Vector2(-97,-26), new Vector2(-170,13), new Vector2(-184,85), new Vector2(-150,174), new Vector2(-68,202), new Vector2(55,204), new Vector2(151,173), new Vector2(181,100), new Vector2(161,1), new Vector2(77,-28), new Vector2(0,-35) }, 5f, .26f, p);
        Ribbon("Pagoda ascent", new[] { new Vector2(95,-31), new Vector2(151,-10), new Vector2(185,24), new Vector2(203,75) }, 6f, .28f, p);
        Ribbon("West woodland trail", new[] { new Vector2(-171,20), new Vector2(-212,-20), new Vector2(-245,-70), new Vector2(-273,-130) }, 4.5f, .26f, p);
        Ribbon("Flower field trail", new[] { new Vector2(0,-35), new Vector2(64,-98), new Vector2(146,-157), new Vector2(194,-236) }, 5f, .26f, p);
        Sphere("Stone viewing terrace", new Vector3(0, Height(0,-35)+.08f,-35), new Vector3(26,.35f,18), Mats["Stone"], root);
    }

    private static void MakeStreamAndBridge()
    {
        Ribbon("Woodland stream", new[] { new Vector2(-317,-152), new Vector2(-269,-112), new Vector2(-241,-63), new Vector2(-217,-11), new Vector2(-174,35) }, 11f, .35f, Mats["Water"]);
        Cube("Timber footbridge", new Vector3(-238, Height(-238,-61)+1.2f,-61), new Vector3(29,1.2f,6), Mats["Wood"], root);
        for (int i=0;i<7;i++)
        {
            float x=-251+i*4.3f;
            Cube("Bridge rail post",new Vector3(x,Height(-238,-61)+2.5f,-65),new Vector3(.4f,2.5f,.4f),Mats["Wood"],root);
            Cube("Bridge rail post",new Vector3(x,Height(-238,-61)+2.5f,-57),new Vector3(.4f,2.5f,.4f),Mats["Wood"],root);
        }
    }

    private static void MakePagoda()
    {
        var parent = new GameObject("East - Five Story Pagoda and Cherry Hill").transform;
        parent.SetParent(root);
        float x=205,z=88,y=Height(x,z);
        Cube("Stone plinth",new Vector3(x,y+1.2f,z),new Vector3(29,2.4f,29),Mats["Stone"],parent);
        for (int floor=0;floor<5;floor++)
        {
            float w=20f-floor*2.7f, baseY=y+2.4f+floor*9f;
            Cube("White walls floor "+(floor+1),new Vector3(x,baseY+3.6f,z),new Vector3(w-2.3f,6.7f,w-2.3f),Mats["PagodaWhite"],parent);
            foreach(int sx in new[]{-1,1}) foreach(int sz in new[]{-1,1})
                Cube("Vermilion pillar",new Vector3(x+sx*(w/2-1),baseY+3.5f,z+sz*(w/2-1)),new Vector3(.75f,7.5f,.75f),Mats["PagodaRed"],parent);
            Cube("Red floor beam",new Vector3(x,baseY+7.3f,z),new Vector3(w+.6f,.7f,w+.6f),Mats["PagodaRed"],parent);
            Roof("Curved tiled roof "+(floor+1),new Vector3(x,baseY+8.6f,z),w+7f,parent);
        }
        Cube("Pagoda finial",new Vector3(x,y+54f,z),new Vector3(.7f,9f,.7f),Mats["Roof"],parent,false);
        for(int i=0;i<7;i++) Cube("Stone stair "+i,new Vector3(205,Height(205,21+i*7)+.3f,21+i*7),new Vector3(7,.6f,5.5f),Mats["Stone"],parent);
    }

    private static void Roof(string name,Vector3 center,float width,Transform parent)
    {
        float h=5.2f, e=width*.5f;
        var v=new[] {
            new Vector3(-e,0,-e),new Vector3(e,0,-e),new Vector3(e,0,e),new Vector3(-e,0,e),
            new Vector3(0,h,0),new Vector3(-e*1.08f,.9f,-e*1.08f),new Vector3(e*1.08f,.9f,-e*1.08f),
            new Vector3(e*1.08f,.9f,e*1.08f),new Vector3(-e*1.08f,.9f,e*1.08f)
        };
        var t=new[] {4,1,0,4,2,1,4,3,2,4,0,3, 0,6,5,0,1,6,1,7,6,1,2,7,2,8,7,2,3,8,3,5,8,3,0,5};
        var m=SaveMesh(new Mesh {vertices=v,triangles=t},name.Replace(' ','_'));
        MeshObject(name,m,Mats["Roof"],parent).transform.position=center;
    }

    private static void MakeVillage()
    {
        var parent=new GameObject("South - Village").transform; parent.SetParent(root);
        for(int i=0;i<11;i++)
        {
            float x=-189+(i%4)*43+Range(-6,6),z=-257+(i/4)*39+Range(-5,5);
            float y=Height(x,z);
            var house=new GameObject("Wooden house "+(i+1)).transform; house.SetParent(parent);
            Cube("Walls",new Vector3(x,y+4,z),new Vector3(19,8,15),Mats["PagodaWhite"],house);
            Cube("Dark roof",new Vector3(x,y+9.2f,z),new Vector3(22,2,18),Mats["RoofVillage"],house);
            for(int s=-1;s<=1;s+=2)
                Cube("Timber beam",new Vector3(x+s*8.5f,y+4,z+7.7f),new Vector3(.65f,8,.65f),Mats["Wood"],house);
            Cube("Front door",new Vector3(x,y+2.5f,z+7.62f),new Vector3(3.1f,5,.3f),Mats["Wood"],house);
        }
        Cube("Village gate left",new Vector3(-87,Height(-87,-286)+4,-286),new Vector3(1.2f,8,1.2f),Mats["PagodaRed"],parent);
        Cube("Village gate right",new Vector3(-74,Height(-74,-286)+4,-286),new Vector3(1.2f,8,1.2f),Mats["PagodaRed"],parent);
        Cube("Village gate beam",new Vector3(-80.5f,Height(-80,-286)+8.1f,-286),new Vector3(18,1,1.8f),Mats["PagodaRed"],parent);
    }

    private static float Range(float min,float max) { return min+(float)Rng.NextDouble()*(max-min); }

    private static Mesh Cone()
    {
        if (coneMesh != null) return coneMesh;
        const int n=10; var v=new Vector3[n+2]; var t=new int[n*3];
        v[0]=new Vector3(0,1,0);
        for(int i=0;i<=n;i++) v[i+1]=new Vector3(Mathf.Cos(i*Mathf.PI*2/n),0,Mathf.Sin(i*Mathf.PI*2/n));
        for(int i=0;i<n;i++){t[i*3]=0;t[i*3+1]=i+2;t[i*3+2]=i+1;}
        coneMesh=SaveMesh(new Mesh{vertices=v,triangles=t},"TreeCone"); return coneMesh;
    }

    private static void Pine(float x,float z,float size,Transform parent)
    {
        float y=Height(x,z); var group=new GameObject("Pine").transform; group.SetParent(parent); group.position=new Vector3(x,y,z);
        Cube("Trunk",group.position+new Vector3(0,size*.5f,0),new Vector3(size*.13f,size,size*.13f),Mats["Trunk"],group,false);
        for(int j=0;j<3;j++)
        {
            var g=MeshObject("Needles",Cone(),Mats[j==1?"PineLight":"Pine"],group);
            g.transform.localPosition=new Vector3(0,size*(.55f+j*.25f),0);
            g.transform.localScale=new Vector3(size*(.55f-j*.11f),size*.52f,size*(.55f-j*.11f));
        }
    }

    private static void Cherry(float x,float z,float size,Transform parent)
    {
        float y=Height(x,z); var group=new GameObject("Cherry blossom tree").transform; group.SetParent(parent);
        Cube("Trunk",new Vector3(x,y+size*.35f,z),new Vector3(size*.14f,size*.7f,size*.14f),Mats["Trunk"],group,false);
        for(int i=0;i<6;i++)
        {
            float a=i*Mathf.PI*2/6f;
            Sphere("Blossom crown",new Vector3(x+Mathf.Cos(a)*size*.31f,y+size*(.70f+Range(-.08f,.15f)),z+Mathf.Sin(a)*size*.31f),
                new Vector3(size*.62f,size*.44f,size*.62f),Mats[i%2==0?"Cherry":"CherryLight"],group);
        }
        Sphere("Top blossoms",new Vector3(x,y+size,z),new Vector3(size*.6f,size*.47f,size*.6f),Mats["CherryLight"],group);
    }

    private static void MakeTrees()
    {
        var west=new GameObject("West - Forest").transform;west.SetParent(root);
        var horizon=new GameObject("North - Pine Forest").transform;horizon.SetParent(root);
        var east=new GameObject("East - Cherry Grove").transform;east.SetParent(root);
        for(int i=0;i<950;i++)
        {
            float x=Range(-315,315),z=Range(-305,305);
            float lakeD=Mathf.Sqrt(x*x/(175f*175f)+(z-82)*(z-82)/(116f*116f));
            bool isWest=x<-175 && z>-170 && z<250;
            bool isNorth=z>195 && z<305;
            bool isEast=x>245 && z>-50 && z<255;
            if(lakeD<1.08f || !(isWest||isNorth||isEast)) continue;
            Pine(x,z,Range(11,23),isWest?west:isNorth?horizon:east);
        }
        for(int i=0;i<61;i++)
        {
            float x,z;
            if(i<35){x=Range(150,283);z=Range(-42,208);if(Vector2.Distance(new Vector2(x,z),new Vector2(205,88))<33)continue;}
            else if(i<48){x=Range(-90,90);z=Range(-185,-75);}
            else{x=Range(-210,-45);z=Range(-270,-185);}
            if(Mathf.Sqrt(x*x/(160f*160f)+(z-82)*(z-82)/(100f*100f))<1.08f)continue;
            Cherry(x,z,Range(9,16),east);
        }
    }

    private static void MakeFlowerFields()
    {
        var parent=new GameObject("South - Shibazakura Flower Fields").transform;parent.SetParent(root);
        var groups=new[]{new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
        var tris=new[]{new List<int>(),new List<int>(),new List<int>()};
        for(int i=0;i<15500;i++)
        {
            bool foreground=i<4500;
            float x=foreground?Range(-115,115):Range(20,275);
            float z=foreground?Range(-125,-26):Range(-281,-82);
            // Sweeping beds with a visible winding track through them.
            float w=Mathf.Sin(x*.033f+z*.018f);
            if(w<-.22f || (foreground&&Mathf.Abs(x)<11f) || (!foreground&&Mathf.Abs(x-(110f+(.0f-z)*.31f))<5f))continue;
            float y=Height(x,z)+.37f;
            float s=Range(.8f,1.7f);int c=Rng.Next(3);int k=groups[c].Count;
            groups[c].Add(new Vector3(x-s,y,z-s));groups[c].Add(new Vector3(x+s,y,z-s));
            groups[c].Add(new Vector3(x+s,y,z+s));groups[c].Add(new Vector3(x-s,y,z+s));
            tris[c].Add(k);tris[c].Add(k+3);tris[c].Add(k+1);tris[c].Add(k+1);tris[c].Add(k+3);tris[c].Add(k+2);
        }
        string[] names={"FlowerPink","FlowerLight","FlowerWhite"};
        for(int i=0;i<3;i++)
        {
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32,vertices=groups[i].ToArray(),triangles=tris[i].ToArray()};
            MeshObject("Flower carpet "+names[i],SaveMesh(mesh,"Flowers_"+names[i]),Mats[names[i]],parent);
        }
    }

    private static void MakeLighting()
    {
        var sun=new GameObject("Spring sunlight").AddComponent<Light>();sun.transform.SetParent(root);
        sun.type=LightType.Directional;sun.intensity=1.28f;sun.color=new Color(1f,.94f,.82f);
        sun.transform.rotation=Quaternion.Euler(42f,-35f,0f);sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.76f,.85f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.66f,.81f,.92f);
        RenderSettings.fogStartDistance=650f;RenderSettings.fogEndDistance=1400f;
        RenderSettings.skybox=AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
    }

    private static void MakePlayer()
    {
        var player=new GameObject("Player - First Person Explorer");player.transform.SetParent(root);
        player.transform.position=new Vector3(0,Height(0,-78)+3f,-78);
        var cc=player.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.4f;cc.stepOffset=.35f;
        var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";
        camera.transform.SetParent(player.transform);camera.transform.localPosition=new Vector3(0,.7f,0);
        camera.transform.localRotation=Quaternion.Euler(7f,0f,0f);
        camera.fieldOfView=72f;camera.farClipPlane=1400f;
        camera.gameObject.AddComponent<AudioListener>();
        var walk=player.AddComponent<SceneWalkController>();walk.viewCamera=camera;
        Selection.activeGameObject=player;
    }
}

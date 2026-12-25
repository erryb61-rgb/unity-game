using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FujiRealism
{
    public const string Out="Assets/FujiRealism";
    static System.Random random=new System.Random(1729);
    static Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static int meshIndex;
    static string meshFolder;
    static Transform world;
    public static float Rand(float a,float b){return a+(float)random.NextDouble()*(b-a);}
    static float Smooth(float a,float b,float x){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));}

    [MenuItem("Fuji Scene/Build Detailed Spring World")]
    public static void Build()
    {
        Directory.CreateDirectory(Out+"/Materials");Directory.CreateDirectory(Out+"/Meshes");Directory.CreateDirectory(Out+"/Textures");Directory.CreateDirectory("Assets/Scenes");
        meshFolder=Out+"/Meshes/Build_"+DateTime.Now.ToString("yyyyMMdd_HHmmss");Directory.CreateDirectory(meshFolder);
        AssetDatabase.Refresh();random=new System.Random(1729);meshIndex=0;materials.Clear();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        world=new GameObject("FUJI | Detailed Spring Landscape").transform;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.runInBackground=true;
        QualitySettings.antiAliasing=4;QualitySettings.shadowDistance=180;QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
        QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowCascades=4;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        ImportScans();
        Terrain();Mountain();Paths();Lake();Rocks();
        FujiArchitecture.Build(world);
        FujiVegetation.Build(world);
        Lighting();Player();
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/FujiSpringWorld.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/FujiSpringWorld.unity",true)};
        AssetDatabase.SaveAssets();
        if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(0,5,50),Quaternion.Euler(25,0,0),250);
        Debug.Log("FUJI_REALISM_BUILD_SUCCESS");
    }

    public static float Ground(float x,float z)
    {
        float d=Mathf.Sqrt(x*x/(151*151f)+(z-82)*(z-82)/(92*92f));
        float n=(Mathf.PerlinNoise(x*.014f+14,z*.014f+7)-.5f)*3.2f+(Mathf.PerlinNoise(x*.073f+4,z*.073f+16)-.5f)*.7f;
        float y=2+n-7*(1-Smooth(.83f,1.14f,d));
        float hill=20*Mathf.Exp(-((x-205)*(x-205)/7000f+(z-88)*(z-88)/10500f));
        float rim=21*Smooth(245,325,Mathf.Abs(x))+18*Smooth(235,325,Mathf.Abs(z));
        float lookout=9f*Mathf.Exp(-(x*x/2000f+(z+59)*(z+59)/1500f))*(1-Smooth(-25,3,z));
        return y+hill+rim+lookout;
    }

    public static Material Material(string name,Color color,float smooth=0)
    {
        if(materials.ContainsKey(name))return materials[name];
        string path=Out+"/Materials/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
        mat.shader=Shader.Find("Standard");mat.color=color;mat.SetFloat("_Glossiness",smooth);mat.enableInstancing=true;
        materials[name]=mat;return mat;
    }
    public static Material Cutout(string name,Texture2D tex,Color color)
    {
        var mat=Material(name,color,.05f);mat.shader=Shader.Find("Fuji/Foliage");
        if(mat.shader==null)mat.shader=Shader.Find("Standard");
        mat.mainTexture=tex;mat.SetFloat("_Cutoff",.36f);
        mat.EnableKeyword("_ALPHATEST_ON");mat.SetFloat("_Mode",1);mat.SetInt("_SrcBlend",1);mat.SetInt("_DstBlend",0);mat.SetInt("_ZWrite",1);
        mat.renderQueue=2450;return mat;
    }
    public static Texture2D SaveTexture(Texture2D tex,string name)
    {
        string path=Out+"/Textures/"+name+".png";File.WriteAllBytes(path,tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;imp.anisoLevel=8;
        imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static Mesh SaveMesh(Mesh mesh,string name)
    {
        mesh.name=name;mesh.RecalculateNormals();mesh.RecalculateBounds();
        if(mesh.uv.Length==mesh.vertexCount)mesh.RecalculateTangents();
        string safe=name.Replace('/','_').Replace(' ','_');
        string path=meshFolder+"/"+(meshIndex++).ToString("D4")+"_"+safe+".asset";
        mesh.name=System.IO.Path.GetFileNameWithoutExtension(path);
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old!=null){EditorUtility.CopySerialized(mesh,old);return old;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    public static GameObject MeshGO(string name,Mesh mesh,Material mat,Transform parent,bool collider=false)
    {
        var go=new GameObject(name);go.transform.SetParent(parent);go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collider)go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
    }
    public static GameObject Cube(string name,Vector3 pos,Vector3 scale,Material mat,Transform parent,bool collider=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent);go.transform.position=pos;go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=mat;if(!collider)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
    }
    static Texture2D Texture(string name){return AssetDatabase.LoadAssetAtPath<Texture2D>(Out+"/Textures/"+name+".jpg");}
    static void ImportScans()
    {
        foreach(string p in Directory.GetFiles(Out+"/Textures","*.jpg"))
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(p);if(imp==null)continue;
            imp.anisoLevel=8;imp.maxTextureSize=2048;
            if(p.Contains("nor_gl")){imp.textureType=TextureImporterType.NormalMap;imp.sRGBTexture=false;}
            imp.SaveAndReimport();
        }
    }
    static Material Scanned(string name,string tex,Color tint,float tiling=1)
    {
        var m=Material(name,tint,.12f);m.mainTexture=Texture(tex+"_Diffuse");m.SetTexture("_BumpMap",Texture(tex+"_nor_gl"));m.EnableKeyword("_NORMALMAP");
        m.mainTextureScale=Vector2.one*tiling;m.SetTextureScale("_BumpMap",Vector2.one*tiling);return m;
    }
    static void Terrain()
    {
        const int n=256;var v=new Vector3[(n+1)*(n+1)];var uv=new Vector2[v.Length];var t=new int[n*n*6];
        for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)
        {
            float px=-330+x*660f/n,pz=-330+z*660f/n;int i=z*(n+1)+x;
            v[i]=new Vector3(px,Ground(px,pz),pz);uv[i]=new Vector2(px*.15f,pz*.15f);
        }
        int k=0;for(int z=0;z<n;z++)for(int x=0;x<n;x++){int i=z*(n+1)+x;t[k++]=i;t[k++]=i+n+1;t[k++]=i+1;t[k++]=i+1;t[k++]=i+n+1;t[k++]=i+n+2;}
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32,vertices=v,uv=uv,triangles=t};
        var m=Material("Scanned grass earth",new Color(.65f,.85f,.57f));m.shader=Shader.Find("Fuji/LayeredGround");
        m.SetTexture("_MainTex",Texture("grass_ground_Diffuse"));m.SetTexture("_BumpMap",Texture("grass_ground_nor_gl"));
        m.SetTexture("_RockTex",Texture("rock_boulder_cracked_Diffuse"));m.SetTexture("_RockNormal",Texture("rock_boulder_cracked_nor_gl"));
        MeshGO("Continuous sculpted ground",SaveMesh(mesh,"Terrain"),m,world,true);
    }
    static void Mountain()
    {
        const int ns=320,nr=128;var v=new Vector3[(ns+1)*(nr+1)];var uv=new Vector2[v.Length];var t=new int[ns*nr*6];
        for(int r=0;r<=nr;r++)for(int s=0;s<=ns;s++)
        {
            float a=s*Mathf.PI*2/ns,u=r/(float)nr;float radius=14+506*Mathf.Pow(1-u,.87f);
            float g=(Mathf.Sin(a*57+u*4)*.6f+Mathf.Sin(a*113-u*6)*.23f+Mathf.Sin(a*23+u*2)*.7f);
            radius+=g*12*Mathf.Sin(u*Mathf.PI);radius*=1+.025f*Mathf.Sin(a*3)+.01f*Mathf.Sin(a*7);float yy=9+360*Mathf.Pow(u,1.19f);
            yy+=(Mathf.PerlinNoise(Mathf.Cos(a)*u*13+20,Mathf.Sin(a)*u*13+20)-.5f)*12*Mathf.Sin(u*Mathf.PI);
            if(u>.97f)yy-=7*Smooth(.97f,1,u);
            int i=r*(ns+1)+s;v[i]=new Vector3(Mathf.Cos(a)*radius,yy,1100+Mathf.Sin(a)*radius);uv[i]=new Vector2(s/10f,u*30);
        }
        int k=0;for(int r=0;r<nr;r++)for(int s=0;s<ns;s++){int i=r*(ns+1)+s;t[k++]=i;t[k++]=i+ns+1;t[k++]=i+1;t[k++]=i+1;t[k++]=i+ns+1;t[k++]=i+ns+2;}
        var mat=Material("Fuji ridged volcanic snow",Color.white);mat.shader=Shader.Find("Fuji/VolcanicSnow");mat.mainTexture=Texture("rock_boulder_cracked_Diffuse");mat.SetTexture("_BumpMap",Texture("rock_boulder_cracked_nor_gl"));
        if(!FujiDemMountain.Build(world,mat))
            MeshGO("Fuji | eroded ridges and irregular snowline",SaveMesh(new Mesh{indexFormat=IndexFormat.UInt32,vertices=v,uv=uv,triangles=t},"Fuji erosion mesh"),mat,world);
        // Distant undulating foothills fully surround the playable terrain.
        for(int h=0;h<3;h++)
        {
            int count=192;var vv=new Vector3[(count+1)*2];var tt=new int[count*6];
            float rad=410+h*100;
            for(int i=0;i<=count;i++)
            {
                float a=i*2*Mathf.PI/count;float top=24+Mathf.PerlinNoise(Mathf.Cos(a)*3+h*3,Mathf.Sin(a)*3+4)*55;
                vv[i*2]=new Vector3(Mathf.Cos(a)*rad,top,Mathf.Sin(a)*rad+70);
                vv[i*2+1]=new Vector3(Mathf.Cos(a)*(rad+110),-12,Mathf.Sin(a)*(rad+110)+70);
                if(i<count){int j=i*2,l=i*6;tt[l]=j;tt[l+1]=j+2;tt[l+2]=j+1;tt[l+3]=j+2;tt[l+4]=j+3;tt[l+5]=j+1;}
            }
            MeshGO("Surrounding wooded ridgeline "+h,SaveMesh(new Mesh{vertices=vv,triangles=tt},"Foothills"+h),Material("Distant hill "+h,Color.Lerp(new Color(.08f,.19f,.12f),new Color(.20f,.30f,.33f),h*.25f)),world);
        }
    }
    static void Path(string name,Vector2[] points,float width,Material mat)
    {
        var vv=new List<Vector3>();var uv=new List<Vector2>();var tt=new List<int>();float distance=0;
        for(int seg=0;seg<points.Length-1;seg++)
        {
            Vector2 a=points[seg],b=points[seg+1],d=(b-a).normalized,n=new Vector2(-d.y,d.x)*width*.5f;
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/1.2f);
            for(int s=0;s<steps;s++)
            {
                var p=Vector2.Lerp(a,b,s/(float)steps);distance+=Vector2.Distance(a,b)/steps;
                for(int side=-1;side<=1;side+=2){Vector2 q=p+n*side;vv.Add(new Vector3(q.x,Ground(q.x,q.y)+.055f,q.y));uv.Add(new Vector2(side<0?0:1,distance*.18f));}
            }
        }
        for(int i=0;i<vv.Count/2-1;i++){int j=i*2;tt.Add(j);tt.Add(j+1);tt.Add(j+2);tt.Add(j+1);tt.Add(j+3);tt.Add(j+2);}
        MeshGO(name,SaveMesh(new Mesh{indexFormat=IndexFormat.UInt32,vertices=vv.ToArray(),triangles=tt.ToArray(),uv=uv.ToArray()},name),mat,world);
    }
    static void Paths()
    {
        var dirt=Scanned("Gravel path","rocky_trail",new Color(.83f,.78f,.67f));
        Path("Village path",new[]{new Vector2(-83,-300),new Vector2(-75,-220),new Vector2(-53,-150),new Vector2(-20,-80),new Vector2(0,-35)},5,dirt);
        var ring=new Vector2[81];for(int i=0;i<=80;i++){float a=i*2*Mathf.PI/80;ring[i]=new Vector2(Mathf.Cos(a)*174,82+Mathf.Sin(a)*110);}
        Path("Lakeshore gravel loop",ring,4.4f,dirt);
        Path("Pagoda trail",new[]{new Vector2(0,-35),new Vector2(90,-27),new Vector2(159,3),new Vector2(202,38),new Vector2(205,80)},5,dirt);
        Path("Flower meadow path",new[]{new Vector2(-53,-150),new Vector2(45,-125),new Vector2(122,-176),new Vector2(193,-260)},4,dirt);
        Path("Woodland footpath",new[]{new Vector2(-174,38),new Vector2(-212,-14),new Vector2(-238,-61),new Vector2(-272,-145)},3.2f,dirt);
        // Solid viewing apron with varied stone blocks, positioned at the south shore.
        var stone=Material("Architecture_GraniteMasonry",new Color(.43f,.445f,.41f),.08f);
        for(int z=0;z<5;z++)for(int x=0;x<12;x++)
        {
            float px=(x-5.5f)*1.8f,pz=-43+z*1.6f;
            var go=Cube("Terrace stone slab",new Vector3(px,Ground(px,pz)-.03f,pz),new Vector3(1.75f,.3f,1.55f),stone,world);
            go.transform.Rotate(0,Rand(-.8f,.8f),0);
        }
    }
    static void Lake()
    {
        const int n=256;var vv=new Vector3[n+2];var uv=new Vector2[n+2];var tt=new int[n*3];
        vv[0]=new Vector3(0,.8f,82);
        for(int i=0;i<=n;i++){float a=i*Mathf.PI*2/n;float edge=1+.012f*Mathf.Sin(a*11)+.008f*Mathf.Sin(a*23);vv[i+1]=new Vector3(Mathf.Cos(a)*155*edge,.8f,82+Mathf.Sin(a)*94*edge);uv[i+1]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));if(i<n){tt[i*3]=0;tt[i*3+1]=i+2;tt[i*3+2]=i+1;}}
        var mat=Material("Lake reflective water",new Color(.08f,.24f,.30f),.95f);mat.shader=Shader.Find("Fuji/Water");
        mat.SetColor("_DeepColor",new Color(.035f,.14f,.23f));mat.SetColor("_ShallowColor",new Color(.13f,.29f,.27f));mat.SetFloat("_ReflectionStrength",.68f);
        var water=MeshGO("Lake | planar reflected water",SaveMesh(new Mesh{vertices=vv,uv=uv,triangles=tt},"Water"),mat,world);
        water.layer=4;water.AddComponent<FujiWaterReflection>();
        // A narrow stream winds through the west forest.
        var sv=new List<Vector3>();var st=new List<int>();
        for(int i=0;i<=150;i++)
        {
            float u=i/150f,z=Mathf.Lerp(-185,24,u),x=-282+u*112+Mathf.Sin(u*10)*6;
            for(int s=-1;s<=1;s+=2)sv.Add(new Vector3(x+s*3.5f,Ground(x,z)+.12f,z));
            if(i<150){int j=i*2;st.Add(j);st.Add(j+2);st.Add(j+1);st.Add(j+1);st.Add(j+2);st.Add(j+3);}
        }
        var streamMat=Material("Stream water",new Color(.17f,.32f,.32f),.88f);streamMat.SetFloat("_Metallic",.3f);
        MeshGO("West | shaded woodland stream",SaveMesh(new Mesh{vertices=sv.ToArray(),triangles=st.ToArray()},"Stream"),streamMat,world);
    }
    static Mesh RockMesh()
    {
        const int lon=12,lat=8;var vv=new Vector3[(lon+1)*(lat+1)];var uv=new Vector2[vv.Length];var tt=new List<int>();
        for(int j=0;j<=lat;j++)for(int i=0;i<=lon;i++)
        {
            float a=i*Mathf.PI*2/lon,b=j*Mathf.PI/lat;
            Vector3 p=new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a));
            float noise=Mathf.PerlinNoise(p.x*3+12,p.z*3+p.y+7)*.32f+.82f;int k=j*(lon+1)+i;vv[k]=p*noise;uv[k]=new Vector2(i/(float)lon,j/(float)lat);
            if(i<lon&&j<lat){tt.Add(k);tt.Add(k+1);tt.Add(k+lon+1);tt.Add(k+1);tt.Add(k+lon+2);tt.Add(k+lon+1);}
        }
        return SaveMesh(new Mesh{vertices=vv,uv=uv,triangles=tt.ToArray()},"Weathered boulder");
    }
    static void Rocks()
    {
        var mesh=RockMesh();var mat=Scanned("Photoscanned boulder","rock_boulder_cracked",new Color(.49f,.57f,.64f));
        for(int i=0;i<255;i++)
        {
            float a=Rand(0,Mathf.PI*2),rad=Rand(1.04f,1.15f);float x=Mathf.Cos(a)*155*rad,z=82+Mathf.Sin(a)*94*rad;
            float sz=Rand(.5f,2.6f);
            var g=MeshGO("Shore boulder",mesh,mat,world,i<35);g.transform.position=new Vector3(x,Ground(x,z)+sz*.15f,z);g.transform.localScale=new Vector3(sz*1.2f,sz*.7f,sz);g.transform.rotation=Quaternion.Euler(Rand(-12,12),Rand(0,360),Rand(-12,12));
        }
    }
    static void Lighting()
    {
        var sun=new GameObject("Sun | clear spring morning").AddComponent<Light>();sun.transform.SetParent(world);sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(43,-38,0);sun.color=new Color(1,.956f,.88f);sun.intensity=1.12f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.85f;
        RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.39f,.51f,.68f);RenderSettings.ambientEquatorColor=new Color(.37f,.40f,.40f);RenderSettings.ambientGroundColor=new Color(.19f,.20f,.15f);
        var sky=Material("Spring atmospheric sky",Color.white);sky.shader=Shader.Find("Skybox/Procedural");sky.SetFloat("_SunDisk",2);sky.SetFloat("_SunSize",.025f);sky.SetFloat("_AtmosphereThickness",.75f);sky.SetColor("_SkyTint",new Color(.43f,.55f,.68f));sky.SetColor("_GroundColor",new Color(.21f,.24f,.22f));sky.SetFloat("_Exposure",1.05f);
        RenderSettings.skybox=sky;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00048f;RenderSettings.fogColor=new Color(.55f,.67f,.77f);
        var probe=new GameObject("Lake environment reflection").AddComponent<ReflectionProbe>();probe.transform.SetParent(world);probe.transform.position=new Vector3(0,9,70);probe.size=new Vector3(650,180,650);probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;probe.resolution=128;probe.boxProjection=true;
    }
    static void Player()
    {
        var player=new GameObject("Player | Lakeside Explorer");player.transform.SetParent(world);player.transform.position=new Vector3(-1,Ground(-1,-54)+1.2f,-54);player.transform.rotation=Quaternion.Euler(0,7,0);
        var cc=player.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.35f;cc.stepOffset=.45f;
        var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.SetParent(player.transform);camera.transform.localPosition=new Vector3(0,.65f,0);camera.transform.localRotation=Quaternion.Euler(3,0,0);camera.fieldOfView=66;camera.farClipPlane=2400;camera.nearClipPlane=.15f;camera.allowHDR=true;camera.depthTextureMode=DepthTextureMode.Depth;
        camera.gameObject.AddComponent<AudioListener>();var walk=player.AddComponent<SceneWalkController>();walk.viewCamera=camera;walk.walkSpeed=5.2f;walk.runSpeed=10;
        var grade=camera.gameObject.AddComponent<FujiColorGrade>();grade.shader=Shader.Find("Fuji/ColorGrade");
        foreach(var r in UnityEngine.Object.FindObjectsOfType<FujiWaterReflection>())r.sourceCamera=camera;
        Selection.activeGameObject=player;
    }
}

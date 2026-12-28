using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>Controller-driven leather glove, stitched cuff and temporary arm column. +Z is the punch direction.</summary>
    public static class LakeGloveArt
    {
        public const string ArmPlaceholderName = "Arm placeholder cylinder";

        struct Section
        {
            public float z, x, y, rx, ry;
            public Section(float z, float rx, float ry, float y = 0, float x = 0)
            { this.z = z; this.x = x; this.y = y; this.rx = rx; this.ry = ry; }
        }

        public static GameObject Create(bool left)
        {
            var root = new GameObject(left ? "Left controller glove and arm placeholder" : "Right controller glove and arm placeholder");
            var owner = root.AddComponent<LakeGloveResources>();
            float side = left ? 1f : -1f;
            Texture2D leatherColor, leatherNormal;
            Grain(false, out leatherColor, out leatherNormal);
            owner.Own(leatherColor); owner.Own(leatherNormal);
            var leather = Material("Worn black leather", new Color(.105f,.093f,.084f), .41f, .08f, leatherColor, leatherNormal, .55f, owner);
            var ivory = Material("Warm ivory leather inset", new Color(.78f,.72f,.60f), .37f, .02f, leatherColor, leatherNormal, .38f, owner);
            var trim = Material("Champagne leather piping", new Color(.48f,.33f,.12f), .60f, .58f, null, null, 0, owner);
            var thread = Material("Waxed seam thread", new Color(.53f,.43f,.29f), .27f, .03f, null, null, 0, owner);
            var lining = Material("Dark woven cuff lining", new Color(.022f,.022f,.021f), .16f, 0, leatherColor, leatherNormal, .35f, owner);
            var armColumn = Material("Temporary matte arm column", new Color(.69f,.52f,.42f), .19f, 0, null, null, 0, owner);

            // A raised back of hand, domed fist and slightly flattened palm, not nested sphere primitives.
            Section[] fist = {
                new Section(-.069f,.042f,.034f,-.007f),
                new Section(-.052f,.057f,.044f,-.002f),
                new Section(-.030f,.069f,.056f,.008f),
                new Section(.002f,.079f,.066f,.015f),
                new Section(.035f,.085f,.072f,.018f),
                new Section(.067f,.086f,.068f,.020f),
                new Section(.096f,.077f,.059f,.019f),
                new Section(.121f,.059f,.044f,.017f),
                new Section(.138f,.029f,.022f,.015f),
                new Section(.143f,.002f,.002f,.015f)
            };
            Part("Sculpted leather fist", root.transform, Lathe(fist, 64, 4, .87f), leather, owner);

            // Ivory panel wraps around the inner palm, retaining the dark leather back seen by the player.
            var patch = Patch(fist, -1.10f, .78f, 1, 7, side);
            Part("Curved ivory palm and side panel", root.transform, patch, ivory, owner);
            var patchEdge = new List<Vector3>();
            for(int j=1;j<=7;j++) patchEdge.Add(Surface(fist[j],-1.10f,side,.0014f));
            for(int i=0;i<=26;i++) patchEdge.Add(Surface(fist[7],Mathf.Lerp(-1.10f,.78f,i/26f),side,.0014f));
            for(int j=7;j>=1;j--) patchEdge.Add(Surface(fist[j],.78f,side,.0014f));
            for(int i=0;i<=26;i++) patchEdge.Add(Surface(fist[1],Mathf.Lerp(.78f,-1.10f,i/26f),side,.0014f));
            ThreadLine("Palm panel fine piping", root.transform, patchEdge.ToArray(), .0012f, thread, owner, true);
            StitchPath("Palm panel needle stitching", root.transform, patchEdge.ToArray(), .006f, .0011f, thread, owner);

            // Bent, tucked thumb with an asymmetric root and a rounded distal pad.
            var thumb = new[] {
                new Section(-.045f,.009f,.012f,-.033f,side*.052f),
                new Section(-.029f,.024f,.028f,-.035f,side*.070f),
                new Section(-.003f,.030f,.033f,-.030f,side*.083f),
                new Section(.025f,.028f,.031f,-.022f,side*.088f),
                new Section(.050f,.023f,.027f,-.011f,side*.085f),
                new Section(.069f,.014f,.017f,-.001f,side*.078f),
                new Section(.078f,.002f,.003f,.003f,side*.073f)
            };
            Part("Tucked thumb leather", root.transform, Lathe(thumb,40,4,.95f), leather, owner);
            var thumbSeam = new List<Vector3>();
            for(int j=1;j<thumb.Length-1;j++) thumbSeam.Add(new Vector3(thumb[j].x+side*thumb[j].rx*.45f,thumb[j].y-thumb[j].ry*.89f,thumb[j].z));
            ThreadLine("Thumb seam",root.transform,thumbSeam.ToArray(),.0011f,thread,owner,false);

            Section[] cuff = {
                new Section(-.151f,.043f,.035f,-.010f),
                new Section(-.145f,.054f,.044f,-.009f),
                new Section(-.131f,.058f,.046f,-.008f),
                new Section(-.085f,.057f,.046f,-.007f),
                new Section(-.067f,.049f,.039f,-.006f)
            };
            Part("Padded wrist cuff",root.transform,Lathe(cuff,64,3,.68f),leather,owner);
            Part("Recessed wrist lining",root.transform,Lathe(new[]{new Section(-.155f,.041f,.033f,-.010f),new Section(-.143f,.042f,.034f,-.010f)},48,2,1),lining,owner);
            // One broad fitted strap with restrained fine piping and two stitch rows.
            var strap = new[]{new Section(-.133f,.0595f,.0475f,-.008f),new Section(-.124f,.060f,.048f,-.008f),new Section(-.086f,.059f,.048f,-.007f),new Section(-.080f,.057f,.046f,-.007f)};
            Part("Wide leather fastening strap",root.transform,Lathe(strap,64,2,.73f),leather,owner);
            foreach(float z in new[]{-.132f,-.082f})
            {
                var ring=Oval(z,.0602f,.0488f,-.008f,72);
                ThreadLine("Fine gold cuff piping",root.transform,ring,.0018f,trim,owner,true);
                StitchPath("Cuff stitch row",root.transform,Oval(z+(.108f+z>0?-.005f:.005f),.0608f,.0494f,-.008f,72),.007f,.0009f,thread,owner);
            }
            // Subtle raised ridge at the fastening edge rather than a flat cylinder band.
            var fastening = new[]{new Vector3(side*.049f,-.039f,-.130f),new Vector3(side*.055f,-.025f,-.126f),new Vector3(side*.057f,-.020f,-.085f),new Vector3(side*.050f,-.038f,-.081f)};
            ThreadLine("Strap fastening edge",root.transform,fastening,.0020f,trim,owner,false);

            // A simple constant-radius column is intentional until tracked arms or an avatar are added.
            // Its wrist end remains at -.139 so desktop extension stays anchored inside the glove cuff.
            Part(ArmPlaceholderName,root.transform,Cylinder(-.525f,-.139f,.033f,-.010f,40),armColumn,owner);
            return root;
        }

        static Mesh Cylinder(float from,float to,float radius,float centerY,int sides)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int ring=0;ring<2;ring++)for(int i=0;i<=sides;i++)
            {
                float angle=2*Mathf.PI*i/sides;
                vertices.Add(new Vector3(radius*Mathf.Cos(angle),centerY+radius*Mathf.Sin(angle),ring==0?from:to));
                uv.Add(new Vector2(i/(float)sides,ring));
                if(ring==0&&i<sides){int a=i,b=i+1,c=i+sides+1,d=c+1;triangles.AddRange(new[]{a,b,c,b,d,c});}
            }
            // Separate end-cap vertices retain flat ends and smooth cylindrical sides.
            for(int cap=0;cap<2;cap++)
            {
                float z=cap==0?from:to;int center=vertices.Count;
                vertices.Add(new Vector3(0,centerY,z));uv.Add(new Vector2(.5f,.5f));
                for(int i=0;i<=sides;i++)
                {
                    float angle=2*Mathf.PI*i/sides,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                    vertices.Add(new Vector3(radius*c,centerY+radius*s,z));uv.Add(new Vector2(.5f+c*.5f,.5f+s*.5f));
                    if(i<sides){int a=center+1+i,b=a+1;if(cap==0)triangles.AddRange(new[]{center,b,a});else triangles.AddRange(new[]{center,a,b});}
                }
            }
            return Finish(vertices,uv,triangles);
        }

        static Material Material(string name,Color color,float smooth,float metallic,Texture2D albedo,Texture2D normal,float strength,LakeGloveResources owner)
        {
            var shader=Shader.Find("Standard");if(!shader)shader=Shader.Find("Diffuse");
            var m=new Material(shader){name=name,color=color};m.SetFloat("_Glossiness",smooth);m.SetFloat("_Metallic",metallic);
            if(albedo){m.mainTexture=albedo;m.mainTextureScale=new Vector2(2.3f,2.5f);}
            if(normal){m.SetTexture("_BumpMap",normal);m.SetTextureScale("_BumpMap",new Vector2(2.3f,2.5f));m.SetFloat("_BumpScale",strength);m.EnableKeyword("_NORMALMAP");}
            owner.Own(m);return m;
        }

        static void Grain(bool skin,out Texture2D color,out Texture2D normal)
        {
            const int n=384;var height=new float[n*n];var pixels=new Color[n*n];var normals=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                float broad=Mathf.PerlinNoise(u*11+4,v*11+8),fine=Mathf.PerlinNoise(u*113+7,v*113+3);
                float grain=Mathf.PerlinNoise(u*197+19,v*197+9);
                float crease=Mathf.Pow(Mathf.Abs(Mathf.PerlinNoise(u*34+3,v*31+11)-.5f)*2f,2f);
                float h=skin?.53f+.12f*fine+.05f*grain:.35f+.34f*fine+.12f*grain-.18f*crease;
                height[y*n+x]=h;
                if(skin)
                {
                    float tint=.85f+.16f*broad+.035f*grain;
                    pixels[y*n+x]=new Color(tint, tint*(.97f+.025f*fine),tint*.94f,1);
                }
                else
                {
                    float value=.65f+.20f*broad+.14f*fine-.065f*crease;
                    pixels[y*n+x]=new Color(value,value*.985f,value*.96f,1);
                }
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=(height[y*n+(x+1)%n]-height[y*n+(x+n-1)%n])*(skin?.65f:2.4f);
                float dy=(height[((y+1)%n)*n+x]-height[((y+n-1)%n)*n+x])*(skin?.65f:2.4f);
                var norm=new Vector3(-dx,-dy,1).normalized;normals[y*n+x]=new Color(norm.x*.5f+.5f,norm.y*.5f+.5f,norm.z*.5f+.5f,1);
            }
            color=new Texture2D(n,n,TextureFormat.RGBA32,true,false){name=skin?"Original skin tone microtexture":"Original worn leather grain",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            color.SetPixels(pixels);color.Apply(true,true);
            normal=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name=skin?"Skin micro-normal":"Leather pore normal",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            normal.SetPixels(normals);normal.Apply(true,true);
        }

        static Mesh Lathe(Section[] profile,int radial,int subdivisions,float roundness)
        {
            var rings=new List<Section>();
            for(int k=0;k<profile.Length-1;k++)for(int s=0;s<subdivisions;s++)
            {
                float t=s/(float)subdivisions;
                rings.Add(Interpolate(profile,k,t));
            }
            rings.Add(profile[profile.Length-1]);
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int j=0;j<rings.Count;j++)for(int i=0;i<=radial;i++)
            {
                float a=i/(float)radial*Mathf.PI*2,c=Mathf.Cos(a),s=Mathf.Sin(a);
                // Superellipse gently flattens the palm and broadens the fist without a box silhouette.
                float px=Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),roundness),py=Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),roundness);
                var sec=rings[j];float wrinkle=1f+.004f*Mathf.Sin(a*11+sec.z*98);
                vertices.Add(new Vector3(sec.x+sec.rx*px*wrinkle,sec.y+sec.ry*py*wrinkle,sec.z));
                uv.Add(new Vector2(i/(float)radial,j/(float)(rings.Count-1)));
                if(j<rings.Count-1 && i<radial){int a0=j*(radial+1)+i,b=a0+1,c0=a0+radial+1,d=c0+1;triangles.AddRange(new[]{a0,b,c0,b,d,c0});}
            }
            int start=vertices.Count;vertices.Add(new Vector3(rings[0].x,rings[0].y,rings[0].z));uv.Add(new Vector2(.5f,0));
            int end=vertices.Count;var last=rings[rings.Count-1];vertices.Add(new Vector3(last.x,last.y,last.z));uv.Add(new Vector2(.5f,1));
            for(int i=0;i<radial;i++){triangles.AddRange(new[]{start,i+1,i,end,(rings.Count-1)*(radial+1)+i,(rings.Count-1)*(radial+1)+i+1});}
            return Finish(vertices,uv,triangles);
        }

        static Section Interpolate(Section[] p,int k,float t)
        {
            // Smooth cubic interpolation removes the conspicuous stacked-ring transition.
            var a=p[Mathf.Max(0,k-1)];var b=p[k];var c=p[k+1];var d=p[Mathf.Min(p.Length-1,k+2)];
            return new Section(Cubic(a.z,b.z,c.z,d.z,t),Mathf.Max(.0005f,Cubic(a.rx,b.rx,c.rx,d.rx,t)),Mathf.Max(.0005f,Cubic(a.ry,b.ry,c.ry,d.ry,t)),Cubic(a.y,b.y,c.y,d.y,t),Cubic(a.x,b.x,c.x,d.x,t));
        }
        static float Cubic(float a,float b,float c,float d,float t){return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);}
        static Vector3 Surface(Section s,float a,float side,float extra){float c=Mathf.Cos(a),q=Mathf.Sin(a);return new Vector3(side*(s.rx+extra)*Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.87f),s.y+(s.ry+extra)*Mathf.Sign(q)*Mathf.Pow(Mathf.Abs(q),.87f),s.z);}

        static Mesh Patch(Section[] profile,float from,float to,int first,int last,float side)
        {
            const int across=30;const int along=28;var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int y=0;y<=along;y++)
            {
                float pf=Mathf.Lerp(first,last,y/(float)along);int k=Mathf.Min(profile.Length-2,Mathf.FloorToInt(pf));var s=Interpolate(profile,k,pf-k);
                for(int x=0;x<=across;x++)
                {
                    v.Add(Surface(s,Mathf.Lerp(from,to,x/(float)across),side,.0011f));uv.Add(new Vector2(x/(float)across,y/(float)along));
                    if(x<across&&y<along){int a=y*(across+1)+x,b=a+1,c=a+across+1,d=c+1;if(side>0)ix.AddRange(new[]{a,b,c,b,d,c});else ix.AddRange(new[]{a,c,b,b,c,d});}
                }
            }
            return Finish(v,uv,ix);
        }
        static Vector3[] Oval(float z,float rx,float ry,float cy,int samples)
        {
            var path=new Vector3[samples+1];for(int i=0;i<=samples;i++){float a=2*Mathf.PI*i/samples,c=Mathf.Cos(a),s=Mathf.Sin(a);path[i]=new Vector3(rx*Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.73f),cy+ry*Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.73f),z);}return path;
        }
        static void ThreadLine(string name,Transform parent,Vector3[] path,float radius,Material material,LakeGloveResources owner,bool closed)
        {
            if(path.Length<2)return;var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int j=0;j<path.Length;j++)
            {
                var tangent=(path[Mathf.Min(path.Length-1,j+1)]-path[Mathf.Max(0,j-1)]).normalized;
                if(tangent.sqrMagnitude<.1f)tangent=Vector3.forward;
                var n=Vector3.Cross(tangent,Vector3.forward).normalized;if(n.sqrMagnitude<.1f)n=Vector3.up;
                var b=Vector3.Cross(tangent,n).normalized;
                for(int i=0;i<=5;i++){float a=2*Mathf.PI*i/5;v.Add(path[j]+(n*Mathf.Cos(a)+b*Mathf.Sin(a))*radius);uv.Add(new Vector2(i/5f,j/(float)path.Length));if(j<path.Length-1&&i<5){int q=j*6+i;ix.AddRange(new[]{q,q+1,q+6,q+1,q+7,q+6});}}
            }
            Part(name,parent,Finish(v,uv,ix),material,owner);
        }

        static void StitchPath(string name,Transform parent,Vector3[] path,float pitch,float thickness,Material material,LakeGloveResources owner)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();float carry=0;
            for(int i=0;i<path.Length-1;i++)
            {
                Vector3 a=path[i],b=path[i+1],d=b-a;float length=d.magnitude;if(length<.0001f)continue;var tangent=d/length;
                var normal=new Vector3(a.x,a.y+.008f,0).normalized;
                while(carry<length)
                {
                    Vector3 p=a+tangent*carry+normal*.0012f,q=a+tangent*Mathf.Min(length,carry+pitch*.45f)+normal*.0012f;
                    Vector3 edge=Vector3.Cross(tangent,normal).normalized*thickness;
                    int n=v.Count;v.Add(p-edge);v.Add(q-edge);v.Add(p+edge);v.Add(q+edge);
                    uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);uv.Add(Vector2.one);ix.AddRange(new[]{n+2,n+1,n,n+2,n+3,n+1});carry+=pitch;
                }
                carry-=length;
            }
            if(v.Count>0)Part(name,parent,Finish(v,uv,ix),material,owner);
        }
        static Mesh Finish(List<Vector3> vertices,List<Vector2> uv,List<int> triangles)
        {
            var mesh=new Mesh{name="Original stitched boxing mesh"};if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            var normals=mesh.normals;
            for(int i=0;i<normals.Length;i++)if(float.IsNaN(normals[i].x)||float.IsNaN(normals[i].y)||float.IsNaN(normals[i].z)||normals[i].sqrMagnitude<.1f)
            {var n=new Vector3(vertices[i].x,vertices[i].y+.008f,0);normals[i]=n.sqrMagnitude>.00001f?n.normalized:Vector3.forward;}
            mesh.normals=normals;mesh.RecalculateTangents();
            var tangents=mesh.tangents;
            for(int i=0;i<tangents.Length;i++)
            {
                var t=tangents[i];if(float.IsNaN(t.x)||float.IsNaN(t.y)||float.IsNaN(t.z)||new Vector3(t.x,t.y,t.z).sqrMagnitude<.1f)
                {var axis=Vector3.Cross(normals[i],Vector3.up);if(axis.sqrMagnitude<.1f)axis=Vector3.right;axis.Normalize();tangents[i]=new Vector4(axis.x,axis.y,axis.z,1);}
            }
            mesh.tangents=tangents;mesh.RecalculateBounds();return mesh;
        }
        static void Part(string name,Transform parent,Mesh mesh,Material material,LakeGloveResources owner)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var render=go.AddComponent<MeshRenderer>();render.sharedMaterial=material;render.shadowCastingMode=ShadowCastingMode.Off;render.receiveShadows=false;owner.Own(mesh);
        }
    }

    /// <summary>Owns runtime-only textures, meshes and materials for a single glove.</summary>
    public sealed class LakeGloveResources : MonoBehaviour
    {
        readonly List<Object> owned=new List<Object>();
        public void Own(Object value){if(value)owned.Add(value);}
        void OnDestroy(){foreach(var value in owned)if(value){if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}owned.Clear();}
    }
}

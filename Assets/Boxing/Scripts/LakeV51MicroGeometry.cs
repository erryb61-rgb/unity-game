using UnityEngine;

namespace FujiBoxing
{
    /// <summary>A closed curved glass chip, normalized to one metre across for particle startSize.</summary>
    public static class LakeV51MicroGeometry
    {
        public static Mesh Generate()
        {
            // Outer and inner 3x3 curved sheets plus their shared closed side walls.
            var vertices=new Vector3[18];var uv=new Vector2[18];var colors=new Color[18];
            for(int shell=0;shell<2;shell++)for(int y=0;y<3;y++)for(int x=0;x<3;x++)
            {
                int i=shell*9+y*3+x;float u=x*.5f,v=y*.5f;
                float px=(u-.5f),py=(v-.5f)*.70f;
                vertices[i]=new Vector3(px,py,.24f*(px*px+py*py)+(shell==0?.03f:-.03f));uv[i]=new Vector2(u,v);colors[i]=Color.white;
            }
            var triangles=new int[96];int at=0;
            for(int shell=0;shell<2;shell++)for(int y=0;y<2;y++)for(int x=0;x<2;x++)
            {
                int a=shell*9+y*3+x,b=a+1,c=a+3,d=a+4;
                if(shell==0){triangles[at++]=a;triangles[at++]=c;triangles[at++]=b;triangles[at++]=b;triangles[at++]=c;triangles[at++]=d;}
                else{triangles[at++]=a;triangles[at++]=b;triangles[at++]=c;triangles[at++]=b;triangles[at++]=d;triangles[at++]=c;}
            }
            int[] boundary={0,1,2,5,8,7,6,3};
            for(int i=0;i<boundary.Length;i++)
            {
                int a=boundary[i],b=boundary[(i+1)%boundary.Length];
                triangles[at++]=a;triangles[at++]=b;triangles[at++]=a+9;triangles[at++]=b;triangles[at++]=b+9;triangles[at++]=a+9;
            }
            for(int i=0;i<triangles.Length;i+=3){int b=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=b;}
            var mesh=new Mesh{name="V51 normalized curved micro glass shell"};mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
    }
}

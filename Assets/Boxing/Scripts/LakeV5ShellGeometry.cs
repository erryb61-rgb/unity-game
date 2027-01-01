using System;
using System.Collections.Generic;
using UnityEngine;

namespace FujiBoxing
{
    /// <summary>
    /// Twenty-four closed, curved pieces of one sphere. Spherical Voronoi boundaries
    /// give mostly five/six-sided cells rather than flat cards or latitudinal strips.
    /// Mesh coordinates are relative to Piece.center; identity rotations assemble them.
    /// The caller owns the generated meshes and must release them on teardown.
    /// </summary>
    public static class LakeV5ShellGeometry
    {
        public const int PieceCount=24;
        public struct Piece
        {
            public Mesh mesh;
            public Vector3 center;
            public Vector3 normal;
        }

        public static Piece[] Generate(float radius=.07f,float thickness=.003f)
        {
            if(radius<=0||thickness<=0||thickness>=radius)
                throw new ArgumentOutOfRangeException("radius","A shell requires 0 < thickness < radius.");
            var directions=new Vector3[PieceCount];
            const float goldenAngle=2.39996323f;
            for(int i=0;i<PieceCount;i++)
            {
                float y=1-2*(i+.5f)/PieceCount;
                float ring=Mathf.Sqrt(Mathf.Max(0,1-y*y)),angle=i*goldenAngle;
                directions[i]=new Vector3(Mathf.Cos(angle)*ring,y,Mathf.Sin(angle)*ring).normalized;
            }
            var pieces=new Piece[PieceCount];
            for(int i=0;i<PieceCount;i++)
            {
                var cell=Cell(i,directions);
                var normal=directions[i];
                var center=normal*(radius-thickness*.5f);
                pieces[i]=new Piece{mesh=BuildMesh(i,cell,normal,center,radius,thickness),center=center,normal=normal};
            }
            return pieces;
        }

        static List<Vector3> Cell(int index,Vector3[] seeds)
        {
            var corners=new List<Vector3>(8);var seed=seeds[index];
            for(int a=0;a<seeds.Length;a++)
            {
                if(a==index)continue;
                var first=seed-seeds[a];
                for(int b=a+1;b<seeds.Length;b++)
                {
                    if(b==index)continue;
                    var intersection=Vector3.Cross(first,seed-seeds[b]);
                    if(intersection.sqrMagnitude<1e-10f)continue;
                    intersection.Normalize();
                    AddCorner(corners,intersection,index,seeds);
                    AddCorner(corners,-intersection,index,seeds);
                }
            }
            if(corners.Count<3)throw new InvalidOperationException("Degenerate spherical cell "+index);
            var axis=Vector3.Cross(seed,Mathf.Abs(seed.y)>.93f?Vector3.forward:Vector3.up).normalized;
            var across=Vector3.Cross(seed,axis).normalized;
            corners.Sort((a,b)=>Mathf.Atan2(Vector3.Dot(a,across),Vector3.Dot(a,axis)).CompareTo(Mathf.Atan2(Vector3.Dot(b,across),Vector3.Dot(b,axis))));
            return corners;
        }

        static void AddCorner(List<Vector3> result,Vector3 point,int index,Vector3[] seeds)
        {
            if(Vector3.Dot(point,seeds[index])<=0)return;
            for(int i=0;i<seeds.Length;i++)
                if(i!=index&&Vector3.Dot(point,seeds[index]-seeds[i])<-.00001f)return;
            foreach(var previous in result)if((previous-point).sqrMagnitude<.0000001f)return;
            result.Add(point);
        }

        static Mesh BuildMesh(int index,List<Vector3> corners,Vector3 normal,Vector3 pivot,float radius,float thickness)
        {
            const int edgeSteps=3;
            var boundary=new List<Vector3>(corners.Count*edgeSteps);
            for(int side=0;side<corners.Count;side++)for(int step=0;step<edgeSteps;step++)
            {
                var direction=Vector3.Slerp(corners[side],corners[(side+1)%corners.Count],step/(float)edgeSteps).normalized;
                // A sub-pixel seam keeps the individual thick cells readable before release.
                boundary.Add(Vector3.Slerp(normal,direction,.994f).normalized);
            }
            int count=boundary.Count;
            var vertices=new List<Vector3>(4*count+2);
            var normals=new List<Vector3>(4*count+2);
            var uv=new List<Vector2>(4*count+2);
            var colors=new List<Color>(4*count+2);
            var triangles=new List<int>(count*24);
            var axis=Vector3.Cross(normal,Mathf.Abs(normal.y)>.93f?Vector3.forward:Vector3.up).normalized;
            var across=Vector3.Cross(normal,axis).normalized;
            float extent=0;
            foreach(var point in boundary)extent=Mathf.Max(extent,Mathf.Abs(Vector3.Dot(point,axis)),Mathf.Abs(Vector3.Dot(point,across)));
            extent=Mathf.Max(.01f,extent);

            for(int shell=0;shell<2;shell++)
            {
                float shellRadius=shell==0?radius:radius-thickness;
                int start=vertices.Count;float normalSign=shell==0?1:-1;
                AddVertex(normal,shellRadius,0,shell,normalSign,normal,pivot,axis,across,extent,vertices,normals,uv,colors);
                for(int ring=0;ring<2;ring++)for(int p=0;p<count;p++)
                {
                    float factor=ring==0?.5f:1;
                    var direction=Vector3.Slerp(normal,boundary[p],factor).normalized;
                    AddVertex(direction,shellRadius,ring==0?.30f:1,shell,normalSign,normal,pivot,axis,across,extent,vertices,normals,uv,colors);
                }
                for(int p=0;p<count;p++)
                {
                    int next=(p+1)%count;
                    AddTriangle(triangles,vertices,start,start+1+p,start+1+next,normal*normalSign);
                    AddTriangle(triangles,vertices,start+1+p,start+1+count+p,start+1+count+next,normal*normalSign);
                    AddTriangle(triangles,vertices,start+1+p,start+1+count+next,start+1+next,normal*normalSign);
                }
            }

            for(int p=0;p<count;p++)
            {
                int next=(p+1)%count,at=vertices.Count;
                var a=boundary[p];var b=boundary[next];
                var edgeNormal=Vector3.Cross(b-a,(a+b).normalized).normalized;
                var outward=(a+b)*.5f-normal;
                if(Vector3.Dot(edgeNormal,outward)<0)edgeNormal=-edgeNormal;
                vertices.Add(a*radius-pivot);vertices.Add(b*radius-pivot);
                vertices.Add(a*(radius-thickness)-pivot);vertices.Add(b*(radius-thickness)-pivot);
                for(int k=0;k<4;k++){normals.Add(edgeNormal);colors.Add(new Color(.60f,.64f,.70f,1));}
                uv.AddRange(new[]{Vector2.up,Vector2.one,Vector2.zero,Vector2.right});
                AddTriangle(triangles,vertices,at,at+2,at+1,edgeNormal);
                AddTriangle(triangles,vertices,at+1,at+2,at+3,edgeNormal);
            }
            var mesh=new Mesh{name="V5 curved closed honeycomb shard "+index};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            return mesh;
        }

        static void AddVertex(Vector3 direction,float radius,float edge,int shell,float sign,Vector3 normal,Vector3 pivot,Vector3 axis,Vector3 across,float extent,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv,List<Color> colors)
        {
            vertices.Add(direction*radius-pivot);normals.Add(direction*sign);
            uv.Add(new Vector2(.5f+Vector3.Dot(direction,axis)/extent*.5f,.5f+Vector3.Dot(direction,across)/extent*.5f));
            colors.Add(shell==0?new Color(1,1,1,edge):new Color(.73f,.77f,.82f,edge));
        }

        static void AddTriangle(List<int> triangles,List<Vector3> vertices,int a,int b,int c,Vector3 direction)
        {
            if(Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]),direction)<0)
            {int temporary=b;b=c;c=temporary;}
            triangles.Add(a);triangles.Add(b);triangles.Add(c);
        }
    }
}

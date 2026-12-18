using UnityEngine;

// Spring panels in bind space: the skeleton still owns every seam and joint.
public sealed class Garment : MonoBehaviour
{
    Mesh mesh;
    Vector3[] rest, deformed;
    float[] freedom;
    BoneWeight[] weights;
    Transform[] bones;
    Matrix4x4[] bind;
    Vector3[] last, speed, offset, rate, local;
    float limit;

    public void Fit(SkinnedMeshRenderer part,bool shirt)
    {
        mesh=Instantiate(part.sharedMesh);
        mesh.MarkDynamic();
        part.sharedMesh=mesh;
        rest=mesh.vertices;
        deformed=mesh.vertices;
        weights=mesh.boneWeights;
        bind=mesh.bindposes;
        bones=part.bones;
        limit=shirt ? .016f : .009f;
        freedom=new float[rest.Length];
        for(int i=0;i<rest.Length;i++)
        {
            var p=rest[i];
            float x=Mathf.Abs(p.x);
            float free=shirt
                ? Mathf.InverseLerp(1.02f,1.14f,p.y)*Mathf.InverseLerp(1.45f,1.24f,p.y)
                : Mathf.InverseLerp(.17f,.28f,p.y)*Mathf.InverseLerp(.92f,.68f,p.y);
            if(shirt && x>.23f) free=Mathf.InverseLerp(.49f,.37f,x)*Mathf.InverseLerp(.22f,.34f,x);
            freedom[i]=free*(.76f+.24f*Mathf.Sin(p.y*55+p.x*12));
        }
        last=new Vector3[bones.Length];
        speed=new Vector3[bones.Length];
        offset=new Vector3[bones.Length];
        rate=new Vector3[bones.Length];
        local=new Vector3[bones.Length];
        ResetMotion();
    }
    Vector3 Anchor(int i)=>bones[i].TransformPoint(Vector3.down*.16f);
    public void ResetMotion()
    {
        for(int i=0;i<bones.Length;i++)
        {
            last[i]=Anchor(i);
            speed[i]=offset[i]=rate[i]=Vector3.zero;
        }
    }
    void LateUpdate()
    {
        float dt=Time.deltaTime;
        if(dt<=0)return;
        int count=Mathf.CeilToInt(dt*120);
        float h=dt/count;
        for(int i=0;i<bones.Length;i++)
        {
            var pos=Anchor(i);
            var v=(pos-last[i])/dt;
            var force=Physics.gravity*.15f-Vector3.ClampMagnitude((v-speed[i])/dt,55)*.23f-v*.42f;
            last[i]=pos;
            speed[i]=v;
            for(int j=0;j<count;j++)
            {
                rate[i]+=(force-790*offset[i]-33*rate[i])*h;
                offset[i]=Vector3.ClampMagnitude(offset[i]+rate[i]*h,limit);
            }
            local[i]=bind[i].inverse.MultiplyVector(bones[i].InverseTransformDirection(offset[i]));
        }
        for(int i=0;i<rest.Length;i++)
        {
            var w=weights[i];
            deformed[i]=rest[i]+freedom[i]*(local[w.boneIndex0]*w.weight0+local[w.boneIndex1]*w.weight1);
        }
        mesh.vertices=deformed;
    }
    void OnDestroy(){if(mesh) Destroy(mesh);}
}

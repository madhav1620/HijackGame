using UnityEngine;
using UnityEditor.SceneManagement;
using System;

public static class CheckMotion
{
    public static void Verify()
    {
        EditorSceneManager.OpenScene("Assets/TrainingGround.unity");
        var runner=UnityEngine.Object.FindAnyObjectByType<Runner>();
        var cc=runner.GetComponent<CharacterController>();
        foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
            if(!renderer.sharedMaterial) throw new Exception("Missing material on "+renderer.name);
        var parts=runner.GetComponentsInChildren<SkinnedMeshRenderer>();
        if(parts.Length!=8 || runner.joints.Length!=19 || runner.kayMotion.bytes.Length!=9760) throw new Exception("Missing rig parts");
        if(runner.pfnnWalk && runner.pfnnWalk.bytes.Length!=2*61*2*3*4)
            throw new Exception("Invalid optional PFNN locomotion cycles");
        foreach(var part in parts)
            if(part.sharedMaterial.GetFloat("_Glossiness")!=0 || part.sharedMesh.bindposes.Length!=19)
                throw new Exception("Material or rig mismatch: "+part.name);
        var baked=new Mesh();
        void Place(float z)
        {
            cc.enabled=false;
            runner.transform.position=new Vector3(0,.02f,z);
            cc.enabled=true;
            Physics.SyncTransforms();
            for(int i=0;i<45;i++) runner.Step(Vector2.zero,false,false,false,1f/60);
            runner.transform.position=new Vector3(0,.02f,z);
            Physics.SyncTransforms();
        }
        void Move(int frames,bool crouch=false,bool jump=false)
        {
            for(int i=0;i<frames;i++)
            {
                runner.Step(Vector2.up,false,crouch,jump && i==0,1f/60);
                if(i%8!=0)continue;
                foreach(var part in parts)
                {
                    part.BakeMesh(baked);
                    if(!float.IsFinite(baked.bounds.size.magnitude) || baked.bounds.size.magnitude>3)
                        throw new Exception("Rig deformation on "+part.name);
                }
            }
        }
        void Expect(bool ok,string action)
        {
            Debug.Log(action+" "+runner.transform.position+" capsule "+cc.height);
            if(!ok) throw new Exception(action+" failed");
        }
        Place(0);Move(10);
        Expect(runner.transform.position.z<.15f,"Gradual acceleration");
        Move(50);
        Expect(runner.transform.position.z>1.2f && runner.transform.position.z<1.5f,"Walk");
        Place(13.5f);Move(45);Move(59,jump:true);
        Expect(runner.transform.position.z>15.6f,"Hurdle");
        Place(24);Move(90);
        Expect(runner.transform.position.z<26,"Standing blocked");
        Move(120,crouch:true);Move(15);
        Expect(cc.height<1.3f && runner.transform.position.z>27,"Crouch clearance");
        Move(255);
        Expect(cc.height>1.8f,"Stand up");
        Place(43.2f);
        Expect(runner.VisibleToSensor,"Standing in view");
        runner.Step(Vector2.zero,true,false,false,1f/60);
        for(int i=0;i<45;i++)runner.Step(Vector2.left,false,false,false,1f/60);
        Expect(runner.Concealed && !runner.VisibleToSensor && runner.transform.position.x<-.5f,"Slide behind cover");
        runner.Step(Vector2.zero,true,false,false,1f/60);
        Expect(!runner.InCover && cc.height>1.8f,"Leave cover");
        foreach(int sign in new[]{-1,1})
        {
            Place(35.2f);
            runner.transform.position=new Vector3(-.58f+sign*1.86f,.02f,35.2f);
            Physics.SyncTransforms();
            void Tick(int frames,float dx=0,bool duck=false,bool hide=false)
            {
                for(int k=0;k<frames;k++)
                    runner.Step(new Vector2(dx,0),hide && k==0,duck,false,1f/60);
            }
            Tick(50,hide:true);
            void Surface()
            {
                var skin=Array.Find(parts,p=>p.name=="D5B59B_0");
                skin.BakeMesh(baked);
                var points=baked.vertices;
                var bind=skin.sharedMesh.vertices;
                float gap=1;
                for(int n=0;n<points.Length;n++)
                {
                    if(-sign*bind[n].x<.44f || bind[n].z<.218f)continue;
                    var p=skin.transform.TransformPoint(points[n]);
                    if(p.x>=-3.055f && p.x<=1.895f)gap=Mathf.Min(gap,35.75f-p.z);
                }
                Expect(Mathf.Abs(gap)<.003f,"Palm surface gap "+gap);
            }
            Expect(runner.TallCover && runner.AtCorner && cc.height>1.8f &&
                sign*runner.transform.forward.x>.8f,"Mirrored upright corner "+sign);
            Tick(25,sign);
            Expect(runner.Peeking,"Peek "+sign);
            Surface();
            Expect(runner.PalmError<.005f,"Standing palm "+runner.PalmError);
            Tick(30,sign,true);
            Surface();
            Expect(runner.PalmError<.005f,"Low palm "+runner.PalmError);
            Tick(25,duck:true);
            Expect(!runner.Peeking && cc.height<1.3f && runner.Concealed,"Crouched tall cover");
            Tick(25);
            Expect(cc.height>1.8f && runner.Concealed,"Stand in tall cover");
            Tick(1,hide:true);
        }
        Place(43.2f);
        runner.transform.position=new Vector3(.65f,.02f,43.2f);
        Physics.SyncTransforms();
        for(int i=0;i<65;i++)runner.Step(Vector2.right,i==0,false,false,1f/60);
        Expect(runner.Peeking && !runner.TallCover && runner.PalmError<.005f,"Short wall support");
        runner.Step(Vector2.zero,true,false,false,1f/60);
        Place(39);
        runner.transform.position=new Vector3(-2,.02f,39);
        Physics.SyncTransforms();
        Move(175);
        Expect(cc.isGrounded && runner.transform.position.z>42.6f,"Walk across bridge");
        Debug.Log("Motion checks passed");
    }
}

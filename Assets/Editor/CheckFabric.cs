using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;

public static class CheckFabric
{
    const string Active="CheckFabric.Active";
    public static void Start()
    {
        TrainingGround.Refresh();
        CheckMotion.Verify();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/TrainingGround.unity");
        SessionState.SetBool(Active,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (SessionState.GetBool(Active,false)) EditorApplication.update+=Tick;
    }

    static int frame, lastTick, settle;
    static Vector3[][] initial;
    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.frameCount<4 || lastTick==Time.frameCount) return;
        lastTick=Time.frameCount;
        try
        {
            var runner=Object.FindAnyObjectByType<Runner>();
            runner.enabled=false;
            var cloth=runner.GetComponentsInChildren<Garment>().Select(g=>g.GetComponent<SkinnedMeshRenderer>().sharedMesh).ToArray();
            if(frame==0)
            {
                if(cloth.Length!=2) throw new System.Exception("Expected two garments");
                initial=cloth.Select(c=>c.vertices).ToArray();
            }
            if(frame==120 || frame==220 || frame==320)
            {
                if(runner.GetComponent<AudioSource>())throw new System.Exception("Unexpected movement sound");
                runner.transform.position=frame==320 ? new Vector3(0,.02f,43.2f) :
                    new Vector3(frame==120 ? 1.28f : -2.44f,.02f,35.2f);
                Physics.SyncTransforms();
                foreach(var g in runner.GetComponentsInChildren<Garment>()) g.ResetMotion();
            }
            int t=(frame-120)%100;
            var move=frame<120 ? Vector2.up : frame<320 && t>=53 && t<78 ?
                (frame<220 ? Vector2.right : Vector2.left) : Vector2.zero;
            if(frame==380)
            {
                if(!runner.Concealed || runner.VisibleToSensor)
                    throw new System.Exception("Cover failed in Play Mode");
                runner.Step(Vector2.zero,true,false,false,1f/60);
                runner.transform.position=new Vector3(0,.02f,1);
                Physics.SyncTransforms();
                foreach(var garment in runner.GetComponentsInChildren<Garment>())garment.ResetMotion();
            }
            if(frame>=380) runner.Step(Vector2.zero,false,false,frame==425,1f/60);
            else if(settle==0) runner.Step(move,t==9 || (t==98 && frame<320),
                frame>=88 && frame<120 || t>=79 || frame>=220 && t>=31,false,1f/60);
            if(settle==0)
            {
                using var stream=new BinaryWriter(File.Open("RigPreview.bin",frame==0 ? FileMode.Create : FileMode.Append));
                var root=runner.joints[0].localPosition;
                stream.Write(root.x);stream.Write(root.y);stream.Write(root.z);
                foreach(var bone in runner.joints)
                {
                    var q=bone.localRotation;
                    stream.Write(q.x);stream.Write(q.y);stream.Write(q.z);stream.Write(q.w);
                }
            }
            if(frame==36 || frame==66 || frame==112 || frame==170 || frame==194 || frame==215 ||
                frame==270 || frame==294 || frame==315 || frame==366)
            {
                if(++settle<8) return;
                settle=0;
                var cam=runner.view;
                var target=runner.transform.position+Vector3.up*.91f;
                cam.transform.position=target+(frame>=120 ? new Vector3(frame<220 ? 1.1f : -1.1f,.18f,-2.35f) :
                    frame==36 ? new Vector3(.4f,.22f,2.45f) : new Vector3(2.4f,.22f,-.9f));
                cam.transform.LookAt(target);
                var rt=RenderTexture.GetTemporary(440,440,24);
                cam.targetTexture=rt;
                cam.Render();
                var prev=RenderTexture.active;
                RenderTexture.active=rt;
                var tex=new Texture2D(440,440);
                tex.ReadPixels(new Rect(0,0,440,440),0,0);
                tex.Apply();
                File.WriteAllBytes($"Pose{frame}.png",tex.EncodeToPNG());
                RenderTexture.active=prev;
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(tex);
            }
            if(++frame<710)return;
            for(int i=0;i<cloth.Length;i++)
            {
                float delta=cloth[i].vertices.Zip(initial[i],Vector3.Distance).Max();
                Debug.Log($"Fabric motion {delta}");
                if(!float.IsFinite(delta)||delta<.0001f||delta>.033f) throw new System.Exception("Invalid garment motion");
            }
            Debug.Log("Fabric checks passed");
            EditorApplication.Exit(0);
        }
        catch(System.Exception ex){ Debug.LogException(ex);EditorApplication.Exit(1); }
    }
}

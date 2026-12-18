using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class TrainingGround
{
    const string ScenePath="Assets/TrainingGround.unity";
    const string Generated="Assets/Generated";
    static readonly Dictionary<string,Material> palette=new();

    [InitializeOnLoadMethod]
    static void FirstOpen()
    {
        if (!Application.isBatchMode && !File.Exists(ScenePath))
            EditorApplication.delayCall+=Create;
    }

    static Material Paint(string hex, int texture=-1)
    {
        string id=hex+"_"+texture;
        if (palette.TryGetValue(id,out var mat)) return mat;
        mat=AssetDatabase.LoadAssetAtPath<Material>($"{Generated}/{id}.mat");
        if(mat) return palette[id]=mat;
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        mat=new Material(Shader.Find("Standard")){ color=color };
        mat.SetFloat("_Glossiness",.16f);
        if (texture>=0) mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Tex{texture}.png");
        AssetDatabase.CreateAsset(mat,$"{Generated}/{id}.mat");
        palette.Add(id,mat);
        return mat;
    }

    static GameObject Block(string name,Vector3 at,Vector3 size,string tint,bool solid=true,
        PrimitiveType shape=PrimitiveType.Cube)
    {
        var o=GameObject.CreatePrimitive(shape);
        o.name=name;
        o.transform.position=at;
        o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=Paint(tint);
        if (!solid) Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }

    static void Course()
    {
        const string white="F6EFD9", dark="234259", orange="FA6535", teal="12ACA7";
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.77f,.85f,.96f);
        RenderSettings.ambientEquatorColor=new Color(.6f,.64f,.68f);
        RenderSettings.ambientGroundColor=new Color(.43f,.42f,.38f);
        RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.62f,.81f,.92f);
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=25;
        RenderSettings.fogEndDistance=94;
        var sun=new GameObject("Afternoon sun").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(48,-36,0);
        sun.shadows=LightShadows.Soft;
        sun.intensity=1.06f;
        sun.color=new Color(1,.94f,.82f);
        RenderSettings.sun=sun;
        void Road(float a,float b)
        {
            float z=(a+b)/2, length=b-a;
            Block("Track",new(0,-.5f,z),new(8,1,length),"506877");
            foreach (int side in new[]{-1,1})
            {
                Block("Edge line",new(3.55f*side,.006f,z),new(.09f,.012f,length),white,false);
                Block("Curb",new(3.9f*side,.12f,z),new(.2f,.24f,length),teal);
                Block("Safety rail",new(3.9f*side,.67f,z),new(.1f,.1f,length),dark);
                for(float i=a+.25f;i<b;i+=3)
                    Block("Post",new(3.9f*side,.37f,i),new(.12f,.74f,.12f),dark);
            }
        }
        Road(-6,56);
        Block("Backstop",new(0,.55f,-5.9f),new(8,1.1f,.2f),dark);
        Block("End rail",new(0,.55f,55.8f),new(8,1.1f,.2f),dark);
        for(int i=0;i<2;i++)
        {
            float x=i==0 ? -1.45f : 1.45f;
            Block("Slalom",new(x,.7f,5+i*4),new(4.8f,1.4f,.6f),teal);
            Block("Slalom trim",new(x,1.41f,5+i*4),new(4.8f,.05f,.63f),white,false);
            float h=.56f+.25f*i;
            Block("Hurdle",new(0,h/2,15+i*5),new(7.8f,h,.48f),orange);
            for(int j=-3;j<=3;j++)
                Block("Reflector",new(j,h-.13f,14.75f+i*5),new(.55f,.12f,.025f),white,false);
        }
        Block("Low gate",new(0,1.72f,28),new(8,.72f,4),dark);
        for(int x=-3;x<=3;x++)
            Block("Clearance",new(x,1.53f,25.98f),new(.38f,.29f,.035f),orange,false).transform.Rotate(0,0,-24);
        CoverSection();
        for(int i=0;i<16;i++)
            for(int j=0;j<2;j++)
                Block("Finish",new(-3.75f+i*.5f,.01f,49+j*.5f),new(.5f,.02f,.5f),(i+j)%2==0 ? white : dark,false);
        foreach(int side in new[]{-1,1})
            Block("Finish post",new(side*3.65f,1.9f,49),new(.28f,3.8f,.28f),teal);
        Block("Finish arch",new(0,3.8f,49),new(7.55f,.42f,.32f),teal);
        Block("Lake",new(0,-4.8f,25),new(240,.3f,240),"3896AD",false);
        var random=new System.Random(73);
        float Pick(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        for(int i=0;i<80;i++)
        {
            float x=Pick(9,38)*(i%2==0 ? 1 : -1), z=Pick(-8,80);
            float y=Pick(-2,2);
            Block("Shore",new(x,y-5,z),new(8,10,8),"679663",false,PrimitiveType.Sphere);
            Block("Pine trunk",new(x,y+1,z),new(.34f,3,.34f),"654A38",false);
            for(int j=0;j<3;j++)
                Block("Pine",new(x,y+1.65f+j,z),new(2.7f-j*.65f,2.4f,2.7f-j*.65f),
                    j==2 ? "4A9369" : "28695A",false,PrimitiveType.Sphere);
        }
        for(int i=0;i<18;i++)
            Block("Ridge",new(Pick(-70,70),-8,Pick(69,87)),new(25,25,25),"66859A",false)
                .transform.rotation=Quaternion.Euler(25,30,45);
    }

    static void CoverSection()
    {
        if(GameObject.Find("Cover")) { SizeWalls(); return; }
        if(GameObject.Find("Takeoff"))
        {
            foreach(var obj in Object.FindObjectsByType<GameObject>())
                if(obj.name=="Sprint arrow" || obj.name=="Takeoff" || obj.name=="Landing")
                    Object.DestroyImmediate(obj);
            Block("Bridge",new(0,-.5f,40.775f),new(8,1,3.55f),"506877");
            foreach(int side in new[]{-1,1})
                Block("Curb",new(side*3.9f,.12f,40.775f),new(.2f,.24f,3.55f),"12ACA7");
        }
        foreach(var wall in new[]{new Vector3(-1.2f,.68f,36),new Vector3(1.2f,.68f,40),new Vector3(-1.2f,.68f,44)})
        {
            Block("Cover",wall,new(4.7f,1.36f,.5f),"12ACA7");
            Block("Cover trim",wall+Vector3.up*.68f,new(4.72f,.05f,.53f),"F6EFD9",false);
        }
        Block("Watch post",new(0,2.6f,47),new(.72f,.38f,.42f),"234259",false);
        Block("Sensor",new(0,2.6f,46.76f),new(.28f,.14f,.07f),"FA6535",false);
        SizeWalls();
        foreach(var o in Object.FindObjectsByType<GameObject>())
            if(o.name=="Hurdle" || o.name=="Reflector")
            {
                var p=o.transform.position;
                if(o.name=="Hurdle")
                {
                    o.transform.localScale=new Vector3(7.8f,.44f,.26f);
                    o.transform.position=new Vector3(0,.22f,p.z);
                }
                else o.transform.position=new Vector3(p.x,.3f,Mathf.Round(p.z)-.14f);
            }
    }

    static void SizeWalls()
    {
        foreach(var obj in Object.FindObjectsByType<GameObject>())
        {
            if(obj.name!="Cover" && obj.name!="Cover trim")continue;
            var t=obj.transform;
            bool trim=obj.name=="Cover trim";
            float z=t.position.z;
            bool tall=z<42;
            float height=tall ? 2.45f : 1.36f;
            t.position=new Vector3(tall ? (z<38 ? -.58f : .58f) : -1.2f,
                trim ? height : height*.5f,z);
            t.localScale=new Vector3((tall ? 4.95f : 4.7f)+(trim ? .02f : 0),trim ? .05f : height,trim ? .53f : .5f);
        }
    }

    static void AddWrists(Runner runner)
    {
        var rig=runner.joints.ToList();
        for(int i=rig.Count-12;i<2;i++)
        {
            var wrist=new GameObject(i==0 ? "Left wrist" : "Right wrist").transform;
            wrist.SetParent(rig[6+i*5],false);
            wrist.position=runner.transform.TransformPoint(new Vector3(i==0 ? -.485f : .485f,1.093f,.203f));
            rig.Add(wrist);
        }
        if(rig.Count==14)
        {
            var neck=new GameObject("Neck").transform;
            neck.SetParent(rig[1],false);
            neck.position=runner.transform.TransformPoint(new Vector3(0,1.49f,.035f));
            rig.Add(neck);
        }
        for(int i=0;i<2;i++)
        {
            float sign=i==0 ? -1 : 1;
            rig[5+i*5].position=runner.transform.TransformPoint(new Vector3(sign*.238f,1.424f,0));
            rig[6+i*5].position=runner.transform.TransformPoint(new Vector3(sign*.392f,1.199f,.051f));
            rig[12+i].position=runner.transform.TransformPoint(new Vector3(sign*.485f,1.093f,.203f));
            if(rig.Count==15+i)
            {
                var fingers=new GameObject(i==0 ? "Left knuckles" : "Right knuckles").transform;
                fingers.SetParent(rig[12+i],false);
                fingers.position=runner.transform.TransformPoint(new Vector3(sign*.529f,1.023f,.276f));
                rig.Add(fingers);
            }
        }
        for(int i=0;i<2;i++)
        {
            if(rig.Count==17+i)
            {
                var thumb=new GameObject(i==0 ? "Left thumb" : "Right thumb").transform;
                thumb.SetParent(rig[12+i],false);
                thumb.position=runner.transform.TransformPoint(new Vector3(i==0 ? -.48f : .48f,1.06f,.245f));
                rig.Add(thumb);
            }
        }
        runner.kayMotion=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/KayMotion.bytes");
        runner.pfnnWalk=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/PfnnWalk.bytes");
        runner.joints=rig.ToArray();
        foreach(var part in runner.GetComponentsInChildren<SkinnedMeshRenderer>()) part.bones=runner.joints;
    }

    static BoneWeight Weight(Vector3 p)
    {
        float x=Mathf.Abs(p.x);
        int j=p.x<0 ? 2 : 7;
        BoneWeight Pair(int a,int b,float t)
        {
            float w=Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
            return new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};
        }
        if(p.y>1.46f && x<.13f)return Pair(1,14,(p.y-1.46f)/.062f);
        if (p.y>.78f && x>.239f+(1.36f-p.y)*.36f && x>.209f)
        {
            if(x<.32f) return Pair(1,j+3,(x-.21f)/.108f);
            int hand=p.x<0 ? 12 : 13;
            if(x<.506f && p.z>.224f)
                return Pair(hand,hand+5,Mathf.Min((p.z-.224f)/.055f,(.506f-x)/.032f));
            if(p.z>.245f && x>.49f) return Pair(hand,hand+3,(p.z-.245f)/.054f);
            if(p.z>.135f) return Pair(j+4,hand,(p.z-.142f)/.093f);
            return Pair(j+3,j+4,((x-.392f)*.48f+(1.199f-p.y)*.67f+(p.z-.051f)*.56f+.065f)/.13f);
        }
        if(p.y>.905f) return Pair(0,1,(p.y-.905f)/.18f);
        if(p.y>.75f) return Pair(j,0,(p.y-.75f)/.155f);
        if(p.y>.3f) return Pair(j+1,j,(p.y-.38f)/.15f);
        return Pair(j+2,j+1,(p.y-.085f)/.08f);
    }

    static Runner Character()
    {
        var player=new GameObject("Sunny"){layer=2};
        var motor=player.AddComponent<CharacterController>();
        motor.radius=.265f;motor.height=1.82f;motor.center=Vector3.up*.91f;
        motor.skinWidth=.025f;motor.stepOffset=.23f;motor.minMoveDistance=0;
        var runner=player.AddComponent<Runner>();
        Transform Bone(string name,Transform parent,float x,float y)
        {
            var t=new GameObject(name).transform;t.SetParent(parent);
            t.position=new Vector3(x,y,0);return t;
        }
        var hips=Bone("Hips",player.transform,0,.93f);
        var spine=Bone("Spine",hips,0,.93f);
        var bones=new List<Transform>{hips,spine};
        foreach(int side in new[]{-1,1})
        {
            var leg=Bone("Hip",hips,side*.096f,.93f);
            var knee=Bone("Knee",leg,side*.15f,.455f);
            var ankle=Bone("Ankle",knee,side*.186f,.1f);
            var arm=Bone("Shoulder",spine,side*.208f,1.418f);
            var elbow=Bone("Elbow",arm,side*.373f,1.165f);
            bones.AddRange(new[]{leg,knee,ankle,arm,elbow});
        }
        runner.joints=bones.ToArray();
        AddWrists(runner);
        Material[] mats={Paint("D5B59B",0),Paint("FFFFFF",1),Paint("D8D8D8",2),
            Paint("F7F4E9"),Paint("CCCCCC",4),Paint("241911")};
        UpdateMeshes(runner,mats);
        runner.view=new GameObject("Follow camera"){tag="MainCamera"}.AddComponent<Camera>();
        runner.view.nearClipPlane=.045f;
        runner.view.fieldOfView=54;
        runner.view.clearFlags=CameraClearFlags.SolidColor;
        runner.view.backgroundColor=RenderSettings.fogColor;
        runner.view.transform.SetPositionAndRotation(new(0,2.4f,-4.35f),Quaternion.Euler(15,0,0));
        player.transform.position=Vector3.up*.03f;
        return runner;
    }

    static void Matte(Material mat)
    {
        mat.SetFloat("_Glossiness",0);
        mat.SetFloat("_SpecularHighlights",0);
        mat.SetFloat("_GlossyReflections",0);
        mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        EditorUtility.SetDirty(mat);
    }

    static void UpdateMeshes(Runner runner, Material[] mats)
    {
        bool refresh=mats==null;
        var bones=runner.joints;
        var player=runner.gameObject;
        foreach(var m in mats ?? runner.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.sharedMaterial).Distinct().ToArray())
            Matte(m);
        using var stream=new BinaryReader(File.OpenRead("Assets/Editor/Sunny.bytes"));
        int index=0;
        while(stream.BaseStream.Position<stream.BaseStream.Length)
        {
            int key=stream.ReadInt32(), count=stream.ReadInt32();
            var points=new Vector3[count];var uv=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                points[i]=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
                uv[i]=new Vector2(stream.ReadSingle(),stream.ReadSingle());
            }
            var tris=new int[stream.ReadInt32()];
            for(int i=0;i<tris.Length;i++) tris[i]=stream.ReadInt32();
            if(key==0)
            {
                // Leave the neckline and hands visible outside the fitted shirt.
                bool Covered(Vector3 p)=>p.y<1.52f && Mathf.Abs(p.x)<.448f &&
                    (p.y<1.21f || Mathf.Abs(p.x)>.118f);
                var exposed=new List<int>(tris.Length);
                for(int i=0;i<tris.Length;i+=3)
                {
                    if(Covered(points[tris[i]]) && Covered(points[tris[i+1]]) && Covered(points[tris[i+2]])) continue;
                    exposed.Add(tris[i]);exposed.Add(tris[i+1]);exposed.Add(tris[i+2]);
                }
                tris=exposed.ToArray();
            }
            string path=$"{Generated}/Part{index++}.asset";
            var mesh=refresh ? AssetDatabase.LoadAssetAtPath<Mesh>(path) : new Mesh();
            var bind=bones.Select(b=>b.worldToLocalMatrix*player.transform.localToWorldMatrix).ToArray();
            mesh.Clear(false);
            mesh.indexFormat=IndexFormat.UInt32;
            mesh.vertices=points;
            mesh.uv=uv;
            mesh.triangles=tris;
            if (key==5)
                mesh.normals=points.Select(p=>(p-new Vector3(0,1.65f,.05f)).normalized).ToArray();
            else mesh.RecalculateNormals();
            mesh.bindposes=bind;
            mesh.boneWeights=points.Select(p=>key==4 && p.y<.11f ?
                new BoneWeight{boneIndex0=p.x<0 ? 4 : 9,weight0=1} : Weight(p)).ToArray();
            if (refresh)
            {
                EditorUtility.SetDirty(mesh);
                continue;
            }
            AssetDatabase.CreateAsset(mesh,path);
            var part=new GameObject(mats[key].name).AddComponent<SkinnedMeshRenderer>();
            part.transform.SetParent(player.transform,false);
            part.sharedMesh=mesh;part.sharedMaterial=mats[key];part.bones=runner.joints;
            part.rootBone=bones[0];part.localBounds=new Bounds(Vector3.zero,Vector3.one*3);
        }
    }

    public static void Refresh()
    {
        Create();
        var runner=Object.FindAnyObjectByType<Runner>();
        CoverSection();
        AddWrists(runner);
        UpdateMeshes(runner,null);
        EditorSceneManager.SaveScene(runner.gameObject.scene,ScenePath);
        AssetDatabase.SaveAssets();
    }

    public static void RefreshAndBuild()
    {
        Refresh();
        Build();
    }

    [MenuItem("Training/Open course")]
    public static void Create()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if(File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder("Assets","Generated");
        Course();
        Character();
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Training/Build Windows")]
    public static void Build()=>BuildAt("Build/SunnyRun.exe");
    public static void BuildPhysics()=>BuildAt("PhysicsBuild/SunnyRun.exe");
    public static void BuildStealth()=>BuildAt("StealthBuild/SunnyRun.exe");
    public static void BuildCover()=>BuildAt("CornerBuild/SunnyRun.exe");
    public static void BuildRig()=>BuildAt("RigBuild/SunnyRun.exe");
    public static void BuildCrouch()=>BuildAt("CrouchBuild/SunnyRun.exe");
    public static void BuildLocomotion()=>BuildAt("LocomotionBuild/SunnyRun.exe");
    static void BuildAt(string path)
    {
        Create();
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("Build failed");
    }
}

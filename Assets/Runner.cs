using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Runner : MonoBehaviour
{
    public Transform[] joints;
    public TextAsset kayMotion;
    public TextAsset pfnnWalk;
    float[] samples;
    float[] walkSamples;
    float handedness,brace;
    readonly bool[] blendingArm=new bool[2];
    Vector3 contact;
    public float PalmError {get;private set;}
    public Camera view;
    CharacterController motor;
    RunnerFeedback feedback;
    const int Course=1;
    Vector3 momentum;
    float vertical, phase, stride, squat, air, landing, yaw, pitch=15, timer, checkpoint;
    float balance, bank, breath, coverSide, sidestep;
    bool started, finished, crouchToggle;
    Collider cover;
    float facingEnd, coverBlend, peek, cameraShift;
    bool settleToEdge;
    public bool InCover=>cover!=null;
    public bool TallCover=>InCover && cover.bounds.size.y>=1.82f;
    public bool AtCorner=>InCover && cover.bounds.extents.x-Mathf.Abs(transform.position.x-cover.bounds.center.x)<.34f;
    public bool Peeking=>peek>.45f && AtCorner;
    public bool Concealed=>InCover && !Peeking && (TallCover || squat>.85f) &&
        Mathf.Abs(transform.position.z-cover.bounds.center.z)<cover.bounds.extents.z+.55f;
    public bool Watched=>transform.position.z>=32 && transform.position.z<46;
    public bool VisibleToSensor=>Watched && !Physics.Linecast(new Vector3(0,2.6f,46.7f),
        joints[14].TransformPoint(new Vector3(0,.16f,.105f)),Course);
    float exposure;
    static readonly float[] checkpoints={12,24,32,46};

    void Awake()
    {
        motor=GetComponent<CharacterController>();
        feedback=gameObject.AddComponent<RunnerFeedback>();
        foreach(var part in GetComponentsInChildren<SkinnedMeshRenderer>())
            if(part.name=="F7F4E9_-1" || part.name=="D8D8D8_2")
                part.gameObject.AddComponent<Garment>().Fit(part,part.name=="F7F4E9_-1");
        Application.targetFrameRate=120;
        Pose(0);
    }

    void ResetAt(float z)
    {
        motor.enabled=false;
        transform.SetPositionAndRotation(new Vector3(0,.025f,z),Quaternion.identity);
        motor.enabled=true;
        vertical=yaw=stride=air=squat=landing=sidestep=bank=balance=phase=0;
        cover=null;
        facingEnd=coverBlend=peek=cameraShift=0;
        brace=handedness=0;
        blendingArm[0]=blendingArm[1]=false;
        settleToEdge=false;
        crouchToggle=false;
        momentum=Vector3.zero;
        foreach(var cloth in GetComponentsInChildren<Garment>()) cloth.ResetMotion();
        if(feedback) feedback.ClearImpact();
        pitch=15;
        if(z==0) { started=finished=false; timer=checkpoint=exposure=0; }
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.R)) { ResetAt(0); return; }
        if(Input.GetKeyDown(KeyCode.C)) crouchToggle=!crouchToggle;
        if(Input.GetMouseButton(1))
        {
            yaw+=Input.GetAxisRaw("Mouse X")*2;
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-12,55);
        }
        float Held(KeyCode k)=>Input.GetKey(k)?1:0;
        var input=new Vector2(Held(KeyCode.D)-Held(KeyCode.A),Held(KeyCode.W)-Held(KeyCode.S));
        bool duck=crouchToggle||Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        Step(input,Input.GetKeyDown(KeyCode.E),duck,Input.GetKeyDown(KeyCode.Space),Time.deltaTime);
    }

    Collider Nearby(out float side)
    {
        var origin=transform.position+Vector3.up*.86f;
        for(side=1;side>=-1;side-=2)
            if(Physics.SphereCast(origin,.22f,Vector3.forward*side,out var hit,.94f,Course) &&
                (hit.collider.name=="Slalom" || hit.collider.name=="Cover"))
                return hit.collider;
        return null;
    }

    public void Step(Vector2 input,bool hide,bool duck,bool jump,float dt)
    {
        if(dt<=0)return;
        if(!motor) motor=GetComponent<CharacterController>();
        var pos=transform.position;
        if(pos.y < -3) { ResetAt(checkpoint); return; }
        if(input.sqrMagnitude>0 || jump) started=true;
        if(started && !finished) timer+=dt;
        bool grounded=motor.isGrounded;
        if(grounded && pos.y>=-.08f && Mathf.Abs(pos.x)<3.5f)
        {
            foreach(float z in checkpoints) if(pos.z>=z) checkpoint=Mathf.Max(checkpoint,z);
            if(pos.z>=49) finished=true;
        }
        if(hide && grounded)
        {
            if(InCover) cover=null;
            else cover=Nearby(out coverSide);
            momentum=Vector3.zero;
            if(InCover)
            {
                var b=cover.bounds;
                facingEnd=pos.x<b.center.x ? -1 : 1;
                settleToEdge=b.extents.x-Mathf.Abs(pos.x-b.center.x)<1.15f;
            }
        }
        duck |= (InCover && !TallCover) || Physics.CheckCapsule(pos+Vector3.up*.91f,pos+Vector3.up*1.56f,.24f,Course);
        float height=duck ? 1.18f : 1.82f;
        if(motor.height!=height)
        {
            motor.height=height;
            motor.center=Vector3.up*(height*.5f);
        }
        float speed=duck ? .92f : 1.4f;
        Vector3 dir=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(input.x,0,input.y),1);
        var oldVelocity=momentum;
        float slide=0;
        bool lookOut=false;
        if(InCover)
        {
            var box=cover.bounds;
            if(Mathf.Abs(input.x)>.1f) settleToEdge=false;
            if(Mathf.Abs(pos.x-box.center.x)>.18f) facingEnd=Mathf.Sign(pos.x-box.center.x);
            lookOut=AtCorner && input.x*facingEnd>.1f;
            float inset=lookOut ? .055f : .29f;
            float limit=box.extents.x-inset;
            float target=settleToEdge || AtCorner && Mathf.Abs(input.x)<.1f
                ? box.center.x+facingEnd*limit : pos.x+input.x*speed*dt;
            target=Mathf.Clamp(target,box.center.x-limit,box.center.x+limit);
            float edge=box.center.z-coverSide*(box.extents.z+(duck ? .43f : .36f));
            float dx=Mathf.Clamp((target-pos.x)/dt,-speed,speed);
            momentum=new Vector3(dx,0,Mathf.Clamp((edge-pos.z)*10,-1.8f,1.8f));
            dir=new Vector3(facingEnd,0,-coverSide*.32f);
            slide=dx*facingEnd/speed;
        }
        else momentum=Vector3.MoveTowards(momentum,dir*speed,dt*(grounded ? (dir==Vector3.zero ? 8 : 6.5f) : 1.7f));
        coverBlend=Mathf.MoveTowards(coverBlend,InCover ? 1 : 0,dt*5);
        peek=Mathf.MoveTowards(peek,lookOut ? 1 : 0,dt*5);
        handedness=Mathf.MoveTowards(handedness,InCover ? facingEnd*coverSide : 0,dt*4);
        if(lookOut)
        {
            var b=cover.bounds;
            contact=new Vector3(b.center.x+facingEnd*(b.extents.x-.105f),
                Mathf.Lerp(1.38f,.91f,squat),b.center.z-coverSide*b.extents.z);
        }
        brace=Mathf.MoveTowards(brace,lookOut ? 1 : 0,dt*3);
        sidestep=Mathf.MoveTowards(sidestep,InCover && slide<0 ? 1 : 0,dt*7);
        cameraShift=Mathf.MoveTowards(cameraShift,InCover ? facingEnd*(.4f+.42f*peek) : 0,dt*3);
        if(dir.sqrMagnitude>.001f && grounded)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),dt*350);
        var accel=transform.InverseTransformDirection(momentum-oldVelocity)/dt;
        float response=1-Mathf.Exp(-9*dt);
        bank=Mathf.Lerp(bank,Mathf.Clamp(-accel.x,-5,5),response);
        balance=Mathf.Lerp(balance,Mathf.Clamp(accel.z*.4f,-4,4),response);
        if(grounded && vertical<=0) vertical=jump && !duck && !InCover ? 4.26f : -1;
        float gravity=Physics.gravity.y;
        var flags=motor.Move((momentum+Vector3.up*(vertical+.5f*gravity*dt))*dt);
        vertical+=gravity*dt;
        if((flags & CollisionFlags.Above)!=0) vertical=Mathf.Min(0,vertical);
        var actual=Vector3.ProjectOnPlane(transform.position-pos,Vector3.up)/dt;
        if((flags & CollisionFlags.Sides)!=0) momentum=actual;
        if(!grounded && motor.isGrounded && vertical < -1.6f)
        {
            landing=Mathf.InverseLerp(1.6f,5,-vertical);
            if(feedback) feedback.Land(.48f+.52f*landing);
        }
        squat=Mathf.MoveTowards(squat,duck ? 1 : 0,dt*5);
        landing=Mathf.MoveTowards(landing,0,dt*5);
        air=Mathf.MoveTowards(air,motor.isGrounded ? 0 : 1,dt*10);
        stride=Mathf.MoveTowards(stride,Mathf.Clamp01(actual.magnitude/speed),dt*5);
        if(motor.isGrounded)
            phase=Mathf.Repeat(phase+dt*actual.magnitude/Mathf.Lerp(1.42f,1.04f,squat),1);
        breath+=dt*1.85f;
        Pose(dt);
        if(!finished && VisibleToSensor) exposure+=dt;
    }

    // Distance-based stance, then a smooth passing arc back to heel contact.
    static Vector3 Foot(float t,float crouch)
    {
        float reach=Mathf.Lerp(.355f,.26f,crouch);
        if(t<.5f) return new Vector3(reach*(1-4*t),.045f*Mathf.SmoothStep(0,1,(t-.38f)/.12f),
            16*Mathf.SmoothStep(0,1,(t-.38f)/.12f));
        float u=2*t-1;
        float lift=Mathf.Sin(Mathf.PI*u);
        return new Vector3(reach*(2*Mathf.SmoothStep(0,1,u)-1),.045f*(1-u)+.058f*lift,
            16*(1-u)+11*Mathf.Sin(2*Mathf.PI*u));
    }

    // KayKit medium rig: shoulder pitch, elbow flexion, hip pitch, knee flexion.
    Vector4 Clip(int clip,int side,float time)
    {
        if(samples==null)
        {
            var bytes=kayMotion.bytes;
            samples=new float[bytes.Length/4];
            System.Buffer.BlockCopy(bytes,0,samples,0,bytes.Length);
        }
        float f=Mathf.Clamp01(time)*60;
        int k=Mathf.Min(59,(int)f);
        int n=(clip*61+k)*8+side*4;
        Vector4 Read(int p)=>new(samples[p],samples[p+1],samples[p+2],samples[p+3]);
        return Vector4.Lerp(Read(n),Read(n+8),f-k);
    }

    Vector3 Locomotion(int style,int side)
    {
        if(!pfnnWalk)return Vector3.zero;
        if(walkSamples==null)
        {
            var bytes=pfnnWalk.bytes;
            walkSamples=new float[bytes.Length/4];
            System.Buffer.BlockCopy(bytes,0,walkSamples,0,bytes.Length);
        }
        float sample=phase*60;
        int frame=Mathf.Min(59,(int)sample);
        int index=((style*61+frame)*2+side)*3;
        Vector3 Read(int n)=>new(walkSamples[n],walkSamples[n+1],walkSamples[n+2]);
        return Vector3.Lerp(Read(index),Read(index+6),sample-frame);
    }

    // Solve against the actual two segment lengths, keeping the elbow below the palm.
    static Vector3 PalmPad(float side)=>new(side*.0085f,-.075f,.07f);
    void Support(int i,float amount)
    {
        int j=5+5*i;
        Transform upper=joints[j], lower=joints[j+1], hand=joints[12+i];
        float side=i*2-1;
        var normal=Vector3.forward*coverSide;
        var fingers=new Vector3(side*.27f,-.49f,.83f).normalized;
        var palm=new Vector3(-side,-.5f,.03f).normalized;
        var upright=Quaternion.LookRotation(Vector3.up+Vector3.right*(.28f*facingEnd),normal)
            *Quaternion.Inverse(Quaternion.LookRotation(fingers,palm));
        var pad=PalmPad(side);
        var goal=contact-upright*pad;
        var delta=goal-upper.position;
        float a=lower.localPosition.magnitude,b=hand.localPosition.magnitude;
        float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.01f,a+b-.002f);
        var direction=delta.normalized;
        var pole=Vector3.ProjectOnPlane(Vector3.down-Vector3.right*(.6f*facingEnd)-normal*.38f,direction).normalized;
        float along=(a*a+d*d-b*b)/(2*d);
        var elbow=upper.position+direction*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        var u=upper.localRotation;
        var l=lower.localRotation;
        var w=hand.localRotation;
        upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position)*upper.rotation;
        lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,goal-lower.position)*lower.rotation;
        hand.rotation=upright;
        hand.localRotation=Quaternion.Slerp(w,hand.localRotation,amount);
        lower.localRotation=Quaternion.Slerp(l,lower.localRotation,amount);
        upper.localRotation=Quaternion.Slerp(u,upper.localRotation,amount);
    }

    void Pose(float dt)
    {
        float a=phase*2*Mathf.PI;
        float wave=Mathf.Cos(a)*stride;
        float ease=(1-air)*(1-squat);
        float sway=Mathf.Sin(a+.08f)*stride*ease;
        float mirror=handedness;
        float lean=stride*2+48*squat+air*8+landing*13+balance+coverBlend*(5+peek*13);
        float height=.922f-stride*(.044f+.023f*Mathf.Cos(2*a))-.41f*squat-.115f*landing;
        float stagger=Mathf.Lerp(.12f,.047f,stride)*Mathf.Lerp(1,-mirror,coverBlend);
        joints[0].localPosition=new Vector3(-.019f*sway,height,-.15f*squat);
        joints[0].localRotation=Quaternion.Euler(0,wave*3*ease,-sway*1.15f);
        joints[1].localRotation=Quaternion.Euler(lean+Mathf.Sin(breath)*.46f,
            -wave*6.5f+mirror*coverBlend*(13-23*peek),bank+sway*1.7f+mirror*peek*7);
        joints[14].localRotation=Quaternion.Euler(-lean*.69f,-mirror*coverBlend*(38+22*peek),0);
        for(int i=0;i<2;i++)
        {
            int j=2+i*5;
            float side=i==0 ? -1 : 1;
            var walkMotion=Vector3.Lerp(Locomotion(0,i),Locomotion(1,i),squat);
            float locomotionWeight=pfnnWalk ? stride*(1-coverBlend)*(1-air) : 0;
            var foot=Foot(Mathf.Repeat(phase+i*.5f,1),squat)*stride;
            foot.x=Mathf.Lerp(foot.x,walkMotion.z*1.24f,locomotionWeight*.3f);
            float reach=foot.x*(1-2*sidestep)+squat*(.18f+side*stagger)
                +side*mirror*coverBlend*.048f;
            float drop=height-.095f-foot.y;
            const float thigh=.478f, shin=.357f;
            float knee=Mathf.Acos(Mathf.Clamp((reach*reach+drop*drop-thigh*thigh-shin*shin)/(2*thigh*shin),-1,1));
            float hip=(-Mathf.Atan2(reach,drop)-Mathf.Atan2(shin*Mathf.Sin(knee),thigh+shin*Mathf.Cos(knee)))*Mathf.Rad2Deg;
            var jump=Clip(2,i,Mathf.InverseLerp(5,-5,vertical));
            hip=Mathf.Lerp(hip,jump.z+side*14,air);
            knee=Mathf.Lerp(knee*Mathf.Rad2Deg,jump.w*.82f,air);
            joints[j].localRotation=Quaternion.Euler(hip,0,-side*(6-coverBlend*3));
            joints[j+1].localRotation=Quaternion.Euler(knee,0,0);
            joints[j+2].localRotation=Quaternion.Euler(-hip-knee+Mathf.Lerp(foot.z,24,air),0,0);
            var idle=Clip(0,i,Mathf.Repeat(breath/(2*Mathf.PI),1));
            var walk=Clip(1,i,phase);
            var crouch=Clip(3,i,phase);
            var sneak=Clip(4,i,phase);
            // Remove the stylised mannequin's raised shoulders; keep its timing.
            float rest=(idle.x-22)*.56f;
            float swing=Mathf.Lerp(rest,(walk.x-54)*.39f,stride);
            float low=(crouch.x-(i==0 ? 94 : 51))*.45f+(sneak.x-(i==0 ? 85 : -55))*.16f;
            swing=Mathf.Lerp(swing,rest*(1-stride)+low*stride,squat);
            swing=Mathf.Lerp(swing,walkMotion.x*Mathf.Lerp(1.05f,2.2f,squat),locomotionWeight);
            swing=Mathf.Lerp(swing*(1-.6f*coverBlend),(jump.x-65)*.64f,air);
            float bend=Mathf.Lerp((idle.y-43)*.8f,(walk.y-81)*.4f,stride);
            bend=Mathf.Lerp(bend,8+(crouch.y-75)*.25f*stride+rest,squat);
            bend=Mathf.Lerp(bend,Mathf.Lerp(4,8,squat)+walkMotion.y*.33f,locomotionWeight);
            bend=Mathf.Lerp(bend,jump.y*.55f,air);
            float support=side==-coverSide*facingEnd ? Mathf.SmoothStep(0,1,brace) : 0;
            var upper=joints[j+3];
            var forearm=joints[j+4];
            var wrist=joints[12+i];
            var oldUpper=upper.localRotation;
            var oldForearm=forearm.localRotation;
            var oldWrist=wrist.localRotation;
            float settle=Mathf.Sin(breath+.6f*side);
            float guard=coverBlend*(6+3*side*mirror+peek*5);
            joints[j+3].localRotation=Quaternion.Euler(swing-lean+7+squat*(15+side*7)+settle*1.2f,
                side*2,-side*(31-2*squat-3*air));
            joints[j+4].localRotation=Quaternion.Euler(21-bend-guard+settle*1.8f,-side*(2+6*squat),side*2);
            joints[12+i].localRotation=Quaternion.Euler(4-.15f*swing+settle*2,
                -side*(3+.08f*bend),side*(3+settle));
            joints[15+i].localRotation=Quaternion.Euler(0,-side*(43+settle*2+guard*.35f)*(1-support),0);
            joints[17+i].localRotation=Quaternion.Euler(8-20*support,side*(15+13*support),0);
            if(support>0) Support(i,support);
            // A simultaneous duck and release can flip the IK bend plane.
            // Bound joint speed until the arm has returned to the clip.
            if(support>0 || blendingArm[i])
            {
                bool Ease(Transform bone,Quaternion from)
                {
                    var target=bone.localRotation;
                    bone.localRotation=Quaternion.RotateTowards(from,target,dt*510);
                    return Quaternion.Angle(bone.localRotation,target)>.1f;
                }
                blendingArm[i]=Ease(upper,oldUpper) | Ease(forearm,oldForearm) | Ease(wrist,oldWrist);
                if(support>0) PalmError=Vector3.Distance(wrist.TransformPoint(PalmPad(side)),contact);
            }
        }
    }

    void LateUpdate()
    {
        var rot=Quaternion.Euler(pitch,yaw,0);
        var target=transform.position+Vector3.up*(1.23f-.49f*squat)+Vector3.right*cameraShift;
        var back=rot*Vector3.back;
        float distance=Physics.SphereCast(target,.13f,back,out var hit,4.5f,Course) ? Mathf.Max(.32f,hit.distance-.07f) : 4.5f;
        view.transform.SetPositionAndRotation(target+distance*back+Vector3.up*feedback.Offset,rot);
    }

    void OnGUI()
    {
        float scale=Mathf.Min(Screen.width/1100f,Screen.height/650f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        void Label(float x,float y,float width,string text,int size)
        {
            GUI.color=new Color(.03f,.08f,.12f,.86f);
            GUI.DrawTexture(new Rect(x,y,width,46),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(x,y,width,46),text,new GUIStyle(GUI.skin.label){
                alignment=TextAnchor.MiddleCenter,fontSize=size,fontStyle=FontStyle.Bold});
        }
        float z=transform.position.z;
        string hint=finished ? $"FINISH   /   Seen for {exposure:0.0} s    R restart" :
            Peeking ? "PEEKING    Release to tuck back" :
            Concealed && AtCorner ? $"Hold {(facingEnd<0 ? "A" : "D")} to peek    E leave cover" : Concealed ?
            (VisibleToSensor ? "EXPOSED    E leave cover" : "HIDDEN    A / D slide    E leave cover") :
            InCover ? "Taking cover" : Nearby(out _) ? "E    Take cover" :
            z<11 ? "01    Weave past the barriers" : z<22 ? "02    Jump the hurdles" :
            z<32 ? "03    Crouch under the gate" : z<46 ? "04    Hide behind the teal walls" : "05    Cross the finish";
        Label(24,22,400,hint,18);
        if(Watched) Label(24,74,260,VisibleToSensor ? $"SEEN    {exposure:0.0} s" : "OUT OF SIGHT",16);
        Label(w-185,22,161,timer.ToString("0.00")+"  s",22);
        if(GUI.Button(new Rect(w-185,74,161,29),"Landing motion: "+Mathf.RoundToInt(feedback.strength*100)+"%"))
            feedback.strength=feedback.strength==0 ? 1 : feedback.strength>.7f ? .65f : 0;
        Label((w-936)/2,h-66,936,"WASD   Move      E   Cover      C   Toggle crouch      CTRL   Hold crouch      SPACE   Jump      RMB   Look      R   Reset",15);
    }
}

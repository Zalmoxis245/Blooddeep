using System.Collections;
using UnityEngine;

namespace Blooddeep.Combat
{
    public sealed class CountForms : MonoBehaviour
    {
        const int W=404,H=214,X=280,Y=85,Hero=107;
        static readonly Color32 Black=new(48,0,19,255),Red=new(183,4,42,255),
            Fire=new(255,54,61,255),Light=new(255,202,151,255);
        readonly Color32[] pixels=new Color32[W*H];
        readonly Sprite[] poses=new Sprite[16];
        SpriteRenderer hero,art,fx;
        Texture2D canvas;
        bool inLane,originalFlip;
        Vector3 centre;

        internal void Setup(SpriteRenderer player,SpriteRenderer enemy)
        {
            hero=player;
            art=enemy;
            originalFlip=art.flipX;
            var texture=Resources.Load<Texture2D>("CazimirForms");
            int[] rows={0,310,615,943,1254};
            int[] cols={0,312,624,938,1254};
            int[] hips={154,466,777,1095,158,470,776,1092,161,470,771,1093,147,457,771,1091};
            int[] feet={292,292,292,290,605,605,604,605,923,923,923,923,1226,1225,1225,1225};
            float scale=texture.width/1254f;
            for(int i=0;i<16;i++)
            {
                int r=i/4,c=i%4;
                var cell=Rect.MinMaxRect(cols[c]*scale,texture.height-rows[r+1]*scale,
                    cols[c+1]*scale,texture.height-rows[r]*scale);
                var pivot=new Vector2((hips[i]*scale-cell.x)/cell.width,
                    (texture.height-(feet[i]-123)*scale-cell.y)/cell.height);
                poses[i]=Sprite.Create(texture,cell,pivot,210*scale,0,SpriteMeshType.FullRect);
            }
            fx=new GameObject("Count blood rites").AddComponent<SpriteRenderer>();
            fx.transform.SetParent(transform,true);
            fx.sharedMaterial=art.sharedMaterial;
            fx.sortingLayerID=art.sortingLayerID;
            fx.sortingOrder=art.sortingOrder+2;
            canvas=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            fx.sprite=Sprite.Create(canvas,new Rect(0,0,W,H),new Vector2((float)X/W,(float)Y/H),48,0,SpriteMeshType.FullRect);
            fx.enabled=false;
        }

        void OnDestroy()
        {
            foreach(var frame in poses) if(frame) Destroy(frame);
            if(fx) Destroy(fx.sprite);
            if(canvas) Destroy(canvas);
        }

        void Recenter()
        {
            if(inLane && hero) hero.transform.position=centre;
            inLane=false;
        }
        void OnDisable()=>Recenter();

        public IEnumerator Collapse()
        {
            fx.enabled=false;
            art.sprite=poses[15];
            for(float t=0;t<1;t+=Time.deltaTime)
            {
                art.color=new Color(1,1-t,1-t,1-t*t);
                yield return null;
            }
        }

        internal bool Show(CombatSession b,Vector3 home)
        {
            fx.enabled=false;
            var phase=b.Phase;
            if(!b.CurrentAttack.UsesLanes || phase!=CombatPhase.Defending) Recenter();
            art.flipX=b.Form==1 && originalFlip;
            bool rising=phase==CombatPhase.Rising;
            if(b.Form==1 && !rising)return false;
            System.Array.Clear(pixels,0,pixels.Length);
            float clock=Time.time;
            if(rising)
            {
                float t=b.RiseProgress;
                art.flipX=false;
                art.sprite=poses[t<.33f ? 11 : t<.62f ? 9 : b.Form==1 ? 7 : 12];
                for(int i=0;i<65;i++)
                {
                    float a=i*2.4f+8*t;
                    float d=12+80*Mathf.Abs(t-.55f)*2;
                    Drop(X+d*Mathf.Cos(a),Y-62+145*Mathf.Repeat(i*.37f+t,1),4*Mathf.Sin(t*Mathf.PI));
                }
            }
            else if(b.Form==3)
            {
                bool flying=phase==CombatPhase.Defending;
                int wing=(int)(clock*8)%4;
                art.sprite=poses[phase==CombatPhase.Victory ? 15 : !flying ? 12 : wing==3 ? 13 : 12+wing];
                if(!flying)return true;
                float lift=30+12*Mathf.Sin(clock*4);
                transform.position+=new Vector3(-.55f,lift/48);
                float beat=Mathf.Clamp01(1-(float)(CombatSession.BeatTime(b.Note)-b.RhythmTime)/.48f);
                for(int i=0;i<32;i++)
                {
                    float a=i*Mathf.PI/16+clock;
                    float d=76-28*beat;
                    Drop(X-26+d*Mathf.Cos(a),Y+lift+d*Mathf.Sin(a),2+beat);
                }
                for(int j=0;j<15;j++)
                {
                    float u=Mathf.Clamp01(beat-j*.022f);
                    if(u>0)Drop(Mathf.Lerp(X-71,Hero,u),Y+lift*(1-u)+20*Mathf.Sin(u*3.14f),6-j*.36f);
                }
            }
            else
            {
                art.sprite=poses[(int)(clock*3)%2];
                if(phase==CombatPhase.PlayerTurn || b.Finished)return true;
                Hybrid(b,clock);
            }
            fx.transform.position=home;
            canvas.SetPixels32(pixels);
            canvas.Apply(false,false);
            fx.enabled=true;
            return true;
        }

        void Hybrid(CombatSession b,float clock)
        {
            var a=b.CurrentAttack;
            bool ready=b.Phase==CombatPhase.Ready;
            float t=ready ? 0 : Mathf.Clamp01((float)b.Marker);
            float delta=(float)b.SecondsToImpact;
            float lunge=Mathf.SmoothStep(0,1,1-Mathf.Abs(delta)/.32f);
            float cast=Mathf.Clamp01(1-delta/.52f);
            int n=b.Note;
            switch(b.HybridMove)
            {
                case 0: // Three hooked claw trails converge on the parry.
                    art.sprite=poses[delta>.21f ? 2 : delta>-.12f ? 3 : 4];
                    transform.position+=Vector3.left*(2.48f*lunge);
                    for(int k=-1;k<=1;k++)
                    for(int j=0;j<34;j++)
                    {
                        float u=cast-j*.018f;
                        if(u>0)Drop(X-30-u*144,Y+37-65*u+k*11+27*Mathf.Sin(u*3.14f),lunge*(5-j*.12f));
                    }
                    break;
                case 1: // A palm strike sends a row of blood spikes across the floor.
                    art.sprite=poses[cast<.28f ? 10 : 4];
                    for(int j=0;j<25;j++)
                    {
                        float h=Mathf.Clamp01(1-Mathf.Abs(cast*23-j)/6);
                        float x=X-43-j*8;
                        for(int k=0;k<13;k++)Drop(x-k*.6f,Y-64+k*h*(3+j%3),h*(6-k*.42f));
                    }
                    break;
                case 2: // Alternating aerial passes.
                    float side=(n%2==0 ? 1 : -1);
                    art.sprite=poses[lunge>.18f ? 6 : 1];
                    transform.position+=new Vector3(-2.32f*lunge,side*.54f*lunge);
                    for(int i=0;i<34;i++)
                        Drop(X-106*lunge+i*2,Y+side*(26*lunge+i*.65f)+Mathf.Sin(i*.5f)*7,lunge*(4-i*.1f));
                    break;
                case 3: // Each tap forces the spear back toward the Count.
                    art.sprite=poses[ready ? 9 : b.Taps>5 ? 8 : 5];
                    if(b.Phase==CombatPhase.Feedback)break;
                    float push=ready ? 1 : Mathf.Max(1-t*10,(float)b.Taps/a.RequiredTaps);
                    BloodWeapon(new Vector2(Hero+8+78*push,Y-10),new Vector2(1,.14f),126-50*push,true);
                    break;
                case 4:
                    art.sprite=poses[ready ? 2 : t<.6f ? 10 : 5];
                    if(b.Phase!=CombatPhase.Defending)break;
                    if(!inLane){centre=hero.transform.position;inLane=true;}
                    hero.transform.position=Vector3.MoveTowards(hero.transform.position,
                        centre+Vector3.right*((b.Lane-1)*1.1f),Time.deltaTime*23);
                    for(int lane=0;lane<3;lane++)
                    {
                        int x=Hero+(lane-1)*53;
                        for(int j=-20;j<=20;j++)Dot(x+j,Y-65,2,lane==b.SafeLane ? Light : Fire);
                        if(lane==b.SafeLane)continue;
                        for(int k=0;k<3;k++)
                        for(int j=0;j<19;j++)
                            Drop(x+15*(k-1),H-18-144*t*t+j*2-6*k,5-j*.24f);
                    }
                    break;
                case 5: // Draw back after the feint, then release a converging volley.
                    art.sprite=poses[b.Feinted ? cast>.45f ? 5 : 9 : 10];
                    if(b.Phase==CombatPhase.Feedback)break;
                    float draw=b.Feinted ? 1-Mathf.Clamp01((t-.45f)*9) : t/.45f;
                    for(int j=-1;j<=1;j++)
                    {
                        var start=new Vector2(X-79-30*draw+9*Mathf.Abs(j),Y+6+40*j);
                        var end=new Vector2(Hero,Y-14+15*j);
                        BloodWeapon(Vector2.Lerp(start,end,cast*cast),start-end,56,false);
                    }
                    break;
                case 6: // Three thrusts from different angles.
                    art.sprite=poses[n==0 ? 4 : n==1 ? 8 : 2];
                    if(b.Phase==CombatPhase.Feedback)break;
                    var shaft=new Vector2(1,(n-1)*.28f).normalized;
                    var tip=new Vector2(Hero,Y-5)+shaft*(80*(1-cast*cast));
                    BloodWeapon(tip,shaft,104,true);
                    break;
                case 7: // Expanding concentric sonic waves.
                    art.sprite=poses[cast>.15f ? 7 : 9];
                    for(int k=0;k<3;k++)
                    for(int j=-28;j<=28;j++)
                    {
                        float r=Mathf.Max(0,142*cast-27*k);
                        Drop(X-29-r*Mathf.Cos(j*.021f),Y+26+r*Mathf.Sin(j*.021f),3-k*.6f);
                    }
                    break;
                case 8: // Five orbiting blood moons break formation and dive in sequence.
                    art.sprite=poses[cast>.35f ? 5 : 10];
                    for(int j=n;j<5;j++)
                    {
                        float u=j*1.257f+clock*2;
                        float dive=j==n ? cast*cast : 0;
                        float x=Mathf.Lerp(X+74*Mathf.Cos(u),Hero,dive);
                        float y=Mathf.Lerp(Y+17+71*Mathf.Sin(u),Y,dive);
                        Drop(x,y,11);
                        Dot(x+4,y+3,8,Black);
                        if(j==n)Dot(x-4,y,3,Light);
                    }
                    break;
            }
        }

        // Draw from the point back to the grip, with a dark edge and wet scarlet bevel.
        void BloodWeapon(Vector2 tip,Vector2 shaft,float length,bool spear)
        {
            shaft.Normalize();
            var side=new Vector2(-shaft.y,shaft.x);
            int head=spear ? 35 : 17;
            for(int i=0;i<=length;i++)
            {
                int width=spear ? 3 : 2;
                if(i<head)
                    width=Mathf.RoundToInt((spear ? 11 : 8)*Mathf.Min(i/(head*.72f),(head-i)/(head*.28f)));
                else if(!spear && i>length-15) width=3+(int)(i-length+15)/3;
                else if(spear && (i==head+2 || i==head+6 || i>length-5))width=5;
                for(int j=-width;j<=width;j++)
                {
                    var p=tip+i*shaft+j*side;
                    var shade=Mathf.Abs(j)==width ? Black : j==width-1 && i<head ? Light : j>=0 ? Fire : Red;
                    Dot(p.x,p.y,.76f,shade);
                }
            }
            for(int k=0;k<5;k++)
            {
                float age=Mathf.Repeat(Time.time*2+k*.39f,1);
                var p=tip+shaft*(head*.6f+k*length*.16f)-Vector2.up*(4+age*age*19);
                Drop(p.x,p.y,(1-age)*(spear ? 4 : 2.6f));
            }
        }

        void Drop(float x,float y,float radius)
        {
            if(radius<.6f)return;
            if(radius>=7) Dot(x,y,radius+1,Black);
            Dot(x,y,radius,Red);
            Dot(x-radius*.24f,y+radius*.2f,radius*.58f,Fire);
            if(radius>4) Dot(x-radius*.36f,y+radius*.35f,1,Light);
        }

        void Dot(float x,float y,float r,Color32 color)
        {
            for(int i=Mathf.Max(0,Mathf.CeilToInt(x-r));i<W && i<=x+r;i++)
            for(int j=Mathf.Max(0,Mathf.CeilToInt(y-r));j<H && j<=y+r;j++)
                if((i-x)*(i-x)+(j-y)*(j-y)<=r*r)pixels[j*W+i]=color;
        }
    }
}

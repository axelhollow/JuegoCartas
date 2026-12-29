using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// All temporary artwork lives below the HUD in a non-interactive canvas.
// Physics, queue membership and save coordinates always use the real cards.
public sealed class BoardEffects : MonoBehaviour
{
    static BoardEffects current;
    RectTransform surface;
    Camera cam;
    DayCycleManager day;
    Texture coin, glint, glow, frame, fill, badge, outline;
    readonly List<Texture2D> generated = new();
    readonly Stack<RawImage> pool = new();
    readonly List<Motion> active = new();
    readonly List<Hint> hints = new();
    readonly List<Meter> meters = new();
    readonly Stack<Meter> spareMeters = new();
    Transform held;

    sealed class Motion
    {
        public RawImage picture;
        public Transform target;
        public Renderer hidden;
        public LocalizedCardTitleOverlay overlay;
        public Vector2 from, to, size;
        public float start, duration, startScale, endScale, arc, turn;
        public bool shrink, sparkle, cash, reveal;
    }
    sealed class Hint { public Transform target; public RawImage ring, check; }
    sealed class Meter { public Slider source; public Transform card; public RawImage border, bar, tip; }
    static readonly Color32 Ink = new(62,34,52,255);
    static readonly Color32 Gold = new(255,209,94,255);

    public static void Install(DayCycleManager owner)
    {
        var node = new GameObject("Board feedback",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));
        node.layer=5;
        var rt=(RectTransform)node.transform;
        rt.SetParent(owner.canvasUI.transform,false);
        rt.SetAsFirstSibling();
        rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
        rt.offsetMin=rt.offsetMax=Vector2.zero;
        var group=node.GetComponent<CanvasGroup>();
        group.blocksRaycasts=group.interactable=false;
        current=node.AddComponent<BoardEffects>();
        current.day=owner;
        current.cam=Camera.main;
        current.surface=rt;
        current.InitArt();
        FarmTutorial.Install(owner);
    }

    Texture2D Draw(int w,int h,System.Func<float,float,Color32> paint)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave };
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)pixels[y*w+x]=paint(x+.5f,y+.5f);
        t.SetPixels32(pixels); t.Apply(false,true); generated.Add(t);
        return t;
    }

    void InitArt()
    {
        coin=Resources.Load<Texture2D>("ArteGranja/Sol");
        glint=Draw(64,64,(x,y)=>{
            float a=Mathf.Sqrt(Mathf.Abs(x-32)/32)+Mathf.Sqrt(Mathf.Abs(y-32)/32);
            return a<.80f ? new Color32(255,255,225,255) : a<1f ? Gold : default;
        });
        glow=Draw(176,244,(x,y)=>{
            float e=Mathf.Min(Mathf.Min(x,176-x),Mathf.Min(y,244-y));
            return e<2 || e>11 ? default : e<4 || e>9 ? Ink : e<6 ? new Color32(255,249,189,255) : new Color32(141,236,99,255);
        });
        badge=Draw(64,64,(x,y)=>{
            float r=Vector2.Distance(new Vector2(x,y),new Vector2(32,32));
            if(r>31)return default;
            if(r>27)return Ink;
            if(r>24)return new Color32(234,255,176,255);
            if((x>=14 && x<=28 && Mathf.Abs(y-(45-x))<4)||(x>=26 && x<=50 && Mathf.Abs(y-(x-9))<4))return Ink;
            return new Color32(154,224,91,255);
        });
        frame=Draw(264,36,(x,y)=>{
            float r=new Vector2(Mathf.Max(0,Mathf.Abs(x-132)-113),y-18).magnitude;
            return r>18 ? default : r>14 ? Ink : r>11 ? new Color32(255,223,150,255) : new Color32(80,48,57,255);
        });
        fill=Draw(240,20,(x,y)=>y>15 ? new Color32(213,250,146,255) : y<4 ? new Color32(65,145,91,255) :
            ((int)(x+y*.6f)%30<5 ? new Color32(134,213,94,255) : new Color32(162,226,101,255)));
        outline=Draw(48,48,(x,y)=>{
            float r=new Vector2(x-24,y-24).magnitude;
            return r>23 ? default : r>19 ? Ink : r>14 ? Gold : new Color32(255,248,200,255);
        });
    }

    RawImage Take(Texture tex)
    {
        RawImage image;
        if(pool.Count>0) image=pool.Pop();
        else
        {
            var obj=new GameObject("FX",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
            obj.layer=5;
            image=obj.GetComponent<RawImage>();
            image.raycastTarget=false;
            image.rectTransform.SetParent(surface,false);
        }
        image.enabled=true; image.texture=tex; image.color=Color.white; image.uvRect=new Rect(0,0,1,1);
        image.rectTransform.localRotation=Quaternion.identity;
        image.rectTransform.SetAsLastSibling();
        image.gameObject.SetActive(true);
        return image;
    }
    void Put(RawImage image) { image.gameObject.SetActive(false); pool.Push(image); }
    Vector2 Point(Vector3 pos)
    {
        Vector2 v=cam.WorldToViewportPoint(pos);
        return Vector2.Scale(v-Vector2.one*.5f,surface.rect.size);
    }
    float Unit => surface.rect.height/(2*cam.orthographicSize);
    static void Place(RawImage image, Vector2 center, Vector2 size)
    {
        image.rectTransform.anchoredPosition=center;
        image.rectTransform.sizeDelta=size;
    }

    static Texture Art(GameObject go) => go.TryGetComponent(out MeshRenderer r) && r.sharedMaterial ? r.sharedMaterial.mainTexture : null;
    static Vector2 Size(Transform t) => new(t.lossyScale.x,t.lossyScale.z);
    Motion Fly(Texture tex, Vector2 from, Vector2 to, Vector2 size, float length, float delay=0)
    {
        var m=new Motion { picture=Take(tex), from=from, to=to, size=size, start=Time.unscaledTime+delay,
            duration=length, startScale=1, endScale=1 };
        m.picture.enabled=false;
        active.Add(m);
        return m;
    }
    void Burst(Vector2 center,int count,float radius)
    {
        for(int i=0;i<count;i++)
        {
            float angle=i*2.39996f;
            Vector2 ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var m=Fly(glint,center+ray*radius*.45f,center+ray*radius*(1.1f+.14f*(i%3)),
                Vector2.one*(.36f+.13f*(i%3)),.38f+.05f*(i%3),i%4*.025f);
            m.sparkle=true;
            m.turn=i%2==0?40:-40;
        }
    }

    // Only the image moves. Interrupting a reveal immediately returns control to the card.
    public static void Arrive(GameObject go,Vector3 start,float delay=0, bool deal=false)
    {
        if(!current || !go || !go.TryGetComponent(out MeshRenderer r) || !Art(go))return;
        Vector2 point=current.Point(start);
        var m=current.Fly(Art(go),point,point,Size(go.transform),deal?.34f:.23f,delay);
        m.target=go.transform; m.hidden=r;
        m.overlay=go.GetComponent<LocalizedCardTitleOverlay>();
        m.startScale=deal?.34f:.68f; m.reveal=true;
        m.arc=deal?1.18f:.22f;
        m.turn=deal?Mathf.Clamp((start.x-go.transform.position.x)*9,-26,26):6;
        r.forceRenderingOff=true;
        if(m.overlay)m.overlay.SetRevealing(true);
    }

    public static void FinishReveal(Transform card)
    {
        if(!current)return;
        for(int i=current.active.Count-1;i>=0;i--)
            if(current.active[i].reveal && current.active[i].target==card)current.Finish(i);
    }

    public static void Deal(GameObject pack,List<GameObject> cards,float radiusX,float radiusZ)
    {
        if(cards.Count==0 || !pack.activeSelf)return;
        var origin=pack.transform.position;
        OpenPack(pack);
        pack.SetActive(false);
        var center=origin;
        float half=(cards.Count-1)*.5f;
        float step=Mathf.Max(2.15f,radiusX);
        float bow=Mathf.Min(.65f,radiusZ*.3f);
        var camera=Camera.main;
        if(camera && camera.orthographic)
        {
            float xMargin=Mathf.Max(0,camera.orthographicSize*camera.aspect-half*step-1.1f);
            float zMargin=Mathf.Max(0,camera.orthographicSize-2.2f);
            var view=camera.transform.position;
            center.x=Mathf.Clamp(center.x,view.x-xMargin,view.x+xMargin);
            center.z=Mathf.Clamp(center.z,view.z-zMargin,view.z+zMargin);
        }
        // Avoid covering the shop or an existing pile when opening at its delivery point.
        float best=float.MaxValue;
        Vector3 landing=center;
        for(int i=0;i<9;i++)
        {
            Vector3 trial=center+Vector3.forward*(i==0?0:((i%2==1?-1:1)*((i+1)/2)*1.1f));
            if(camera && Mathf.Abs(camera.transform.position.z-trial.z)>Mathf.Max(0,camera.orthographicSize-1.9f))continue;
            int blocked=0;
            foreach(var col in Physics.OverlapBox(trial,new Vector3(half*step+1,1.2f,1.65f)))
                if(col.CompareTag("Draggable") || col.CompareTag("Sobre") || col.CompareTag("Mercado") || col.GetComponent<ComprarSobre>())blocked++;
            if(blocked<best){best=blocked;landing=trial;}
            if(blocked==0)break;
        }
        for(int i=0;i<cards.Count;i++)
        {
            float offset=i-half;
            var position=landing+Vector3.right*(offset*step)+Vector3.forward*(bow*(.5f-Mathf.Abs(offset)));
            position.y=-.845f;
            var card=Instantiate(cards[i],position,cards[i].transform.rotation);
            Arrive(card,origin,.06f+i*.064f,true);
        }
        AudioManager.TryPlaySFX("Dejar");
        Destroy(pack);
    }

    static void OpenPack(GameObject pack)
    {
        if(!current || !Art(pack))return;
        Vector2 c=current.Point(pack.transform.position), size=Size(pack.transform);
        for(int i=0;i<2;i++)
        {
            float dir=i==0?-1:1;
            var m=current.Fly(Art(pack),c+Vector2.right*dir*size.x*current.Unit*.25f,
                c+new Vector2(dir*1.65f,-.5f)*current.Unit,new Vector2(size.x*.5f,size.y),.37f);
            m.picture.uvRect=new Rect(i*.5f,0,.5f,1);
            m.turn=-dir*34; m.shrink=true; m.arc=.68f;
        }
        current.Burst(c,12,1.9f*current.Unit);
    }

    public static void Consume(GameObject card, Vector3 destination)
    {
        if(!current || !card || !Art(card))return;
        var m=current.Fly(Art(card),current.Point(card.transform.position),current.Point(destination),Size(card.transform),.19f);
        m.shrink=true; m.turn=12; m.endScale=.12f;
    }
    public static void Complete(GameObject output,Transform origin)
    {
        if(!current)return;
        Arrive(output,origin.position,.08f,true);
        current.Burst(current.Point(output.transform.position),8,1.4f*current.Unit);
    }
    public static void Sale(GameObject card, Transform market,int amount)
    {
        if(!current)return;
        Consume(card,market.position);
        var c=current.Point(market.position);
        current.Burst(c,7,1.2f*current.Unit);
        int count=Mathf.Clamp(amount,1,6);
        for(int i=0;i<count;i++)
        {
            var m=current.Fly(current.coin,c+Vector2.right*((i%3)-1)*.35f*current.Unit,c,
                Vector2.one*.62f,.54f,.06f*i);
            m.arc=1.6f+.42f*(i%3);m.cash=true; m.endScale=.45f;
        }
    }

    void Finish(int i)
    {
        var m=active[i];
        if(m.hidden)m.hidden.forceRenderingOff=false;
        if(m.overlay)m.overlay.SetRevealing(false);
        Put(m.picture);
        active.RemoveAt(i);
    }
    void Animate()
    {
        float unit=Unit;
        for(int i=active.Count-1;i>=0;i--)
        {
            var m=active[i];
            float t=(Time.unscaledTime-m.start)/m.duration;
            if(t>=1 || (m.reveal && !m.target)){Finish(i);continue;}
            if(t<0)continue;
            m.picture.enabled=true;
            if(m.target)m.to=Point(m.target.position);
            if(m.cash)m.to=surface.InverseTransformPoint(day.monedasActuales.transform.position);
            float ease=m.cash?t*t:1-Mathf.Pow(1-t,3);
            float arc=4*t*(1-t);
            float scale=Mathf.Lerp(m.startScale,m.endScale,ease);
            if(m.reveal)scale+=.09f*Mathf.Sin(t*Mathf.PI);
            if(m.sparkle)scale*=Mathf.Sin(t*Mathf.PI);
            if(m.shrink)m.picture.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,t));
            Vector2 pos=Vector2.Lerp(m.from,m.to,ease)+Vector2.up*(arc*unit*m.arc);
            Place(m.picture,pos,m.size*(scale*unit));
            m.picture.rectTransform.localRotation=Quaternion.Euler(0,0,m.turn*(m.reveal?1-ease:t));
        }
    }

    public static bool Compatible(Transform station,CartasJson input)
    {
        if(!station || !input || station==input.transform || station.IsChildOf(input.transform))return false;
        if(station.TryGetComponent(out CartasJson fusion) && fusion.Accepts(input))return true;
        if(station.TryGetComponent(out MaquinaProduccion machine) && machine.Accepts(input))return true;
        if(station.TryGetComponent(out Procesosmultiples maker) && maker.Accepts(input))return true;
        return station.TryGetComponent(out Criadero nursery) && nursery.Accepts(input);
    }

    public static void ShowHints(Transform card)
    {
        if(!current || !card.TryGetComponent(out CartasJson input))return;
        ClearHints();
        current.held=card;
        foreach(var drag in FindObjectsOfType<DragAndDropController>())
        {
            var tr=drag.transform;
            if(CardStackQueue.Root(tr)!=tr || !Compatible(tr,input))continue;
            current.hints.Add(new Hint {target=tr,ring=current.Take(current.glow),check=current.Take(current.badge)});
        }
    }
    public static void ClearHints()
    {
        if(!current)return;
        foreach(var h in current.hints){current.Put(h.ring);current.Put(h.check);}
        current.hints.Clear();current.held=null;
    }
    void DrawHints()
    {
        if(!held){ if(hints.Count>0)ClearHints(); return; }
        float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*7);
        foreach(var h in hints)
        {
            if(!h.target){h.ring.enabled=h.check.enabled=false;continue;}
            Vector2 size=Size(h.target);
            Vector2 pos=Point(h.target.position);
            Place(h.ring,pos,(size+Vector2.one*(.26f+.08f*pulse))*Unit);
            Place(h.check,pos+new Vector2(-size.x*.51f,size.y*.419f)*Unit,Vector2.one*Mathf.Max(28,Unit*(.57f+.06f*pulse)));
        }
    }

    public static void Track(Transform station, Slider slider)
    {
        if(!current || !slider)return;
        foreach(var item in current.meters)if(item.source==slider)return;
        // The serialized slider remains the source of progress. Its old handle is decorative.
        var group=slider.GetComponent<CanvasGroup>();
        if(!group)group=slider.gameObject.AddComponent<CanvasGroup>();
        group.alpha=0; group.blocksRaycasts=group.interactable=false;
        var meter=current.spareMeters.Count>0?current.spareMeters.Pop():
            new Meter{ border=current.Take(current.frame),bar=current.Take(current.fill),tip=current.Take(current.outline) };
        meter.card=station;meter.source=slider;
        meter.border.gameObject.SetActive(true);meter.bar.gameObject.SetActive(true);meter.tip.gameObject.SetActive(true);
        current.meters.Add(meter);
    }
    void DrawMeters()
    {
        for(int i=meters.Count-1;i>=0;i--)
        {
            Meter m=meters[i];
            if(!m.card || !m.source || !m.source.isActiveAndEnabled)
            {
                m.border.gameObject.SetActive(false);m.bar.gameObject.SetActive(false);m.tip.gameObject.SetActive(false);
                m.source=null; m.card=null; spareMeters.Push(m);meters.RemoveAt(i);continue;
            }
            float w=Mathf.Clamp(Unit*2.15f,80,330),h=Mathf.Clamp(w*.132f,14,30);
            Vector2 pos=Point(m.card.position)+Vector2.up*(Unit*Size(m.card).y*.5f+h*.98f);
            float f=m.source.normalizedValue,track=w-h;
            Place(m.border,pos,new Vector2(w,h));
            Place(m.bar,pos+Vector2.left*(track*(1-f)*.5f),new Vector2(track*f,h*.55f));
            m.bar.uvRect=new Rect(0,0,f,1);
            Place(m.tip,pos+Vector2.right*((f-.5f)*track),Vector2.one*h*.91f);
        }
    }

    void LateUpdate()
    {
        if(!cam || surface.rect.height<=0)return;
        Animate();DrawMeters();DrawHints();
    }
    void OnDestroy()
    {
        if(current==this)current=null;
        foreach(var tex in generated)Destroy(tex);
        foreach(var m in active)
        {
            if(m.hidden)m.hidden.forceRenderingOff=false;
            if(m.overlay)m.overlay.SetRevealing(false);
        }
    }
}

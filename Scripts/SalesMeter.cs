using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The display catches up to sales one goal at a time. Pack odds always use the live total.
public sealed class SalesMeter : MonoBehaviour
{
    public static bool OverHud => activePanel && activePanel.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(activePanel,Input.mousePosition);
    static RectTransform activePanel;
    static readonly Color32 Ink=new(57,31,49,255), Bark=new(109,57,58,255),
        Honey=new(255,201,87,255), Paper=new(255,239,201,255), Leaf=new(192,233,118,255);
    static IReadOnlyList<PackProgress.Reward> Steps=>PackProgress.Rewards;
    readonly List<Texture2D> made=new();
    readonly Dictionary<string,Texture2D> art=new();
    PackProgress model;
    DayCycleManager day;
    RectTransform panel, preview, pointer, burst, detail;
    RawImage card, pack, fill, shine, latch, bigCard, wrapper, medal, glimmer;
    TextMeshProUGUI label, count, plus, heading, title, source, caption;
    CanvasGroup toast;
    readonly RawImage[] sparks=new RawImage[24];
    Texture2D coin, star;
    float clock, motion, gainAge=10, win=-1, hold, gain;
    int index, shown, start, end;
    bool hovering, ready;

    public static SalesMeter Create(DayCycleManager owner,PackProgress model)
    {
        var meter=owner.gameObject.AddComponent<SalesMeter>();
        meter.day=owner;meter.model=model;
        meter.Build();
        model.Sold+=meter.OnSale;
        return meter;
    }

    static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform));
        go.layer=5;
        var rt=(RectTransform)go.transform;
        rt.SetParent(parent,false);
        rt.anchoredPosition=new Vector2(x,y);
        rt.sizeDelta=new Vector2(w,h);
        return rt;
    }
    static RawImage Pic(Transform parent,string name,Texture tex,float x,float y,float w,float h)
    {
        var img=Box(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
        img.raycastTarget=false;img.texture=tex;
        return img;
    }
    Texture2D Art(string id)
    {
        if(!art.TryGetValue(id,out var tex))art[id]=tex=Resources.Load<Texture2D>("ArteGranja/"+id);
        return tex;
    }
    Texture2D Paint(int w,int h,System.Func<float,float,Color32> pixel)
    {
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        var dots=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)dots[y*w+x]=pixel(x+.5f,y+.5f);
        tex.SetPixels32(dots);tex.Apply(false,true);made.Add(tex);return tex;
    }

    // Hand-coloured, stepped bevels match the existing dark wood and brass HUD.
    RawImage Plaque(Transform parent,string name,float x,float y,int w,int h,int radius,bool inset=false)
    {
        var texture=Paint(w,h,(px,py)=>{
            float dx=Mathf.Max(0,Mathf.Abs(px-w*.5f)-w*.5f+radius);
            float dy=Mathf.Max(0,Mathf.Abs(py-h*.5f)-h*.5f+radius);
            float d=radius-Mathf.Sqrt(dx*dx+dy*dy);
            if(d<0)return default;
            if(d<3)return Ink;
            if(inset)return d<5?new Color32(149,83,66,255):new Color32(70,38,53,255);
            if(py<7)return new Color32(72,38,52,255);
            if(d<6 || py<10)return py>h*.55f?new Color32(242,164,92,255):new Color32(186,102,70,255);
            if(d<8)return Ink;
            return py>h-12?new Color32(149,85,73,255):Bark;
        });
        return Pic(parent,name,texture,x,y,w,h);
    }

    TextMeshProUGUI Text(Transform parent,string name,float x,float y,float w,float h,float size,Color32 colour)
    {
        var t=Box(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=LanguageManager.Instance && LanguageManager.Instance.CurrentFont?
            LanguageManager.Instance.CurrentFont:day.monedasActuales.font;
        t.raycastTarget=false;t.color=colour;t.fontStyle=FontStyles.Bold;
        t.enableWordWrapping=false;t.enableAutoSizing=true;
        t.fontSize=t.fontSizeMax=size;t.fontSizeMin=10;
        t.alignment=TextAlignmentOptions.Midline;
        return t;
    }
    static void Bind(TextMeshProUGUI t,string key,string fallback)
    {
        if(!t.TryGetComponent(out LocalizedTextLabel l))l=t.gameObject.AddComponent<LocalizedTextLabel>();
        l.Configure(key.StartsWith("Sales.")?"UI String Table":"Card Data",key,fallback,t);
    }

    void Build()
    {
        coin=Art("Sol");
        star=Paint(64,64,(x,y)=>{
            float r=Mathf.Sqrt(Mathf.Abs(x-32)/32)+Mathf.Sqrt(Mathf.Abs(y-32)/32);
            return r>1?default:r>.78f?Honey:new Color32(255,255,240,255);
        });
        panel=Box(day.canvasUI.transform,"Pack progress",0,-57,436,86);
        panel.anchorMin=panel.anchorMax=new Vector2(.49f,1);
        panel.SetSiblingIndex(1);
        activePanel=panel;
        var group=panel.gameObject.AddComponent<CanvasGroup>();
        group.interactable=group.blocksRaycasts=false;
        Plaque(panel,"Walnut",0,0,436,86,17);
        pack=Pic(panel,"Pack",null,-180,3,44,69);
        pack.rectTransform.localRotation=Quaternion.Euler(0,0,7);
        label=Text(panel,"Next card",-7,19,242,32,25,Paper);
        Pic(panel,"Left jewel",star,-143,19,16,16);
        Pic(panel,"Right jewel",star,128,19,16,16);
        Plaque(panel,"Track",-65,-14,178,29,14,true);
        var stripes=Paint(192,19,(x,y)=>{
            bool gold=(x+y*.6f)%32<6;
            return y>15?new Color32(255,246,167,255):y<4?new Color32(234,130,48,255):
                gold?new Color32(255,225,111,255):Honey;
        });
        fill=Pic(panel,"Honey",stripes,-148,-14,0,17);
        fill.rectTransform.pivot=new Vector2(0,.5f);
        shine=Pic(panel,"Glint",star,-148,-14,25,32);
        pointer=shine.rectTransform;
        Pic(panel,"Sales coin",coin,43,-14,24,24);
        count=Text(panel,"Sales",100,-14,89,31,22,Paper);
        preview=Box(panel,"Preview",178,2,70,88);
        preview.localRotation=Quaternion.Euler(0,0,-6);
        card=Pic(preview,"Card",null,0,0,75,84);
        // Keep only the illustrated part and the frame, never two empty text fields.
        card.uvRect=new Rect(0,.507f,1,.493f);
        Plaque(preview,"Card backing",0,0,78,82,9).transform.SetAsFirstSibling();
        latch=Pic(preview,"Lock",Resources.Load<Texture2D>("Fusiones/_lock"),20,-26,28,33);
        latch.uvRect=new Rect(44f/1245,26f/120,62f/1245,77f/120);
        medal=Pic(preview,"Complete",star,0,0,89,89);
        plus=Text(panel,"Income",40,-59,160,40,30,Honey);
        
        plus.outlineColor=Ink;plus.outlineWidth=.26f;
        plus.gameObject.SetActive(false);

        detail=Box(panel,"Unlock details",0,-152,522,184);
        toast=detail.gameObject.AddComponent<CanvasGroup>();
        burst=Box(detail,"Sparks",0,0,0,0);
        for(int i=0;i<sparks.Length;i++)sparks[i]=Pic(burst,"Spark",i%4==0?coin:star,0,0,28,28);
        Plaque(detail,"Plaque",0,0,512,172,26);
        Plaque(detail,"Medallion",-179,3,124,138,15,true);
        bigCard=Pic(detail,"Reward",null,-179,4,126,126);
        glimmer=Pic(detail,"Twinkle",star,-127,58,48,48);
        heading=Text(detail,"Status",60,55,330,35,23,Honey);
        title=Text(detail,"Prize",60,14,339,52,38,Paper);
        wrapper=Pic(detail,"Wrapper",null,-73,-39,33,52);
        source=Text(detail,"Destination",82,-38,262,40,25,Leaf);
        caption=Text(detail,"Guarantee",0,-108,500,40,22,Paper);
        Plaque(detail,"Ribbon",0,-107,446,49,19,true).transform.SetSiblingIndex(caption.transform.GetSiblingIndex());
        caption.rectTransform.sizeDelta=new Vector2(418,38);
        detail.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    public void ResetDisplay()
    {
        index=model.Unlocked;
        shown=start=end=model.Total;
        win=-1;gainAge=10;motion=1;hovering=false;ready=true;
        detail.gameObject.SetActive(false);plus.gameObject.SetActive(false);
        SelectGoal();
    }
    void SelectGoal()
    {
        bool done=index>=Steps.Count;
        panel.Find("Left jewel").gameObject.SetActive(!done);
        panel.Find("Right jewel").gameObject.SetActive(!done);
        card.enabled=latch.enabled=pack.enabled=!done;medal.enabled=done;
        if(done)
        {
            Bind(label,"Sales.Done","Todas desbloqueadas");
            card.texture=null;pack.texture=null;
            pack.enabled=true;pack.texture=coin;
            pack.rectTransform.sizeDelta=new Vector2(49,49);
        }
        else
        {
            var r=Steps[index];
            Bind(label,"CardTitle:"+r.card,r.card);
            card.texture=Art(r.card);pack.texture=Art(r.wrapper);
            pack.rectTransform.sizeDelta=new Vector2(44,69);
        }
        UpdateBar();
    }

    void UpdateBar()
    {
        bool done=index==Steps.Count;
        int target=done?Steps[index-1].goal:Steps[index].goal;
        float f=done?1:Mathf.Clamp01(shown/(float)target);
        count.text=done?shown.ToString():shown+"/"+target;
        fill.rectTransform.sizeDelta=new Vector2(166*f,17);
        fill.uvRect=new Rect(0,0,f,1);
        pointer.anchoredPosition=new Vector2(-148+166*f,-14);
        shine.enabled=f>0;
    }
    void OnSale(int amount)
    {
        gain=gainAge<.38f?gain+amount:amount;
        gainAge=0;plus.text="+"+gain;
        plus.gameObject.SetActive(true);
        if(win<0)Aim();
    }
    void Aim()
    {
        start=shown;motion=0;
        end=index<Steps.Count?Mathf.Min(model.Total,Steps[index].goal):model.Total;
    }
    void ShowDetail(bool won)
    {
        var r=Steps[index];
        detail.gameObject.SetActive(true);
        caption.gameObject.SetActive(true);
        detail.Find("Ribbon").gameObject.SetActive(true);
        bigCard.texture=Resources.Load<Texture2D>("Fusiones/"+r.card);
        wrapper.texture=Art(r.wrapper);
        Bind(heading,won?"Sales.Unlocked":"Sales.Next",won?"¡Carta desbloqueada!":"Próxima carta");
        Bind(title,"CardTitle:"+r.card,r.card);
        Bind(source,"StationTitle:"+r.station,r.pack);
        if(won && model.NextGuaranteed(index))
            Bind(caption,"Sales.First","Garantizada en el próximo sobre");
        else
            Bind(caption,"Sales.Total","Ventas acumuladas");
        burst.gameObject.SetActive(won);
        detail.anchoredPosition=won?new Vector2(-654,-259):new Vector2(0,-152);
        bigCard.rectTransform.localRotation=Quaternion.identity;
        detail.localScale=Vector3.one;toast.alpha=1;
    }

    void Celebrate()
    {
        win=0;hold=model.Unlocked>index+1?1.48f:2.28f;
        hovering=false;latch.enabled=false;ShowDetail(true);
        AudioManager.TryPlaySFX("Listo");
    }

    void DrawWin(float dt)
    {
        win+=dt;
        if(caption.gameObject.activeSelf && !model.NextGuaranteed(index))
        {
            detail.Find("Ribbon").gameObject.SetActive(false);
            caption.gameObject.SetActive(false);
        }
        float p=Mathf.Clamp01(win/.33f)-1;
        detail.localScale=Vector3.one*(1+2.7f*p*p*p+1.7f*p*p);
        float enter=1-Mathf.Pow(1-Mathf.Clamp01(win/.36f),3);
        detail.anchoredPosition=Vector2.Lerp(new Vector2(158,-40),new Vector2(-654,-259),enter);
        toast.alpha=Mathf.Clamp01((hold-win)/.22f);
        if(RectTransformUtility.RectangleContainsScreenPoint(detail,Input.mousePosition))toast.alpha*=.18f;
        bigCard.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(win*17)*12*Mathf.Exp(-3*win));
        glimmer.rectTransform.localScale=Vector3.one*(.85f+.35f*Mathf.Cos(win*9));
        for(int i=0;i<sparks.Length;i++)
        {
            float t=Mathf.Clamp01((win-.12f-.04f*(i%4))/(.74f+.095f*(i%5)));
            var dot=sparks[i];
            dot.enabled=t>0 && t<1;
            if(!dot.enabled)continue;
            float a=2*Mathf.PI*i/sparks.Length;
            float f=1-(1-t)*(1-t);
            dot.rectTransform.anchoredPosition=new Vector2(Mathf.Cos(a)*(208+f*(105+i%3*53)),
                Mathf.Sin(a)*(68+f*145)+55*t-90*t*t);
            dot.rectTransform.localScale=Vector3.one*(1.15f-.75f*t);
            dot.rectTransform.localRotation=Quaternion.Euler(0,0,240*t);
            dot.color=new Color(1,1,1,Mathf.Clamp01(3*(1-t)));
        }
        if(win<hold)return;
        win=-1;detail.gameObject.SetActive(false);
        index++;SelectGoal();Aim();
    }
    void LateUpdate()
    {
        if(!ready || !panel)return;
        bool visible=!FarmTutorial.IsOpen && !EscManager.IsOpen && !FusionGuide.IsOpen;
        if(panel.gameObject.activeSelf!=visible)panel.gameObject.SetActive(visible);
        if(!panel.gameObject.activeInHierarchy)return;
        float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
        clock+=dt;gainAge+=dt;
        if(gainAge<.94f)
        {
            plus.rectTransform.anchoredPosition=new Vector2(45,-85+gainAge*35);
            plus.alpha=Mathf.Clamp01((.94f-gainAge)*3);
            plus.rectTransform.localScale=Vector3.one*(1+.34f*Mathf.Sin(Mathf.Clamp01(gainAge*3)*Mathf.PI));
        }
        else if(plus.gameObject.activeSelf)plus.gameObject.SetActive(false);
        panel.localScale=Vector3.one*(1+.029f*Mathf.Sin(Mathf.Clamp01(gainAge*3.4f)*Mathf.PI));
        preview.anchoredPosition=new Vector2(178,3+Mathf.Sin(clock*3.6f)*2.6f);
        preview.localRotation=Quaternion.Euler(0,0,-6+Mathf.Sin(clock*3)*2+Mathf.Sin(gainAge*30)*13*Mathf.Exp(-gainAge*6));
        pointer.localScale=Vector3.one*(.88f+.22f*Mathf.Cos(clock*8));
        if(win>=0){DrawWin(dt);return;}
        if(shown!=end)
        {
            motion=Mathf.Min(1,motion+dt/.46f);
            int next=motion>=1?end:start+(int)((end-start)*(1-System.Math.Pow(1-motion,3)));
            if(next!=shown){shown=next;UpdateBar();}
        }
        if(index<Steps.Count && shown>=Steps[index].goal){Celebrate();return;}
        bool over=index<Steps.Count && !Input.GetMouseButton(0) && OverHud;
        if(over!=hovering)
        {
            hovering=over;
            if(over)ShowDetail(false);else detail.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        if(activePanel==panel)activePanel=null;
        if(model)model.Sold-=OnSale;
        foreach(var tex in made)Destroy(tex);
    }
}
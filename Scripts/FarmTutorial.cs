using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FarmTutorial : MonoBehaviour
{
    static FarmTutorial current;
    readonly RectTransform[] pages=new RectTransform[2];
    readonly RectTransform[] emphasis=new RectTransform[2];
    RectTransform shade;
    int visible=-1;
    float start;
    public static bool IsOpen => current && current.Page>=0;
    int Page => pages[0] && pages[0].gameObject.activeInHierarchy ? 0 :
        pages[1] && pages[1].gameObject.activeInHierarchy ? 1 : -1;

    public static void Install(DayCycleManager day)
    {
        var hud=day.canvasUI.transform;
        var a=hud.Find("Tutorial_1") as RectTransform;
        var b=hud.Find("Tutorial_2") as RectTransform;
        if(!a || !b)return;
        current=day.gameObject.AddComponent<FarmTutorial>();
        current.pages[0]=a;
        current.pages[1]=b;
        current.shade=Tile(hud,"Backdrop",0,0,0,0,null,new Color32(42,25,48,150));
        current.shade.GetComponent<RawImage>().raycastTarget=true;
        current.shade.anchorMin=Vector2.zero;current.shade.anchorMax=Vector2.one;
        current.shade.gameObject.SetActive(false);
        for(int i=0;i<2;i++)current.Layout(i);
    }

    static RectTransform Tile(Transform parent,string name,float x,float y,float w,float h,Texture texture,Color color)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        obj.layer=5;
        var img=obj.GetComponent<RawImage>();
        img.texture=texture;img.color=color;img.raycastTarget=false;
        var rect=img.rectTransform;
        rect.SetParent(parent,false);
        rect.sizeDelta=new Vector2(w,h);rect.anchoredPosition=new Vector2(x,y);
        return rect;
    }

    static Texture Icon(string id) => Resources.Load<Texture2D>("Fusiones/"+id);
    static void Stroke(Transform parent,Vector2 from,Vector2 to,float width,Color color)
    {
        var line=Tile(parent,"Stroke",(from.x+to.x)/2,(from.y+to.y)/2,(to-from).magnitude,width,null,color);
        line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(to.y-from.y,to.x-from.x)*Mathf.Rad2Deg);
    }

    void Layout(int index)
    {
        bool first=index==0;
        var page=pages[index];
        page.SetAsLastSibling();
        page.anchoredPosition=Vector2.zero;
        page.sizeDelta=new Vector2(1020,600);
        var title=page.Find("titulo").GetComponent<TextMeshProUGUI>();
        title.rectTransform.anchoredPosition=new Vector2(0,193);
        title.rectTransform.sizeDelta=new Vector2(840,84);
        title.enableAutoSizing=true;
        title.fontSize=title.fontSizeMax=45; title.fontSizeMin=14;
        title.enableWordWrapping=false;
        var text=page.Find("descripcion").GetComponent<TextMeshProUGUI>();
        text.rectTransform.anchoredPosition=new Vector2(0,-42);
        text.rectTransform.sizeDelta=new Vector2(850,136);
        text.enableAutoSizing=true;
        text.enableWordWrapping=true;
        text.fontSize=text.fontSizeMax=33; text.fontSizeMin=14;
        text.alignment=TextAlignmentOptions.Midline;
        Bind(title,first?"Welcome":"BasicInfo",first?"¡Bienvenido a CardFarm!":"Vende tu cosecha");
        Bind(text,first?"TutorialIntro":"TutorialLossWarning",first?"Haz doble clic en el sobre. Arrastra una semilla a la tierra y pulsa ×1 para cultivar. El marco verde indica qué cartas puedes combinar.":"Arrastra la cosecha al mercado. Si al final del día no puedes pagar los impuestos, pierdes la partida. Pulsa ×0 para organizarte sin gastar tiempo.");
        var next=page.Find("BotonContinuar") as RectTransform;
        next.anchoredPosition=new Vector2(0,-178);
        next.sizeDelta=new Vector2(180,79);
        var gold=new Color32(255,211,119,255);
        var cream=new Color32(255,238,201,255);
        var dark=new Color32(66,36,51,255);
        var y=80f;
        Tile(page,"Ingredient",-218,y,126,108,Icon(first?"Semilla Maiz":"Maiz"),Color.white);
        Tile(page,"Station",0,y,126,108,first?Icon("FarmLand"):Resources.Load<Texture2D>("ArteGranja/Sol"),Color.white);
        if(!first)
        {
            var market=Resources.Load<Texture2D>("ArteGranja/Mercado");
            if(market)
            {
                var image=page.Find("Station").GetComponent<RawImage>();
                image.texture=market;
                image.rectTransform.sizeDelta=new Vector2(80,111);
            }
        }
        emphasis[index]=Tile(page,"Result",218,y,first?126:88,first?108:88,
            first?Icon("Maiz"):Resources.Load<Texture2D>("ArteGranja/Sol"),Color.white);
        foreach(int x in new[]{-109,109})
        {
            Stroke(page,new Vector2(x-18,y),new Vector2(x+18,y),6,gold);
            if(first && x<0)Stroke(page,new Vector2(x,y-18),new Vector2(x,y+18),6,gold);
            else foreach(int sign in new[]{-1,1})
                Stroke(page,new Vector2(x+2,y+sign*15),new Vector2(x+18,y),6,gold);
        }
        for(int i=0;i<2;i++)
        {
            Tile(page,"Step",i*32-16,-232,21,21,Texture2D.whiteTexture,dark).localRotation=Quaternion.Euler(0,0,45);
            Tile(page,"Page",i*32-16,-232,15,15,Texture2D.whiteTexture,i==index?gold:new Color32(151,95,80,255)).localRotation=Quaternion.Euler(0,0,45);
        }
        foreach(int sign in new[]{-1,1})
        {
            Stroke(page,new Vector2(sign*338,y),new Vector2(sign*401,y),2,new Color32(170,103,84,255));
            Tile(page,"Spark",sign*324,y,10,10,null,cream).localRotation=Quaternion.Euler(0,0,45);
        }
    }

    static void Bind(TextMeshProUGUI label,string key,string fallback)
    {
        if(!label.TryGetComponent(out LocalizedTextLabel localizer))
            localizer=label.gameObject.AddComponent<LocalizedTextLabel>();
        localizer.Configure("UI String Table",key,fallback,label);
    }

    void LateUpdate()
    {
        int now=Page;
        if(now!=visible)
        {
            visible=now;
            shade.gameObject.SetActive(now>=0);
            start=Time.unscaledTime;
        }
        if(now<0)return;
        float age=Time.unscaledTime-start;
        pages[now].localScale=Vector3.one*Mathf.SmoothStep(.93f,1,age/.18f);
        emphasis[now].anchoredPosition=new Vector2(218,80+Mathf.Sin(age*3.6f)*4);
    }
    void OnDestroy(){if(current==this)current=null;}
}

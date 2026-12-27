using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
public partial class Maple
{
    // 用固定时间步驱动同一套关节和落点逻辑。独立布景不录入用户桌面。
    System.Collections.IEnumerator Showcase()
    {
        posing=true;
        string folder=Path.Combine(Application.temporaryCachePath,"DeskMeowDemo");
        Directory.CreateDirectory(folder);
        Debug.Log("Movie path "+folder);
        lens.enabled=false;
        h=600;w=450;
        float pixels=560*Scale;
        lens.orthographicSize=360/pixels;
        lens.transform.position=new Vector3(0,0,4);
        lens.targetTexture=new RenderTexture(1120,720,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
        panel.transform.position=new Vector3(0,0,-2);
        panel.transform.rotation=Rot(0,180);
        panel.transform.localScale=new Vector3(1120/pixels,720/pixels,1);
        var paper=new Material(Resources.Load<Shader>("Studio"));
        panel.GetComponent<Renderer>().material=paper;
        x=891;y=666;
        var capture=new Texture2D(1120,720,TextureFormat.RGB24,false);
        for(int i=0;i<1512;i++)
        {
            clock=i/60f;
            float t=clock-6.7f;
            float slide=123*Ease((t-5.6f)/1.7f),force=0;
            paper.SetFloat("_Slide",slide);
            if(i==26)earAt=greetAt=clock;
            if(i==122)WalkTo(249);
            if(i==421)stretchAt=clock;
            if(i==1080)comboAt=clock;
            if(i==1286)turnAt=clock;
            dragging=i>=579&&i<667;
            held=i>=865&&i<950;
            if(dragging)
            {
                float f=Ease((i-579)/88f);
                x=249+64*f+258*Sin(PI*f);y=666-88*f-44*Sin(PI*f);force=Sin(2*PI*f);
            }
            if(i==667||i==994||i==1182)Go(System.IntPtr.Zero,i==667?313:868,i==667?379:i==994?446:666);
            if(flying)force=Fly(i<1182,0);
            if(i>=738&&i<=841){force=(313+slide-x)*.13f;x=313+slide;}
            Gait(1/60f);
            Motion(1/60f,.9f*Sin(t*1.61f),.48f*Cos(t*2.2f),force);
            root.position+=new Vector3((560-x)/pixels,(360-y+Floor(seat)-h*.5f)/pixels-.875f,0);
            yield return null;
            lens.Render();RenderTexture.active=lens.targetTexture;
            capture.ReadPixels(new Rect(0,0,1120,720),0,0);
            RenderTexture.active=null;
            File.WriteAllBytes(Path.Combine(folder,i.ToString("D4")+".png"),capture.EncodeToPNG());
        }
        Application.Quit();
    }
}

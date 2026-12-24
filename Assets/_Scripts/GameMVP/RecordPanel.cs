using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameMVP
{
    // One static UI mesh per stand, including the frame, studs and rank badges.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RecordPanel : MaskableGraphic
    {
        public const int Count = 8;
        public static float Row(int index) => 262 - index * 75;
        private static readonly uint[] Top = { 0xffe780, 0xf6fcff, 0xffbf83, 0x28ebff };
        private static readonly uint[] Bottom = { 0xf8a912, 0x9caec6, 0xc76827, 0x1183f4 };
        private int _filled;
        public void SetCount(int count)
        {
            if (_filled == count) return;
            _filled = count;
            SetVerticesDirty();
        }

        private static Color32 Tint(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        private static void Box(VertexHelper v,float x,float y,float width,float height,uint upper,uint lower=0,float z=0)
        {
            var a=Tint(upper);
            var b=lower==0?a:Tint(lower);
            int i=v.currentVertCount;
            v.AddVert(new Vector3(x-width/2,y-height/2,z),b,Vector2.zero);
            v.AddVert(new Vector3(x-width/2,y+height/2,z),a,Vector2.zero);
            v.AddVert(new Vector3(x+width/2,y+height/2,z),a,Vector2.zero);
            v.AddVert(new Vector3(x+width/2,y-height/2,z),b,Vector2.zero);
            v.AddTriangle(i,i+1,i+2);
            v.AddTriangle(i,i+2,i+3);
        }

        private static void Disc(VertexHelper v,float x,float y,float r,uint color)
        {
            int n=v.currentVertCount;
            for(int i=0;i<16;i++)
            {
                float t=i*Mathf.PI/8;
                v.AddVert(new Vector3(x+Mathf.Cos(t)*r,y+Mathf.Sin(t)*r),Tint(color),Vector2.zero);
                if(i>1) v.AddTriangle(n,n+i-1,n+i);
            }
        }

        private static void Block(VertexHelper v,float x,float y,int cols,int rows,bool corner)
        {
            float w=cols*34,h=rows*34;
            Box(v,x,y,w,h,0x231e40);
            Box(v,x,y,w-6,h-6,corner?0x9b96ddu:0xaf8db1u,corner?0x484572u:0x624669u);
            Box(v,x,y+h/2-6,w-8,5,0xd1b7df);
            for(int i=0;i<cols;i++)
            for(int j=0;j<rows;j++)
            {
                float u=x+(i-(cols-1)*.5f)*34, t=y+(j-(rows-1)*.5f)*34;
                Box(v,u,t-2,17,18,0x423551);
                Box(v,u,t+1,17,16,corner?0xc0bdf4u:0xceaac8u,corner?0x7471aau:0x936b91u);
            }
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Box(v,0,0,838,958,0x291e46);
            Box(v,0,0,708,812,0xeaf4ff);
            Box(v,0,352,700,98,0x36104d);
            Box(v,0,352,690,88,0xe136ff,0x8121cf);
            Box(v,0,391,676,5,0xff99ff);
            Box(v,0,-353,700,97,0x101b43);
            Box(v,0,-350,682,74,0x244385,0x1b2b61);
            Block(v,0,445,20,2,false);
            Block(v,0,-445,20,2,false);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Block(v,sign*387,0,2,22,false);
                Block(v,sign*387,427,3,3,true);
                Block(v,sign*387,-427,3,3,true);
            }
            for(int i=0;i<Count;i++)
            {
                float y=Row(i);
                int k=Mathf.Min(i,3);
                Box(v,0,y,686,71,0x282245);
                Box(v,0,y,678,64,Top[k],Bottom[k]);
                Box(v,0,y+29,670,3,0xffffff);
                Box(v,-250,y,3,50,Bottom[k]);
                Disc(v,-203,y,29,0x17224a);
                Disc(v,-203,y,25,Bottom[k]);
                if(i>=_filled) continue;
                // Decorative block faces, independent of account photographs.
                uint hair=i%3==0 ? 0x54294bu : i%3==1 ? 0x233359u : 0xbd402bu;
                Box(v,-203,y,33,33,0xffd26b);
                Box(v,-203,y+14,36,11,hair);
                Box(v,-214,y+7,9,10,hair);
                Box(v,-210,y,4,7,0x231833);
                Box(v,-196,y,4,7,0x231833);
                Box(v,-203,y-9,11,3,0x231833);
            }
        }
    }
}

using System;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameMVP
{
    public sealed class RecordDisplay : MonoBehaviour
    {
        [Serializable] public class Entry { public int rank, score; public string player; }
        [Serializable] public class Scores { public Entry[] cups, time; }
        private Scores _scores = new();
        private Board _cups, _time;
        private LanguageType _language;
        private int _total, _best;
        private Camera _camera;


        private readonly System.Collections.Generic.List<Material> _finishes = new();
        private TMP_Text _flag;
        private TMP_Text[] _kitLabels;

        private void Finish(Transform model, int slot, uint tint, bool checks = false)
        {
            var renderer = model.GetComponent<Renderer>();
            var materials = renderer.sharedMaterials;
            var surface = new Material(Resources.Load<Shader>("CourseTrim"));
            surface.SetColor("_Tint",new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255));
            surface.SetFloat("_Checks", checks ? 1 : 0);
            materials[slot] = surface;
            renderer.sharedMaterials = materials;
            _finishes.Add(surface);
        }

        private void OnDestroy()
        {
            foreach (var material in _finishes) Destroy(material);
        }

        private Board Attach(Transform model, int side, uint accent)
        {
            Finish(model,0,0x443290);
            Finish(model,1,accent);
            Finish(model,2,accent);
            Finish(model,3,0x22194d);
            return new Board(transform, model, side, accent);
        }

        private void BuildFlag(Transform gate)
        {
            Finish(gate,2,0xff8420);
            Finish(gate,3,0xffcd28);
            Finish(gate,4,0x6034ce,true);
            var banner = new GameObject("Start lettering",typeof(Canvas));
            banner.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)banner.transform;
            rect.SetParent(transform,false);
            rect.position = gate.position + Vector3.up*26.34f - gate.forward*.58f;
            rect.rotation = gate.rotation;
            rect.localScale = Vector3.one*.02f;
            rect.sizeDelta = new Vector2(940,320);
            _flag = banner.AddComponent<TextMeshProUGUI>();
            _flag.fontStyle = FontStyles.Bold;
            _flag.fontSize = 212;
            _flag.alignment = TextAlignmentOptions.Center;
            _flag.textWrappingMode = TextWrappingModes.NoWrap;
            _flag.enableAutoSizing = true;
            _flag.fontSizeMin = 100;
            _flag.fontSizeMax = 212;
            _flag.raycastTarget = false;
        }

        public void Build()
        {
            _cups = Attach(GameObject.Find("LiderBoardTable").transform, -1, 0xffbd29);
            _time = Attach(GameObject.Find("LiderBoardTable (1)").transform, 1, 0x28ebff);
            var gate = GameObject.Find("StartFlag").transform;
            BuildFlag(gate);
            _kitLabels = GameControllers.GameShop.Views.PremiumFittingRoom.BuildRoadside(gate, transform);
        }

        private void LateUpdate()
        {
            if (!_camera) _camera = Camera.main;
            if (!_camera) return;
            var eye = _camera.transform.position;
            _cups.Face(eye);
            _time.Face(eye);
        }

        [UnityEngine.Scripting.Preserve]
        public void SetRecords(string json)
        {
            _scores = JsonUtility.FromJson<Scores>(json) ?? new Scores();
            Refresh(_language, _total, _best);
        }

        public void Refresh(LanguageType language, int total, int best)
        {
            _language = language;
            for (int i = 0; i < _kitLabels.Length; i++)
                _kitLabels[i].text = GameControllers.GameShop.Views.ShopTabs.KitName(i, (int)language);
            _total = total;
            _best = best;
            string T(string ru, string en, string tr) => language == LanguageType.Russian ? ru :
                language == LanguageType.Turkish ? tr : en;
            _flag.text = T("СТАРТ", "START", "BAŞLA");
            string personal = T("Ваш результат", "Your score", "Skorun");
            string guest = T("Игрок", "Player", "Oyuncu");
            _cups.Show(T("КУБКИ", "TROPHIES", "KUPALAR"), personal, guest, total, _scores.cups, false, T("Кубок за каждый финиш", "A trophy for each finish", "Her bitişte bir kupa"));
            _time.Show(T("ЛУЧШЕЕ ВРЕМЯ", "BEST TIME", "EN İYİ SÜRE"), personal, guest, best, _scores.time, true, T("От первого флага до финиша", "From first flag to finish", "İlk bayraktan bitişe"));
        }

        private sealed class Board
        {
            private readonly Transform _face;
            private readonly Vector3 _normal, _center;
            private readonly RecordPanel _panel;
            private readonly TMP_Text _title, _shadow, _personal, _score, _tip;
            private readonly TMP_Text[] _names = new TMP_Text[RecordPanel.Count], _values = new TMP_Text[RecordPanel.Count];
            private bool _back;
            private const uint Ink=0x102046, White=0xffffff;

            public Board(Transform parent,Transform model,int side,uint accent)
            {
                var root = new GameObject(side<0 ? "Trophies" : "Best time", typeof(Canvas));
                _face=root.transform;
                _normal=-model.forward;
                _center=model.position+model.up*7.52f;
                _face.SetParent(parent,false);
                _face.position=_center-_normal*.74f;
                _face.rotation=Quaternion.LookRotation(_normal);
                _face.localScale=Vector3.one*.0149f;
                root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                ((RectTransform)_face).sizeDelta=new Vector2(880,960);
                _panel=Element("Block frame",0,0,880,960).gameObject.AddComponent<RecordPanel>();
                _panel.raycastTarget=false;

                _shadow=Text(0,346,655,87,68,Ink);
                _title=Text(0,352,655,87,68,White);
                for(int i=0;i<RecordPanel.Count;i++)
                {
                    float y=RecordPanel.Row(i);
                    Text(-295,y,84,66,42,Ink).text="#"+(i+1);
                    _names[i]=Text(-28,y,273,66,38,Ink,TextAlignmentOptions.MidlineLeft);
                    _values[i]=Text(219,y,215,66,45,Ink,TextAlignmentOptions.MidlineRight);
                }
                _personal=Text(-116,-333,410,52,39,White,TextAlignmentOptions.MidlineLeft);
                _score=Text(202,-350,254,79,49,accent,TextAlignmentOptions.MidlineRight);
                _tip=Text(-116,-374,410,36,28,0xacebff,TextAlignmentOptions.MidlineLeft);
            }

            // Turn the printed face over at the edge so the text never reads backwards.
            public void Face(Vector3 eye)
            {
                float distance=Vector3.Dot(_normal,_center-eye);
                if (Mathf.Abs(distance)<.05f || (distance<0)==_back) return;
                _back=distance<0;
                _face.position=_center+_normal*(_back?.74f:-.74f);
                _face.rotation=Quaternion.LookRotation(_back ? -_normal : _normal);
            }

            private RectTransform Element(string name,float x,float y,float w,float h)
            {
                var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                rect.SetParent(_face,false);
                rect.anchoredPosition=new Vector2(x,y);
                rect.sizeDelta=new Vector2(w,h);
                return rect;
            }

            private TMP_Text Text(float x,float y,float w,float h,float size,uint color,
                TextAlignmentOptions alignment=TextAlignmentOptions.Center)
            {
                var label=Element("Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
                label.raycastTarget=false;
                label.richText=false;
                label.fontStyle=FontStyles.Bold;
                label.color=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
                label.alignment=alignment;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.overflowMode=TextOverflowModes.Ellipsis;
                label.enableAutoSizing=true;
                label.fontSizeMin=Mathf.Min(25,size);
                label.fontSizeMax=size;
                return label;
            }

            public void Show(string title,string personal,string guest,int value,Entry[] rows,bool timed,string tip)
            {
                string Format(int n) => timed ? LevelTimeText.PersonalBest(Math.Max(0,n)/10) : n.ToString();
                _tip.text=tip;
                _title.text=title;
                _shadow.text=title;
                _personal.text=personal;
                _score.text=Format(value);
                _panel.SetCount(rows?.Length ?? 0);
                for(int i=0;i<RecordPanel.Count;i++)
                {
                    var row=rows!=null && i<rows.Length ? rows[i] : null;
                    _names[i].text=row==null ? "—" : string.IsNullOrWhiteSpace(row.player) ? guest : row.player;
                    _values[i].text=row==null ? "—" : Format(row.score);
                }
            }
        }
    }
}
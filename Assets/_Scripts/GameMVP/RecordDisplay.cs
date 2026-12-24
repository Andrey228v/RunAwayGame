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
        private float _nextCheck;

        public void Build()
        {
            _cups = new Board(transform, -1, 0xffbd29);
            _time = new Board(transform, 1, 0x28ebff);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + .3f;
            if (!_camera) _camera = Camera.main;
            if (!_camera) return;
            bool near = _camera.transform.position.sqrMagnitude < 150 * 150;
            _cups.Visible(near, _camera.transform.position);
            _time.Visible(near, _camera.transform.position);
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
            _total = total;
            _best = best;
            string T(string ru, string en, string tr) => language == LanguageType.Russian ? ru :
                language == LanguageType.Turkish ? tr : en;
            string personal = T("Ваш результат", "Your score", "Skorun");
            string guest = T("Игрок", "Player", "Oyuncu");
            _cups.Show(T("КУБКИ", "TROPHIES", "KUPALAR"), personal, guest, total, _scores.cups, false, T("Кубок за каждый финиш", "A trophy for each finish", "Her bitişte bir kupa"));
            _time.Show(T("ЛУЧШЕЕ ВРЕМЯ", "BEST TIME", "EN İYİ SÜRE"), personal, guest, best, _scores.time, true, T("От первого флага до финиша", "From first flag to finish", "İlk bayraktan bitişe"));
        }

        private sealed class Board
        {
            private readonly GameObject _root;
            private readonly TMP_Text _title, _personal, _score;
            private readonly TMP_Text[] _names = new TMP_Text[3], _values = new TMP_Text[3];
            private readonly Transform _face;
            private readonly GameObject _rankings, _intro;
            private readonly TMP_Text _tip;
            private Transform _section;
            private const uint Ink = 0x102043, White = 0xffffff;

            public Board(Transform parent, int side, uint accent)
            {
                _root = new GameObject(side < 0 ? "Trophies" : "Best time", typeof(Canvas));
                _face = _root.transform;
                _face.SetParent(parent, false);
                _face.position = new Vector3(3, 10.4f, side * 24);
                _face.rotation = Quaternion.LookRotation(new Vector3(-1, 0, side * .56f));
                _face.localScale = Vector3.one * .029f;
                _root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)_face).sizeDelta = new Vector2(840,720);

                Rect("Foot", 0,-342,810,34, Ink);
                Rect("Base", 0,-318,748,32, accent);
                Rect("Cabinet", 0,0,810,620, Ink);
                Rect("Trim", 0,0,786,596, accent);
                Rect("Panel", 0,0,766,576, 0x142956);
                Rect("Header", 0,224,766,128, 0x1e4079);
                Rect("Stripe", 0,165,766,10, accent);
                Rect("Crest", 0,295,75,75, Ink,45);
                Rect("Gem", 0,295,53,53, accent,45);
                Rect("Spark", -6,304,16,16, White,45);
                _section = _face;
                _intro = Element("First run",0,0,740,330).gameObject;
                _section = _intro.transform;
                _tip = Text(0,-110,710,70,53,White);
                if (side < 0)
                {
                    Rect("Handles",0,68,227,89,accent);
                    Rect("Inset",0,76,191,65,0x142956);
                    Rect("Cup",0,61,142,120,accent);
                    Rect("Stem",0,-9,34,60,accent);
                    Rect("Foot",0,-41,120,22,accent);
                    Rect("Rim",0,118,166,19,White);
                    Rect("Gem",0,62,43,43,White,45);
                }
                else
                {
                    Rect("Button",0,136,68,21,White);
                    Rect("Crown",0,118,30,26,accent);
                    for(int i=0;i<2;i++) Rect("Dial",0,32,158,158,accent,i*45f);
                    for(int i=0;i<2;i++) Rect("Face",0,32,124,124,0x142956,i*45f);
                    Rect("Hand",0,58,14,61,White);
                    Rect("Hand",20,19,16,56,White,56);
                    Rect("Center",0,32,24,24,accent,45);
                }
                _section = _face;
                _rankings = Element("Top three",0,0,740,330).gameObject;
                _section = _rankings.transform;
                uint[] medals = {0xffcc37,0xc3ebff,0xff905d};
                for(int i=0;i<3;i++)
                {
                    float y=99-i*111;
                    Rect("Row",0,y,724,96, i==0 ? 0x345998u : 0x24447du);
                    Rect("Medal",-302,y,62,62,medals[i],45);
                }
                _section = _face;
                Rect("Personal",0,-225,724,87,accent);
                _title=Text(0,218,718,88,74,accent);
                _section = _rankings.transform;
                for(int i=0;i<3;i++)
                {
                    float y=99-i*111;
                    Text(-302,y,61,65,48,Ink).text=(i+1).ToString();
                    _names[i]=Text(-65,y,355,76,51,White,TextAlignmentOptions.MidlineLeft);
                    _values[i]=Text(235,y,228,76,50,medals[i],TextAlignmentOptions.MidlineRight);
                }
                _section = _face;
                _personal=Text(-116,-225,427,74,49,Ink,TextAlignmentOptions.MidlineLeft);
                _score=Text(214,-225,242,74,51,Ink,TextAlignmentOptions.MidlineRight);
            }

            public void Visible(bool value, Vector3 camera)
            {
                value &= Vector3.Dot(_face.forward, _face.position-camera) > 3;
                if (_root.activeSelf != value) _root.SetActive(value);
            }

            private RectTransform Element(string name,float x,float y,float w,float h)
            {
                var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                rect.SetParent(_section ? _section : _face,false);
                rect.anchoredPosition=new Vector2(x,y);
                rect.sizeDelta=new Vector2(w,h);
                return rect;
            }

            private static Color32 Tint(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

            private void Rect(string name,float x,float y,float w,float h,uint color,float rotation=0)
            {
                var rect=Element(name,x,y,w,h);
                rect.localRotation=Quaternion.Euler(0,0,rotation);
                var image=rect.gameObject.AddComponent<Image>();
                image.raycastTarget=false;
                image.color=Tint(color);
            }

            private TMP_Text Text(float x,float y,float w,float h,float size,uint color,
                TextAlignmentOptions alignment=TextAlignmentOptions.Center)
            {
                var label=Element("Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
                label.raycastTarget=false;
                label.richText=false;
                label.fontStyle=FontStyles.Bold;
                label.color=Tint(color);
                label.alignment=alignment;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.overflowMode=TextOverflowModes.Ellipsis;
                label.enableAutoSizing=true;
                label.fontSizeMin=34;
                label.fontSizeMax=size;
                return label;
            }

            public void Show(string title,string personal,string guest,int value,Entry[] rows,bool timed,string tip)
            {
                string Format(int n) => timed ? LevelTimeText.PersonalBest(Math.Max(0,n)/10) : n.ToString();
                _tip.text=tip;
                bool populated = rows != null && rows.Length > 0;
                _intro.SetActive(!populated);
                _rankings.SetActive(populated);
                _title.text=title;
                _personal.text=personal;
                _score.text=Format(value);
                for(int i=0;i<3;i++)
                {
                    var row=rows!=null && i<rows.Length ? rows[i] : null;
                    _names[i].text=row==null ? "—" : string.IsNullOrWhiteSpace(row.player) ? guest : row.player;
                    _values[i].text=row==null ? "—" : Format(row.score);
                }
            }
        }
    }
}

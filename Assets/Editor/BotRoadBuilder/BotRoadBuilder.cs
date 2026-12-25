using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using static RunAway.EditorTools.BotRoadPlan;

namespace RunAway.EditorTools
{
    public sealed class BotRoadBuilder : EditorWindow
    {
        [SerializeField] private Transform road, links;
        [SerializeField] private NavMeshSurface surface;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private List<Transform> platforms = new();
        [SerializeField] private bool nearest = true, suggest = true, show = true;
        [SerializeField] private float width = 1.4f;
        private BotRoadPlan preview;
        private VisualElement list, report;
        private Button apply;
        private Label status;
        private int selected = -1;

        [MenuItem("Tools/RunAway/Bot Road Builder")]
        public static void Open()
        {
            var w = GetWindow<BotRoadBuilder>("Bot Road Builder");
            w.minSize = new Vector2(450, 610);
            w.Show();
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += Draw;
            Undo.undoRedoPerformed += Invalidate;
            EditorApplication.playModeStateChanged += PlayChanged;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= Draw;
            Undo.undoRedoPerformed -= Invalidate;
            EditorApplication.playModeStateChanged -= PlayChanged;
            SceneView.RepaintAll();
        }

        private void PlayChanged(PlayModeStateChange state) => Invalidate();

        private void FindScene()
        {
            var scene = SceneManager.GetActiveScene();
            var objects = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            road = objects.FirstOrDefault(t => t.name == "BotsRoad");
            links = objects.FirstOrDefault(t => t.name == "RoadLinks" || t.name == "RoadsLink");
            surface = objects.Select(t => t.GetComponent<NavMeshSurface>()).FirstOrDefault(s => s && s.isActiveAndEnabled);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Units/Bot.prefab");
            if (prefab) agent = prefab.GetComponent<NavMeshAgent>();
            platforms.Clear();
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            parent.Add(row);
            return row;
        }

        private static Button Btn(VisualElement parent, string text, Action action)
        {
            var button = new Button(action) { text = text };
            button.style.flexGrow = 1;
            button.style.height = 26;
            parent.Add(button);
            return button;
        }

        private static Label Heading(VisualElement parent, string text)
        {
            var label = new Label(text);
            label.style.marginTop = 10;
            label.style.marginBottom = 5;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            parent.Add(label);
            return label;
        }

        private void Field<T>(VisualElement parent, string label, T value, Action<T> assign) where T:UnityEngine.Object
        {
            var field = new ObjectField(label) { objectType = typeof(T), value = value };
            field.RegisterValueChangedCallback(e => { assign(e.newValue as T); Invalidate(); });
            parent.Add(field);
        }

        public void CreateGUI()
        {
            if (!road && !links && !surface) FindScene();
            rootVisualElement.Clear();
            var panel = new ScrollView();
            panel.contentContainer.style.paddingLeft = panel.contentContainer.style.paddingRight = 10;
            rootVisualElement.Add(panel);
            panel.style.flexGrow = 1;
            var header = Row(panel);
            var title = Heading(header, "BOT ROAD BUILDER");
            title.style.fontSize = 15;
            title.style.flexGrow = 1;
            Btn(header, "Найти в сцене", () => { FindScene(); CreateGUI(); });
            Field<Transform>(panel, "Точки", road, t => road = t);
            Field<Transform>(panel, "Связи", links, t => links = t);
            Field<NavMeshSurface>(panel, "Поверхность", surface, t => surface = t);
            Field<NavMeshAgent>(panel, "Бот", agent, t => agent = t);
            Heading(panel, "01    Платформы");
            panel.Add(new HelpBox("Выдели платформы или их родителя в Hierarchy. Новые точки добавятся в конец BotsRoad. Для проверки текущего маршрута оставь список пустым.", HelpBoxMessageType.Info));
            var buttons = Row(panel);
            Btn(buttons, "+ Выделенные", () => Add(Selection.transforms));
            Btn(buttons, "+ Дочерние", () => Add(Selection.transforms.SelectMany(t => t.Cast<Transform>())));
            Btn(buttons, "Очистить", () => { platforms.Clear(); RefreshList(); });
            var order = new Toggle("По близости") { value = nearest,
                tooltip = "От последней точки BotsRoad или первой платформы. Сними флажок для ручного порядка." };
            order.RegisterValueChangedCallback(e => { nearest = e.newValue; Invalidate(); });
            panel.Add(order);
            list = new ScrollView();
            list.style.maxHeight = 145;
            panel.Add(list);
            Heading(panel, "02    Переходы");
            var toggle = new Toggle("Добавить недостающие связи") { value = suggest };
            toggle.RegisterValueChangedCallback(e => { suggest = e.newValue; Invalidate(); });
            toggle.labelElement.style.minWidth = 210;
            panel.Add(toggle);
            var slider = new Slider("Ширина новых связей", 0.1f, 6f) { value = width, showInputField = true };
            slider.RegisterValueChangedCallback(e => { width = e.newValue; Invalidate(); });
            panel.Add(slider);
            var draw = new Toggle("Показать в Scene") { value = show };
            draw.RegisterValueChangedCallback(e => { show = e.newValue; SceneView.RepaintAll(); });
            panel.Add(draw);
            var legend = Row(panel);
            foreach (var item in new[]{("Бег",Walk),("Прыжок",BotRoadPlan.Single),("Двойной",BotRoadPlan.Double),("Новая связь",Proposed),("Ошибка",Problem)})
            {
                var tag = new Label(item.Item1);
                tag.style.color = item.Item2;
                tag.style.flexGrow = 1;
                tag.style.backgroundColor = new Color(.12f,.14f,.17f);
                tag.style.unityTextAlign = TextAnchor.MiddleCenter;
                tag.style.height = 23;
                legend.Add(tag);
            }
            Heading(panel, "03    Проверка маршрута");
            var actions = Row(panel);
            Btn(actions, "Предпросмотр и проверка", Check);
            apply = Btn(actions, "Применить", ApplyChanges);
            apply.style.backgroundColor = new Color(.13f,.39f,.53f);
            status = Heading(panel,"");
            status.style.whiteSpace = WhiteSpace.Normal;
            report = new VisualElement();
            panel.Add(report);
            RefreshList();
            if (road && !EditorApplication.isPlayingOrWillChangePlaymode) Check();
        }

        private void Add(IEnumerable<Transform> selectedObjects)
        {
            foreach (var t in selectedObjects.OrderBy(t => t.GetSiblingIndex()))
                if (t && !platforms.Contains(t)) platforms.Add(t);
            RefreshList();
        }

        private void RefreshList()
        {
            list.Clear();
            for (int i=0;i<platforms.Count;i++)
            {
                int slot = i;
                var t = platforms[i];
                var row = Row(list);
                var name = Btn(row, t ? t.name : "Удалена", () => { if (t) EditorGUIUtility.PingObject(t); });
                name.style.flexBasis = 180;
                void Shift(int dest)
                {
                    (platforms[slot],platforms[dest]) = (platforms[dest],platforms[slot]);
                    nearest = false;
                    CreateGUI();
                }
                Btn(row, "↑", () => Shift(slot-1)).SetEnabled(slot > 0);
                Btn(row, "↓", () => Shift(slot+1)).SetEnabled(slot+1 < platforms.Count);
                Btn(row, "×", () => { platforms.RemoveAt(slot); RefreshList(); });
            }
            Invalidate();
        }

        private void Invalidate()
        {
            preview = null;
            selected = -1;
            if (status != null) status.text = "Обнови предпросмотр после изменений.";
            apply?.SetEnabled(false);
            report?.Clear();
            SceneView.RepaintAll();
        }

        private BotRoadPlan Read()
        {
            var result = new BotRoadPlan(road,links,surface,agent);
            result.Analyze(platforms,nearest,suggest,width);
            return result;
        }

        private void FocusPoint(Vector3 position)
        {
            var view = SceneView.lastActiveSceneView;
            if (view) view.Frame(new Bounds(position, Vector3.one * 22f),false);
        }

        private void Check()
        {
            Invalidate();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { status.text = "Выйди из Play Mode."; return; }
            try
            {
                preview = Read();
                var p = preview;
                status.text = $"Точки  {p.Nodes.Count}    •    Пути  {p.Complete}/{Mathf.Max(0,p.Nodes.Count-1)}    •    Ошибки  {p.Errors}";
                report.Add(new Label($"Добавится точек: {p.NewCount}     Связей: {p.Bridges.Count}     Дуг: {p.Segments.Count(s=>s.Jump)}"));
                apply.SetEnabled(p.Errors == 0 && p.Bridges.Count + p.NewCount > 0);
                foreach (var issue in p.Issues)
                {
                    var btn = Btn(report, (issue.Error ? "×  " : "!  ") + issue.Text, () => FocusPoint(issue.Position));
                    btn.style.color = issue.Error ? new Color(1f,0.65f,0.61f) : Proposed;
                    btn.style.backgroundColor = new Color(.15f,.16f,.19f);
                    btn.style.whiteSpace = WhiteSpace.Normal;
                    btn.style.minHeight = 26;
                    btn.style.height = StyleKeyword.Auto;
                }
                var details = new Foldout {text = "Порядок точек • нажми для перехода", value = false};
                report.Add(details);
                for (int i=0;i<p.Nodes.Count;i++)
                {
                    int slot = i;
                    var node = p.Nodes[i];
                    Btn(details, $"{i+1:00}   {(node.New ? "+ " : "")}{node.Name}", () => {selected=slot; FocusPoint(node.Position);});
                }
            }
            catch (Exception ex) { status.text = ex.Message; }
        }

        private void ApplyChanges()
        {
            try
            {
                var current = Read();
                if (!current.SamePreview(preview) || current.Errors > 0)
                {
                    Check();
                    ShowNotification(new GUIContent("Маршрут изменился. Проверь ещё раз."));
                    return;
                }
                current.Apply();
                platforms.Clear();
                RefreshList();
                Check();
                ShowNotification(new GUIContent("Готово • Ctrl+Z для отмены"));
            }
            catch (Exception ex) { Invalidate(); status.text = ex.Message; }
        }

        private void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || preview == null || !show || !road || EditorApplication.isPlayingOrWillChangePlaymode) return;
            using (new Handles.DrawingScope())
            {
                var numbers = new GUIStyle(EditorStyles.whiteBoldLabel) { alignment = TextAnchor.MiddleCenter };
                foreach (var s in preview.Segments)
                {
                    Handles.color = new Color(.025f,.055f,.12f,.97f);
                    Handles.DrawAAPolyLine(8f,s.Line);
                    Handles.color = s.Color;
                    Handles.DrawAAPolyLine(4f,s.Line);
                    int mid = s.Line.Length / 2;
                    var tangent = s.Line[mid] - s.Line[mid-1];
                    if (tangent.sqrMagnitude > 0.00001f)
                    {
                        var center = (s.Line[mid] + s.Line[mid-1]) * 0.5f;
                        float arrow = Mathf.Clamp(HandleUtility.GetHandleSize(center)*0.14f,0.2f,1.3f);
                        Handles.ConeHandleCap(0,center,Quaternion.LookRotation(tangent),arrow,EventType.Repaint);
                    }
                }
                for (int i=0;i<preview.Nodes.Count;i++)
                {
                    var node = preview.Nodes[i];
                    var p = node.Position;
                    Handles.color = i == selected ? Color.white : node.New ? Proposed : Walk;
                    float size = Mathf.Clamp(HandleUtility.GetHandleSize(p)*0.11f,0.2f,1.5f);
                    Handles.SphereHandleCap(0,p,Quaternion.identity,size,EventType.Repaint);
                    if (size < 1.5f || i==selected || node.New)
                    {
                        var screen = HandleUtility.WorldToGUIPointWithDepth(p+Vector3.up*size);
                        if (screen.z <= 0) continue;
                        Handles.BeginGUI();
                        var box = new Rect(screen.x-14,screen.y-10,28,20);
                        EditorGUI.DrawRect(box,new Color(.035f,.055f,.12f,.9f));
                        GUI.Label(box,(i+1).ToString(),numbers);
                        Handles.EndGUI();
                    }
                }
                foreach (var issue in preview.Issues)
                {
                    Handles.color = issue.Error ? Problem : Proposed;
                    Handles.DrawWireDisc(issue.Position,Vector3.up,1.5f);
                }
            }
        }
    }
}

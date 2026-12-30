using System;
using System.Collections.Generic;
using System.Linq;
using ArcCreate.Gameplay;
using ArcCreate.Gameplay.Chart;
using ArcCreate.Gameplay.Data;
using ArcCreate.Gameplay.Scenecontrol;
using ArcCreate.Utility.Extension;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArcCreate.Compose.Grid
{
    public class VerticalGrid : MonoBehaviour
    {
        public static readonly Rect DefaultArea = new Rect(-0.5f, -0.2f, 2, 1);
        public const float DefaultSnapTolerance = 1f;
        public const float DefaultIncrementX = 0.125f;
        public const float DefaultIncrementY = 0.25f;

        [SerializeField] private Color defaultLineColor;
        [SerializeField] private Color defaultPanelColor;
        [SerializeField] private MeshFilter verticalPanel;
        [SerializeField] private MeshRenderer verticalPanelRenderer;
        [SerializeField] private Transform gridParent;
        [SerializeField] private GameObject linePrefab;
        [SerializeField] private GameObject referenceLinePrefab;
        [SerializeField] private GameObject areaPrefab;
        private Pool<LineRenderer> linePool;
        private Pool<LineRenderer> gridReferenceLinePool;

        private List<Line> lines;
        private List<Line> decorativeLines;
        private Dictionary<int, List<Line>> gridReferenceLines { get; set; }
        private List<Vector2> cachedIntersections;
        private readonly List<MeshFilter> areaMeshes = new List<MeshFilter>();
        private float snapTolerance;
        private bool scaleGridToSkyInput;
        private float verticalScale = 1;
        private Rect area;
        
        /*
        private Vector2 _distanceFromArc;
        private Vector2 distanceFromArc
        {
            get => _distanceFromArc;
            set
            {
                if (Services.Grid.IsAdaptiveGridEnabled) {
                    if (Math.Abs(_distanceFromArc.x - value.x) > Mathf.Epsilon || Math.Abs(_distanceFromArc.y - value.y) > Mathf.Epsilon)
                    {
                        _distanceFromArc = value;
                        UpdateAndDrawLines();
                    }
                }
                else
                {
                    _distanceFromArc = Vector2.zero;
                }
            }
        }*/

        public static Color DefaultLineColor { get; private set; }

        public static Color DefaultPanelColor { get; private set; }

        public void LoadGridSettings(Rect area, Color panelColor, float snapTolerance, List<Line> lines, List<Area> areas, Dictionary<int, List<Line>> gridReferenceLines, bool scaleGridToSkyInput)
        {
            this.area = area;
            this.lines = lines.Where(def => def.Interactable).ToList();
            this.gridReferenceLines = gridReferenceLines;
            decorativeLines = lines.Where(def => !def.Interactable).ToList();
            cachedIntersections = VerticalGridHelper.PrecalculateIntersections(this.lines);

            this.snapTolerance = snapTolerance;
            this.scaleGridToSkyInput = scaleGridToSkyInput;

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            int shaderId = Shader.PropertyToID("_Color");
            verticalPanelRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(shaderId, panelColor);
            verticalPanelRenderer.SetPropertyBlock(mpb);

            ResizePanel(area);
            DrawLines();
            DrawGridReferenceCursors();
            GenerateAreas(areas);
        }

        public void SetGridEnabled(bool enabled)
        {
            gridParent.gameObject.SetActive(enabled);
            this.enabled = enabled;
        }
        
        public Vector2 SnapToVerticalGridNormal(Vector2 point)
        {
            return SnapToVerticalGrid(point, lines, cachedIntersections);
        }
        
        public Vector2 SnapToVerticalGridOffset(Vector2 point)
        {
            return SnapToVerticalGridNormal(point);
        }
        
        private Vector2 SnapToVerticalGrid(Vector2 point, List<Line> lines, List<Vector2> intersections)
        {
            point.y /= verticalScale;
            
            var snap = VerticalGridHelper.SnapPoint(lines, intersections, point, snapTolerance);
            snap.x = Mathf.Round(snap.x * 1000) / 1000;
            snap.y = Mathf.Round(snap.y * 1000) / 1000 * verticalScale;
            return snap;
        }

        public void Setup()
        {
            DefaultLineColor = defaultLineColor;
            DefaultPanelColor = defaultPanelColor;
            linePool = Pools.New<LineRenderer>(linePrefab.name, linePrefab, gridParent, 10);
            gridReferenceLinePool = Pools.New<LineRenderer>(referenceLinePrefab.name, referenceLinePrefab, gridParent, 4);

            verticalPanel.sharedMesh = Instantiate(verticalPanel.sharedMesh);
            verticalPanelRenderer.sharedMaterial = Instantiate(verticalPanelRenderer.sharedMaterial);
        }
        
        public int GetTiming()
        {
            var tg = Services.Gameplay.Chart.GetTimingGroup(Values.EditingTimingGroup.Value);
            return tg.GetTimingFromZPosition(verticalPanel.transform.localPosition.z);
        }

        public (float fromX, float fromY, float toX, float toY) GetBounds()
        {
            // idk why i have to do this.
            return (Math.Min(area.xMin, area.xMax),
                    Math.Min(area.yMin, area.yMax) * verticalScale,
                    Math.Max(area.xMax, area.xMin),
                    Math.Max(area.yMax, area.yMin) * verticalScale);
        }

        private void ResizePanel(Rect area)
        {
            Destroy(verticalPanel.sharedMesh);
            verticalPanel.sharedMesh = MeshBuilder.BuildQuadMeshVertical(area);
            verticalPanel.sharedMesh = verticalPanel.sharedMesh;
        }

        private void DrawLines()
        {
            linePool.ReturnAll();
            foreach (var line in lines)
            {
                Draw(line);
            }
            foreach (var line in decorativeLines)
            {
                Draw(line);
            }
            DrawGridReferenceCursors();
        }
        
        public Vector2 GetReferenceArcPositionAtCursor(int id)
        {
            Vector2 position = new Vector2();
            if (Services.Grid.ReferenceArcs.ContainsKey(id)) {
                Arc referenceArc = Services.Grid.ReferenceArcs[id];
                if (referenceArc != null)
                {
                    var tg = Services.Gameplay.Chart.GetTimingGroup(Values.EditingTimingGroup.Value);
                    int timing = tg.GetTimingFromZPosition(verticalPanel.transform.localPosition.z);
                    int clampedTiming = Math.Clamp(timing, referenceArc.Timing, referenceArc.EndTiming);
                    return new Vector2(
                        referenceArc.ArcXAt(clampedTiming),
                        referenceArc.ArcYAt(clampedTiming)
                    );
                }
            }
            return position;
        }
        
        private void DrawGridReferenceCursors()
        {
            gridReferenceLinePool.ReturnAll();
            foreach (int arcId in Services.Grid.ReferenceArcs.Keys) {
                Arc referenceArc = Services.Grid.ReferenceArcs[arcId];
                if (gridReferenceLines.ContainsKey(arcId)) {
                    foreach (var line in gridReferenceLines[arcId]) {
                    
                        var tg = Services.Gameplay.Chart.GetTimingGroup(Values.EditingTimingGroup.Value);
                        int timing = tg.GetTimingFromZPosition(verticalPanel.transform.localPosition.z);
                        double fp = tg.GetFloorPositionFromCurrent(timing);
                        int clampedTiming = Math.Clamp(timing, referenceArc.Timing, referenceArc.EndTiming);
                        
                        float z = ArcFormula.FloorPositionToZ(fp, tg.GroupProperties);
                        
                        (float fromX, float fromY, float toX, float toY) = Services.Grid.GetVerticalGridBound();
                        
                        Color color = line.Color;
                        Vector2 arcPos = new Vector2(
                            referenceArc.ArcXAt(clampedTiming), 
                            referenceArc.ArcYAt(clampedTiming)
                        );
                        var line1 = line;
                        line1.Start = new Vector2(
                            ArcFormula.ArcXToWorld(line1.Start.x + arcPos.x),
                            ArcFormula.ArcYToWorld(line1.Start.y + arcPos.y)
                        );
                        line1.End = new Vector2(
                            ArcFormula.ArcXToWorld(line1.End.x + arcPos.x),
                            ArcFormula.ArcYToWorld(line1.End.y + arcPos.y)
                        );
                        //Debug.Log(string.Format("Cursor Line (pre clipping) => Start: {0}, End: {1}", new Vector2(ArcFormula.WorldXToArc(line1.Start.x), ArcFormula.WorldYToArc(line1.Start.y)), new Vector2(ArcFormula.WorldXToArc(line1.End.x), ArcFormula.WorldYToArc(line1.End.y))));
                        
                        bool drawLine = VerticalGridHelper.ClipLine(
                            line1.Start, line1.End, 
                            new Vector2(fromX, fromY), new Vector2(toX, toY), 
                            out Vector2 start, out Vector2 end
                        );
                        if (drawLine) {
                            line1.Start = start;
                            line1.End = end;
                            //Debug.Log(string.Format("Cursor Line (post clipping) => Start: {0}, End: {1}", new Vector2(ArcFormula.WorldXToArc(line1.Start.x), ArcFormula.WorldYToArc(line1.Start.y)), new Vector2(ArcFormula.WorldXToArc(line1.End.x), ArcFormula.WorldYToArc(line1.End.y))));
                            
                            Draw(line1, gridReferenceLinePool.Get());
                        }
                        else
                        {
                            //Debug.Log("Cursor Line (post clipping) => Line was not drawn!");
                        }
                    }
                }
            }
        }

        private void GenerateAreas(List<Area> areas)
        {
            foreach (var meshFilter in areaMeshes)
            {
                Destroy(meshFilter.sharedMesh);
            }

            areaMeshes.Clear();
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            int shaderId = Shader.PropertyToID("_Color");

            foreach (Area area in areas)
            {
                Mesh mesh = MeshBuilder.BuildGenericVerticalMesh(area.Points);
                Color color = area.Color;

                GameObject go = Instantiate(areaPrefab, gridParent);
                MeshRenderer renderer = go.GetComponent<MeshRenderer>();

                renderer.GetPropertyBlock(mpb);
                mpb.SetColor(shaderId, color);
                renderer.SetPropertyBlock(mpb);

                MeshFilter meshFilter = go.GetComponent<MeshFilter>();
                meshFilter.sharedMesh = mesh;

                areaMeshes.Add(meshFilter);
            }
        }

        private void Draw(Line def)
        {
            LineRenderer line = linePool.Get();
            Draw(def, line);
        }
        
        private void Draw(Line def, LineRenderer line)
        {
            line.DrawLine(def.Start, def.End);
            line.startColor = def.Color;
            line.endColor = def.Color;
        }

        private void Update()
        {
            if (scaleGridToSkyInput)
            {
                ValueChannel skyInputY = Services.Gameplay.Scenecontrol.Scene.GetSkyInputYChannel();
                var tg = Services.Gameplay.Chart.GetTimingGroup(Values.EditingTimingGroup.Value);
                int timing = tg.GetTimingFromZPosition(verticalPanel.transform.localPosition.z);
                verticalScale = skyInputY.ValueAt(timing) / Gameplay.Values.ArcY1;
                verticalPanel.transform.localScale = new Vector3(1, verticalScale, 0.001f);
            }
            else
            {
                verticalPanel.transform.localScale = new Vector3(1, 1, 0.001f);
                verticalScale = 1;
            }
            /*
            if (verticalPanel.gameObject.activeInHierarchy) {
                distanceFromArc = GetDistanceFromArc();
            }*/
        }
    }
}
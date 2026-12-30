using System;
using System.Collections.Generic;
using ArcCreate.Gameplay;
using ArcCreate.Gameplay.Data;
using ArcCreate.Utility.Lua;
using MoonSharp.Interpreter;
using UnityEngine;

namespace ArcCreate.Compose.Grid
{
    [MoonSharpUserData]
    public class LuaVerticalGridSettings : IVerticalGridSettings, IScriptSetup
    {
        public LuaVerticalGridSettings(string settings)
        {
            try
            {
                UserData.RegisterAssembly();
                LuaRunner.RunScript(settings, this);
            }
            catch (InstructionLimitReachedException e)
            {
                throw new ComposeException(e.Message);
            }
        }

        [MoonSharpHidden]
        public Rect ColliderArea { get; private set; } = VerticalGrid.DefaultArea;

        [MoonSharpHidden]
        public Color PanelColor { get; private set; } = VerticalGrid.DefaultPanelColor;

        [MoonSharpHidden]
        public List<Line> Lines { get; private set; } = new List<Line>();

        [MoonSharpHidden]
        public List<Area> Areas { get; private set; } = new List<Area>();
        
        [MoonSharpHidden]
        public Dictionary<int, List<Line>> GridReferenceLines { get; private set; } = new Dictionary<int, List<Line>>();

        public float SnapTolerance { get; set; } = VerticalGrid.DefaultSnapTolerance;

        public float IncrementX { get; set; } = VerticalGrid.DefaultIncrementX;

        public float IncrementY { get; set; } = VerticalGrid.DefaultIncrementY;
        
        public bool IsRelative { get; private set; }
        
        public int Timing { get; private set; }
        
        public Dictionary<int, ReferenceArcData> ReferenceArcs { get; private set; } = new Dictionary<int, ReferenceArcData>();

        [MoonSharpHidden]
        public void SetupScript(Script script)
        {
            script.Globals["grid"] = this;
            script.Globals["Grid"] = this;
            script.Globals["defaultColor"] = new RGBA(VerticalGrid.DefaultLineColor);
            script.Globals["notify"] = (Action<object>)((value) => Services.Popups.Notify(Popups.Severity.Info, value.ToString()));
            script.Globals["notifyWarning"] = (Action<object>)((value) => Services.Popups.Notify(Popups.Severity.Warning, value.ToString()));
            script.Globals["notifyError"] = (Action<object>)((value) => Services.Popups.Notify(Popups.Severity.Error, value.ToString()));
            
            script.Globals["isRelativeGrid"] = Services.Grid.IsRelativeGridEnabled && Services.Grid.ReferenceArcs.Count > 0;
            script.Globals["gridTiming"] = Services.Grid.GetVerticalGridTiming();
            var referenceArcs = new Dictionary<int, ReferenceArcData>();
            foreach (var id in Services.Grid.ReferenceArcs.Keys)
            {
                var arc = Services.Grid.ReferenceArcs[id];
                var pos = Services.Grid.GetReferenceArcPosition(id);
                var color = Services.Project.GetArcColor(arc);
                var data = new ReferenceArcData(arc.Timing, arc.EndTiming, new RGBA(color.r * 255, color.g * 255, color.b * 255, color.a * 255), new XY(pos.x, pos.y));
                referenceArcs.Add(id, data);
            }
            script.Globals["gridReferenceArcs"] = referenceArcs;
        }
        
        public void SetCollider(float xFrom, float xTo, float yFrom, float yTo)
        {
            xFrom = ArcFormula.ArcXToWorld(xFrom);
            xTo = ArcFormula.ArcXToWorld(xTo);
            yFrom = ArcFormula.ArcYToWorld(yFrom);
            yTo = ArcFormula.ArcYToWorld(yTo);
            ColliderArea = new Rect(xFrom, yFrom, xTo - xFrom, yTo - yFrom);
        }

        public void SetCollider(XY from, XY to)
        {
            SetCollider(from.X, to.X, from.Y, to.Y);
        }

        public void SetPanelColor(string colorHex)
        {
            if (string.IsNullOrEmpty(colorHex) || !ColorUtility.TryParseHtmlString(colorHex, out Color color))
            {
                color = VerticalGrid.DefaultLineColor;
            }

            PanelColor = color;
        }

        public void SetPanelColor(RGBA rgba)
        {
            PanelColor = rgba.ToColor();
        }

        public void SetPanelColor(HSVA hsva)
        {
            PanelColor = Utility.Lua.Convert.HSVAToRGBA(hsva).ToColor();
        }

        public void DrawLine(float xFrom, float xTo, float yFrom, float yTo)
        {
            DrawLine(xFrom, xTo, yFrom, yTo, VerticalGrid.DefaultLineColor);
        }

        public void DrawLine(float xFrom, float xTo, float yFrom, float yTo, Color color)
        {
            xFrom = ArcFormula.ArcXToWorld(xFrom);
            xTo = ArcFormula.ArcXToWorld(xTo);
            yFrom = ArcFormula.ArcYToWorld(yFrom);
            yTo = ArcFormula.ArcYToWorld(yTo);
            Lines.Add(new Line
            {
                Start = new Vector2(xFrom, yFrom),
                End = new Vector2(xTo, yTo),
                Color = color,
                Interactable = true,
            });
        }

        public void DrawLine(float xFrom, float xTo, float yFrom, float yTo, string colorHex)
        {
            if (string.IsNullOrEmpty(colorHex) || !ColorUtility.TryParseHtmlString(colorHex, out Color color))
            {
                color = VerticalGrid.DefaultLineColor;
            }

            DrawLine(xFrom, xTo, yFrom, yTo, color);
        }

        public void DrawLine(float xFrom, float xTo, float yFrom, float yTo, RGBA color)
        {
            DrawLine(xFrom, xTo, yFrom, yTo, color.ToColor());
        }

        public void DrawLine(float xFrom, float xTo, float yFrom, float yTo, HSVA color)
        {
            DrawLine(xFrom, xTo, yFrom, yTo, Utility.Lua.Convert.HSVAToRGBA(color));
        }

        public void DrawLine(XY from, XY to, string color)
        {
            DrawLine(from.X, to.X, from.Y, to.Y, color);
        }

        public void DrawLine(XY from, XY to, RGBA color)
        {
            DrawLine(from.X, to.X, from.Y, to.Y, color);
        }

        public void DrawLine(XY from, XY to, HSVA color)
        {
            DrawLine(from.X, to.X, from.Y, to.Y, color);
        }

        public void DrawLineDecorative(float xFrom, float xTo, float yFrom, float yTo)
        {
            DrawLineDecorative(xFrom, xTo, yFrom, yTo, VerticalGrid.DefaultLineColor);
        }

        public void DrawLineDecorative(float xFrom, float xTo, float yFrom, float yTo, Color color)
        {
            xFrom = ArcFormula.ArcXToWorld(xFrom);
            xTo = ArcFormula.ArcXToWorld(xTo);
            yFrom = ArcFormula.ArcYToWorld(yFrom);
            yTo = ArcFormula.ArcYToWorld(yTo);
            Lines.Add(new Line
            {
                Start = new Vector2(xFrom, yFrom),
                End = new Vector2(xTo, yTo),
                Color = color,
                Interactable = false,
            });
        }

        public void DrawLineDecorative(float xFrom, float xTo, float yFrom, float yTo, string colorHex)
        {
            if (string.IsNullOrEmpty(colorHex) || !ColorUtility.TryParseHtmlString(colorHex, out Color color))
            {
                color = VerticalGrid.DefaultLineColor;
            }

            DrawLineDecorative(xFrom, xTo, yFrom, yTo, color);
        }

        public void DrawLineDecorative(float xFrom, float xTo, float yFrom, float yTo, RGBA color)
        {
            DrawLineDecorative(xFrom, xTo, yFrom, yTo, color.ToColor());
        }

        public void DrawLineDecorative(float xFrom, float xTo, float yFrom, float yTo, HSVA color)
        {
            DrawLineDecorative(xFrom, xTo, yFrom, yTo, Utility.Lua.Convert.HSVAToRGBA(color));
        }

        public void DrawLineDecorative(XY from, XY to, string color)
        {
            DrawLineDecorative(from.X, to.X, from.Y, to.Y, color);
        }

        public void DrawLineDecorative(XY from, XY to, RGBA color)
        {
            DrawLineDecorative(from.X, to.X, from.Y, to.Y, color);
        }

        public void DrawLineDecorative(XY from, XY to, HSVA color)
        {
            DrawLineDecorative(from.X, to.X, from.Y, to.Y, color);
        }

        public void DrawArea(Color color, params XY[] points)
        {
            if (points.Length < 3)
            {
                return;
            }

            Vector3[] converted = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                XY xy = points[i];
                converted[i] = new Vector3(
                    ArcFormula.ArcXToWorld(xy.X),
                    ArcFormula.ArcYToWorld(xy.Y));
            }

            Area area = new Area()
            {
                Color = color,
                Points = converted,
            };

            Areas.Add(area);
        }

        public void DrawArea(RGBA rgba, params XY[] points)
        {
            DrawArea(rgba.ToColor(), points);
        }

        public void DrawArea(HSVA hsva, params XY[] points)
        {
            DrawArea(Utility.Lua.Convert.HSVAToRGBA(hsva), points);
        }

        public void DrawArea(string colorHex, params XY[] points)
        {
            if (string.IsNullOrEmpty(colorHex) || !ColorUtility.TryParseHtmlString(colorHex, out Color color))
            {
                color = VerticalGrid.DefaultPanelColor;
            }

            DrawArea(color, points);
        }
        
        public void DrawGridReferenceLine(int id, float xFrom, float xTo, float yFrom, float yTo, Color color)
        {
            /*
            xFrom = ArcFormula.ArcXToWorld(xFrom);
            xTo = ArcFormula.ArcXToWorld(xTo);
            yFrom = ArcFormula.ArcYToWorld(yFrom);
            yTo = ArcFormula.ArcYToWorld(yTo);*/
            Line line = new Line
            {
                Start = new Vector2(xFrom, yFrom),
                End = new Vector2(xTo, yTo),
                Interactable = false,
                Color = color
            };
            if (!GridReferenceLines.ContainsKey(id))
            {
                GridReferenceLines.Add(id, new List<Line>());
            }
            GridReferenceLines[id].Add(line);
        }
        
        public void DrawGridReferenceLine(int id, float xFrom, float xTo, float yFrom, float yTo, string colorHex)
        {
            if (string.IsNullOrEmpty(colorHex) || !ColorUtility.TryParseHtmlString(colorHex, out Color color))
            {
                color = VerticalGrid.DefaultLineColor;
            }
            DrawGridReferenceLine(id, xFrom, xTo, yFrom, yTo, color);
        }
        
        public void DrawGridReferenceLine(int id, float xFrom, float xTo, float yFrom, float yTo, RGBA color)
        {
            DrawGridReferenceLine(id, xFrom, xTo, yFrom, yTo, color.ToColor());
        }
        
        public void DrawGridReferenceLine(int id, float xFrom, float xTo, float yFrom, float yTo, HSVA color)
        {
            DrawGridReferenceLine(id, xFrom, xTo, yFrom, yTo, Utility.Lua.Convert.HSVAToRGBA(color));
        }
        
        public void DrawGridReferenceLine(int id, XY from, XY to, RGBA color)
        {
            DrawGridReferenceLine(id, from.X, to.X, from.Y, to.Y, color.ToColor());
        }
        
        public void DrawGridReferenceLine(int id, XY from, XY to, HSVA color)
        {
            DrawGridReferenceLine(id, from, to, Utility.Lua.Convert.HSVAToRGBA(color));
        }
        
        public void DrawGridReferenceLine(int id, XY from, XY to, string color)
        {
            DrawGridReferenceLine(id, from.X, to.X, from.Y, to.Y, color);
        }
        
        public void DrawGridArea(XY bottomLeft, XY bottomRight, XY topLeft, XY topRight, XY increment, XY offset, RGBA color, bool drawEdgeLeft = true, bool drawEdgeRight = true, bool drawEdgeTop = true, bool drawEdgeBottom = true)
        {
            increment = new XY((float)Math.Max(increment.X, 0.01), (float)Math.Max(increment.Y, 0.01));
            
            float xMin = Math.Min(bottomLeft.X, topLeft.X);
            float xMax = Math.Max(bottomRight.X, topRight.X);
            float yMin = Math.Min(bottomLeft.Y, bottomRight.Y);
            float yMax = Math.Max(topLeft.Y, topRight.Y);
            
            float x1 = xMin + (drawEdgeLeft ? 0 : increment.X) + offset.X;
            float x2 = xMax - (drawEdgeRight ? 0 : increment.X) + offset.X;
            float y1 = yMin + (drawEdgeBottom ? 0 : increment.Y) + offset.Y;
            float y2 = yMax - (drawEdgeTop ? 0 : increment.Y) + offset.Y;
            
            {
                XY left, right;
                float length;
                float w, h;
                for (float x = x1; x <= x2; x += increment.X)
                {
                    if (x >= xMin && x <= xMax) {
                        left = bottomLeft;
                        right = bottomRight;
                        if (x < left.X)
                        {
                            right = left;
                            left = topLeft;
                        }
                        else if (x > right.X)
                        {
                            left = right; 
                            right = topRight;
                        }
                        length = Math.Abs(left.X - x);
                        w = Math.Abs(right.X - left.X);
                        h = right.Y - left.Y;
                        float yStart = left.Y + (length / w * h);
                        
                        left = topLeft;
                        right = topRight;
                        if (x < left.X)
                        {
                            right = left;
                            left = bottomLeft;
                        }
                        else if (x > right.X)
                        {
                            left = right;
                            right = bottomRight;
                        }
                        length = Math.Abs(left.X - x);
                        w = Math.Abs(right.X - left.X);
                        h = right.Y - left.Y;
                        float yEnd = left.Y + (length / w * h);
                        DrawLine(x, x, yStart, yEnd, color);
                    }
                }
            }
            
            {
                XY bottom, top;
                float length;
                float w, h;
                for (float y = y1; y <= y2; y += increment.Y)
                {
                    if (y >= yMin && y <= yMax) {
                        bottom = bottomLeft;
                        top = topLeft;
                        if (y < bottom.Y)
                        {
                            top = bottom;
                            bottom = bottomRight;
                        }
                        else if (y > top.Y)
                        {
                            bottom = top;
                            top = topRight;
                        }
                        length = Math.Abs(bottom.Y - y);
                        w = top.X - bottom.X;
                        h = Math.Abs(top.Y - bottom.Y);
                        float xStart = bottom.X + (length / h * w);
                        
                        bottom = bottomRight;
                        top = topRight;
                        if (y < bottom.Y)
                        {
                            top = bottom;
                            bottom = bottomLeft;
                        }
                        else if (y > top.Y)
                        {
                            bottom = top;
                            top = topLeft;
                        }
                        length = Math.Abs(bottom.Y - y);
                        w = top.X - bottom.X;
                        h = Math.Abs(top.Y - bottom.Y);
                        float xEnd = bottom.X + (length / h * w);
                        DrawLine(xStart, xEnd, y, y, color);
                    }
                }
            }
        }
        
        public void DrawGridArea(XY bottomLeft, XY topRight, XY increment, XY offset, RGBA color, bool drawEdgeLeft = true, bool drawEdgeRight = true, bool drawEdgeTop = true, bool drawEdgeBottom = true)
        {
            increment = new XY((float)Math.Max(increment.X, 0.01), (float)Math.Max(increment.Y, 0.01));
            
            float x1 = bottomLeft.X + (drawEdgeLeft ? 0 : increment.X) + offset.X;
            float x2 = topRight.X - (drawEdgeRight ? 0 : increment.X) + offset.X;
            float y1 = bottomLeft.Y + (drawEdgeBottom ? 0 : increment.Y) + offset.Y;
            float y2 = topRight.Y - (drawEdgeTop ? 0 : increment.Y) + offset.Y;
            
            for (float x = x1; x <= x2; x += increment.X)
            {
                if (x >= bottomLeft.X && x <= topRight.X)
                {
                    DrawLine(x, x, bottomLeft.Y, topRight.Y, color);
                }
            }
            for (float y = y1; y <= y2; y += increment.Y)
            {
                if (y >= bottomLeft.Y && y <= topRight.Y)
                {
                    DrawLine(bottomLeft.X, topRight.X, y, y, color);
                }
            }
        }
        
        public bool ReferenceExists(int id)
        {
            return Services.Grid.ReferenceArcs.ContainsKey(id);
        }
    }
}
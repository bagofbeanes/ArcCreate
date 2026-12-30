using System.Collections.Generic;
using ArcCreate.Utility.Lua;
using UnityEngine;

namespace ArcCreate.Compose.Grid
{
    public interface IVerticalGridSettings
    {
        Rect ColliderArea { get; }

        Color PanelColor { get; }

        float SnapTolerance { get; }

        float IncrementX { get; }

        float IncrementY { get; }
        
        List<Line> Lines { get; }

        List<Area> Areas { get; }
        
        Dictionary<int, List<Line>> GridReferenceLines { get; }
    }
}
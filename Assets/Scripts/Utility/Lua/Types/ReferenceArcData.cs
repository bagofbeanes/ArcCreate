using MoonSharp.Interpreter;
using UnityEngine;

namespace ArcCreate.Utility.Lua
{
    [MoonSharpUserData]
    public struct ReferenceArcData
    {
        public int StartTiming { get; private set; }
        public int EndTiming  { get; private set; }
        public RGBA Color  { get; private set; }
        public XY PositionAtCursor { get; private set; }
        
        [MoonSharpHidden]
        public ReferenceArcData(int startTiming, int endTiming, RGBA color, XY positionAtCursor)
        {
            StartTiming = startTiming;
            EndTiming = endTiming;
            Color = color;
            PositionAtCursor = positionAtCursor;
        }
    }
}
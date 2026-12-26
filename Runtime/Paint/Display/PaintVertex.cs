#nullable enable
using System.Runtime.InteropServices;

namespace HtmlUi.Paint;

/// <summary>One display-list vertex: 35 floats in the exact shader order, transforms already applied on the CPU.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct PaintVertex
{
    public float X, Y, Z;
    public float R, G, B, A;
    public float LX, LY, HX, HY;
    public float U, V, Mode, Blur;
    public float RTL, RTR, RBR, RBL;
    public float BT, BR, BB, BL;
    public float CX, CY, CHX, CHY;
    public float AX, AY, CAX, CAY;
    public float CRTL, CRTR, CRBR, CRBL;
}

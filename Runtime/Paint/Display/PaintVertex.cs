#nullable enable
using System;
using System.Runtime.InteropServices;

namespace HtmlUi.Paint;

/// <summary>One display-list vertex: 35 floats in the exact shader order, transforms already applied on the CPU.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct PaintVertex : IEquatable<PaintVertex>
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

    /// <summary>Field-wise equality.</summary>
    public bool Equals(PaintVertex other)
        => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z)
        && R.Equals(other.R) && G.Equals(other.G) && B.Equals(other.B) && A.Equals(other.A)
        && LX.Equals(other.LX) && LY.Equals(other.LY) && HX.Equals(other.HX) && HY.Equals(other.HY)
        && U.Equals(other.U) && V.Equals(other.V) && Mode.Equals(other.Mode) && Blur.Equals(other.Blur)
        && RTL.Equals(other.RTL) && RTR.Equals(other.RTR) && RBR.Equals(other.RBR) && RBL.Equals(other.RBL)
        && BT.Equals(other.BT) && BR.Equals(other.BR) && BB.Equals(other.BB) && BL.Equals(other.BL)
        && CX.Equals(other.CX) && CY.Equals(other.CY) && CHX.Equals(other.CHX) && CHY.Equals(other.CHY)
        && AX.Equals(other.AX) && AY.Equals(other.AY) && CAX.Equals(other.CAX) && CAY.Equals(other.CAY)
        && CRTL.Equals(other.CRTL) && CRTR.Equals(other.CRTR) && CRBR.Equals(other.CRBR) && CRBL.Equals(other.CRBL);

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is PaintVertex other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(X);
        hash.Add(Y);
        hash.Add(Z);
        hash.Add(R);
        hash.Add(G);
        hash.Add(B);
        hash.Add(A);
        hash.Add(LX);
        hash.Add(LY);
        hash.Add(HX);
        hash.Add(HY);
        hash.Add(U);
        hash.Add(V);
        hash.Add(Mode);
        hash.Add(Blur);
        hash.Add(RTL);
        hash.Add(RTR);
        hash.Add(RBR);
        hash.Add(RBL);
        hash.Add(BT);
        hash.Add(BR);
        hash.Add(BB);
        hash.Add(BL);
        hash.Add(CX);
        hash.Add(CY);
        hash.Add(CHX);
        hash.Add(CHY);
        hash.Add(AX);
        hash.Add(AY);
        hash.Add(CAX);
        hash.Add(CAY);
        hash.Add(CRTL);
        hash.Add(CRTR);
        hash.Add(CRBR);
        hash.Add(CRBL);
        return hash.ToHashCode();
    }

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(PaintVertex left, PaintVertex right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(PaintVertex left, PaintVertex right) => !left.Equals(right);
}

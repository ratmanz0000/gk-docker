using System;
using System.Globalization;
namespace GK42
{
    internal static class CursorLabel
    {
        private static readonly string Cells="123894765";
        internal static string Format(XY q,CultureInfo culture,bool square=true,bool xy=true)
        {
            if(!xy)return square?Square(q):string.Empty;
            string coordinates=string.Format(culture,"X {0:0}   Y {1:0} м",
                Math.Round(q.X,MidpointRounding.AwayFromZero),Math.Round(q.Y,MidpointRounding.AwayFromZero));
            return square?Square(q)+"   ·   "+coordinates:coordinates;
        }
        internal static string Square(XY q)
        {
            double north=Mod(q.X,100000),east=Mod(q.Y,100000);
            int xx=(int)Math.Floor(north/1000), yy=(int)Math.Floor(east/1000);
            int row=Math.Min(2,(int)Math.Floor((1000-(north-xx*1000))*3/1000));
            int col=Math.Min(2,(int)Math.Floor((east-yy*1000)*3/1000));
            return string.Format(CultureInfo.InvariantCulture,"{0:00}{1:00}{2}",xx,yy,Cells[row*3+col]);
        }
        private static double Mod(double n,double m){double r=n%m;return r<0?r+m:r;}
    }
    internal sealed class ViewProjection
    {
        internal readonly IntPtr Canvas,Root;
        internal readonly OverlayTag.RectI Bounds;
        private readonly XY origin,scale;
        internal ViewProjection(IntPtr canvas,IntPtr root,OverlayTag.RectI bounds,XY origin,XY scale)
        {
            if(!Valid(scale.X)||!Valid(scale.Y)||scale.X==0||scale.Y==0||!Valid(origin.X)||!Valid(origin.Y))
                throw new ArgumentException("Invalid view projection.");
            Canvas=canvas;Root=root;Bounds=bounds;this.origin=origin;this.scale=scale;
        }
        private static bool Valid(double n){return !double.IsInfinity(n)&&!double.IsNaN(n);}
        internal XY ToPage(int x,int y){return new XY(origin.X+(x-Bounds.L)*scale.X,origin.Y+(y-Bounds.T)*scale.Y);}
        internal bool ToScreen(XY p,out XY q)
        {
            q=new XY(Math.Round(Bounds.L+(p.X-origin.X)/scale.X),Math.Round(Bounds.T+(p.Y-origin.Y)/scale.Y));
            return q.X>=Bounds.L&&q.X<Bounds.R&&q.Y>=Bounds.T&&q.Y<Bounds.B;
        }
        internal bool Contains(int x,int y){return x>=Bounds.L&&x<Bounds.R&&y>=Bounds.T&&y<Bounds.B;}
    }
}



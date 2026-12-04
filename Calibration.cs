using System;
using System.Globalization;

namespace GK42
{
    public struct XY
    {
        public readonly double X, Y;
        public XY(double x, double y) { X = x; Y = y; }
        public static XY operator -(XY a, XY b) { return new XY(a.X-b.X,a.Y-b.Y); }
    }
    public sealed class Calibration
    {
        private readonly XY[] p, g;
        private readonly XY u,v,a,b;
        private readonly double det;
        private static readonly CultureInfo Wire = CultureInfo.InvariantCulture;
        public Calibration(XY[] page, XY[] grid)
        {
            if(page.Length != 3 || grid.Length != 3) throw new ArgumentException("Нужны три опоры.");
            p=(XY[])page.Clone(); g=(XY[])grid.Clone();
            foreach(XY q in p) RequireFinite(q);
            foreach(XY q in g) RequireFinite(q);
            double zone=Zone(g[0].Y);
            foreach(XY q in g)
                if(Zone(q.Y)!=zone) throw new ArgumentException("Опоры должны быть в одной зоне. Не смешивайте полный и сокращённый Y.");
            u=p[1]-p[0]; v=p[2]-p[0]; a=g[1]-g[0]; b=g[2]-g[0];
            det=ValidDet(u,v,"Опоры на листе совпадают или лежат почти на одной прямой.");
            double gridDet=ValidDet(a,b,"Координаты ГК-42 совпадают или лежат почти на одной прямой.");
            if(Math.Sign(det)==Math.Sign(gridDet))
                throw new ArgumentException("Привязка зеркальная. Проверьте X (север), Y (восток) и порядок опор.");
        }
        private static double Zone(double east) { return east >= 1000000 && east < 61000000 ? Math.Floor(east/1000000) : 0; }
        private static void RequireFinite(XY q)
        {
            if(double.IsNaN(q.X)||double.IsInfinity(q.X)||double.IsNaN(q.Y)||double.IsInfinity(q.Y))
                throw new ArgumentException("Координаты должны быть конечными числами.");
        }
        private static double Cross(XY a,XY b) { return a.X*b.Y-a.Y*b.X; }
        private static double ValidDet(XY a, XY b,string message)
        {
            double d=Cross(a,b);
            double scale=Math.Max(a.X*a.X+a.Y*a.Y,b.X*b.X+b.Y*b.Y);
            if(double.IsInfinity(d)||double.IsNaN(d)||Math.Abs(d)<=Math.Max(1e-9,scale*1e-10))
                throw new ArgumentException(message);
            return d;
        }
        public XY Map(XY q)
        {
            XY w=q-p[0]; double s=Cross(w,v)/det, t=Cross(u,w)/det;
            XY result=new XY(g[0].X+s*a.X+t*b.X,g[0].Y+s*a.Y+t*b.Y);
            RequireFinite(result);
            return result;
        }
        public XY PageAt(int i) { return p[i]; }
        public XY GridAt(int i) { return g[i]; }
        public string Encode()
        {
            var fields=new string[13]; fields[0]="GK42/1";
            for(int i=0;i<3;i++)
            {
                double[] row={p[i].X,p[i].Y,g[i].X,g[i].Y};
                for(int j=0;j<4;j++) fields[1+4*i+j]=row[j].ToString("R",Wire);
            }
            return string.Join(";",fields);
        }
        public static Calibration Decode(string value)
        {
            if(string.IsNullOrEmpty(value)||value.Length>1024) throw new FormatException("Неверная запись ГК-42.");
            var fields=value.Split(';');
            if(fields.Length!=13||fields[0]!="GK42/1") throw new FormatException("Неизвестный формат записи ГК-42.");
            var p=new XY[3]; var g=new XY[3];
            for(int i=0;i<3;i++)
            {
                var row=new double[4];
                for(int j=0;j<4;j++) row[j]=double.Parse(fields[1+4*i+j],NumberStyles.Float,Wire);
                p[i]=new XY(row[0],row[1]); g[i]=new XY(row[2],row[3]);
            }
            return new Calibration(p,g);
        }
    }
}

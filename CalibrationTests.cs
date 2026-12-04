using System;
using System.Globalization;
using GK42;
class CalibrationTests
{
    static void Near(double a,double b){if(Math.Abs(a-b)>1e-7)throw new Exception("Mismatch: "+a+" != "+b);}
    static void Reject(Action f){try{f();}catch(ArgumentException){return;}catch(FormatException){return;}throw new Exception("Invalid data accepted");}
    static void Main(){
        var p=new[]{new XY(10,20),new XY(110,20),new XY(10,120)};
        var g=new[]{new XY(5500000,42500000),new XY(5499500,42502000),new XY(5502000,42500500)};
        var c=new Calibration(p,g);
        for(int i=0;i<3;i++){var r=c.Map(p[i]);Near(r.X,g[i].X);Near(r.Y,g[i].Y);}
        var mid=c.Map(new XY(60,70));Near(mid.X,5500750);Near(mid.Y,42501250);
        System.Threading.Thread.CurrentThread.CurrentCulture=new CultureInfo("ru-RU");
        var round=Calibration.Decode(c.Encode()).Map(new XY(60,70));Near(mid.X,round.X);Near(mid.Y,round.Y);
        Reject(()=>new Calibration(new[]{p[0],p[1],new XY(210,20)},g));
        Reject(()=>new Calibration(p,new[]{g[0],g[1],g[1]}));
        Reject(()=>new Calibration(p,new[]{g[0],g[2],g[1]}));
        Reject(()=>new Calibration(p,new[]{g[0],g[1],new XY(5502000,43500500)}));
        Reject(()=>new Calibration(p,new[]{g[0],g[1],new XY(double.NaN,42500500)}));
        Reject(()=>Calibration.Decode("GK42/2;0;0"));
        Console.WriteLine("Passed: affine anchors, rotated/sheared midpoint, locale-independent round trip, invalid anchors, malformed data.");
    }
}

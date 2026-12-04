using System;
using System.Globalization;
using GK42;
class OverlayTests
{
    static void Main()
    {
        var b=new OverlayTag.RectI{L=-300,T=50,R=300,B=550};
        var p=new ViewProjection(IntPtr.Zero,IntPtr.Zero,b,new XY(12,80),new XY(.25,-.5));
        var q=p.ToPage(-200,150);
        XY screen;
        if(q.X!=37||q.Y!=30||!p.ToScreen(q,out screen)||screen.X!=-200||screen.Y!=150)
            throw new Exception("Projection round trip");
        if(p.Contains(300,150)||p.ToScreen(new XY(200,30),out screen))
            throw new Exception("Outside canvas");
        if(CursorLabel.Format(new XY(12.5,11.49),new CultureInfo("ru-RU"))!="00007   ·   X 13   Y 11 м")
            throw new Exception("Integer format");
                var n=new XY(12.5,11.49);
        if(CursorLabel.Format(n,CultureInfo.InvariantCulture,true,false)!="00007"||
           CursorLabel.Format(n,CultureInfo.InvariantCulture,false,true)!="X 13   Y 11 м"||
           CursorLabel.Format(n,CultureInfo.InvariantCulture,false,false)!="")
            throw new Exception("Cursor options");
        double[] ns={900,500,100},es={100,500,900};string cells="123894765";
        for(int r=0;r<3;r++)for(int c=0;c<3;c++)
            if(CursorLabel.Square(new XY(5462000+ns[r],7410000+es[c]))!="6210"+cells[r*3+c])
                throw new Exception("Grid subdivision");
        if(CursorLabel.Square(new XY(5462000,7410000))!="62107"||
            CursorLabel.Square(new XY(5462999.9,7410999.9))!="62103")
            throw new Exception("Grid boundary");
        Console.WriteLine("Passed projection, clipping, integer label.");
    }
}



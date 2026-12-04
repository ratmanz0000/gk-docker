using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace GK42
{
    internal sealed class OverlayTag
    {
        private Window window;
        private TextBlock text;
        private IntPtr handle; private int lastX=int.MinValue,lastY=int.MinValue; private int halfW,halfH;
        internal void Place(string label, Brush color, int x, int y, bool pin)
        {
            if (window == null)
            {
                text = new TextBlock{Foreground=Brushes.White,FontSize=pin?13:12,
                    FontWeight=FontWeights.SemiBold,TextAlignment=pin?TextAlignment.Center:TextAlignment.Left};
                window = new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                    ShowActivated=false,ShowInTaskbar=false,AllowsTransparency=true,Background=Brushes.Transparent,
                    SizeToContent=SizeToContent.WidthAndHeight,Topmost=true,Left=-9999,Top=-9999};
                window.Content = new Border{Child=text,CornerRadius=new CornerRadius(pin?12:5),
                    BorderBrush=Brushes.White,BorderThickness=new Thickness(pin?2:1),
                    Padding=new Thickness(pin?0:7,pin?0:4,pin?0:7,pin?0:4),
                    Width=pin?24:double.NaN,Height=pin?24:double.NaN};
                handle=new WindowInteropHelper(window).EnsureHandle();
                long style=GetWindowLongPtr(handle,-20).ToInt64();
                SetWindowLongPtr(handle,-20,new IntPtr(style|0x08000000|0x80|0x20));
            }
            if(text.Text!=label) text.Text=label;
            ((Border)window.Content).Background=color;
            bool opening=!window.IsVisible; if(opening)window.Show();
            RectI rect;
            if(pin && (opening||halfW==0) && GetWindowRect(handle,out rect)){halfW=(rect.R-rect.L)/2;halfH=(rect.B-rect.T)/2;}
            if(pin){x-=halfW;y-=halfH;}
            if(!opening&&x==lastX&&y==lastY)return; lastX=x;lastY=y;
            SetWindowPos(handle,IntPtr.Zero,x,y,0,0,0x0001|0x0004|0x0010);
        }
        internal void Hide(){if(window!=null&&window.IsVisible)window.Hide();}
        internal void Close(){if(window!=null){window.Close();window=null;handle=IntPtr.Zero;}}
        [StructLayout(LayoutKind.Sequential)] internal struct PointI{internal int X,Y;}
        [StructLayout(LayoutKind.Sequential)] internal struct RectI{internal int L,T,R,B;}
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out PointI p);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out RectI r);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h,uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(PointI p);
        [DllImport("user32.dll")] internal static extern bool IsChild(IntPtr parent,IntPtr child);
        [DllImport("user32.dll")] private static extern IntPtr GetWindowLongPtr(IntPtr h,int i);
        [DllImport("user32.dll")] private static extern IntPtr SetWindowLongPtr(IntPtr h,int i,IntPtr value);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int hgt,uint flags);
    }
}


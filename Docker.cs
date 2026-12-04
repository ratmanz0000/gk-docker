using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Text;
using System.Windows.Media;

namespace GK42
{
    public sealed class Docker : UserControl
    {
        private const string PropertyKey="GK42.Docker.Calibration";
        private const int PropertyId=1;
        private static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
        private readonly object host;
        private object draftDoc;
        private string baseline;
        private bool busy;
        private readonly XY?[] page=new XY?[3];
        private readonly TextBox[] north=new TextBox[3], east=new TextBox[3];
        private readonly TextBlock[] labels=new TextBlock[3];
        private readonly TextBlock status=new TextBlock{TextWrapping=TextWrapping.Wrap};
        private readonly CheckBox snap=new CheckBox{Content="Привязка к объектам"};
        private readonly ListBox list=new ListBox{MinHeight=75,MaxHeight=280};
        private readonly StringBuilder csv=new StringBuilder();
                private readonly DispatcherTimer overlayTimer = new DispatcherTimer();
        private readonly OverlayTag[] pins = {new OverlayTag(),new OverlayTag(),new OverlayTag()};
        private readonly OverlayTag cursorTag = new OverlayTag();
        private readonly CheckBox showSquare = new CheckBox{Content="Улитка",IsChecked=true,Margin=new Thickness(0,5,14,4)};
        private readonly CheckBox showXY = new CheckBox{Content="X / Y",IsChecked=true,Margin=new Thickness(0,5,0,4)};
        private readonly XY?[] pinPixels = new XY?[3];
        private readonly CheckBox showDuringPick = new CheckBox{Content="Показывать плашку во время съёма",Margin=new Thickness(0,0,0,4)};
        private static readonly Brush[] PinColors = {Brushes.Firebrick,Brushes.RoyalBlue,Brushes.DarkGoldenrod};
        private Calibration confirmed;
        private ViewProjection projection;
        private long nextViewRefresh;
        private object resultDoc;
        private string resultCalibration;
        public Docker():this(null){}
        public Docker(object application)
        {
            host=application;
                        var p=new StackPanel{Margin=new Thickness(12)};
            Background=new SolidColorBrush(Color.FromRgb(245,247,244));
            FontSize=13;
            p.Children.Add(new TextBlock{Text="ГК-42  ·  0.6",Foreground=Brushes.DarkSlateGray,FontSize=23,FontWeight=FontWeights.SemiBold});
            p.Children.Add(new TextBlock{Text="X — север, Y — восток. Координаты в метрах.",TextWrapping=TextWrapping.Wrap});
            Section(p,"01  /  КАЛИБРОВКА");
            var draft=new WrapPanel();
            draft.Children.Add(Button("Загрузить из CDR",Load));
            draft.Children.Add(Button("Новая привязка",NewDraft));
            p.Children.Add(draft);
            for(int i=0;i<3;i++)
            {
                int k=i;
                var row=new Grid{Margin=new Thickness(0,2,0,2)};
                row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition());
                var pinButton=Button("Опора "+(i+1),delegate{Queue(delegate{PickReference(k);});});
                pinButton.Background=PinColors[i];pinButton.Foreground=Brushes.White;
                pinButton.VerticalAlignment=VerticalAlignment.Bottom;
                labels[i]=new TextBlock{Text="Точка на листе не выбрана"};
                pinButton.ToolTip=labels[i];
                row.Children.Add(pinButton);
                north[i]=Field("X, м",row,1);east[i]=Field("Y, м",row,2);
                p.Children.Add(row);
            }
            p.Children.Add(Button("Записать привязку в документ",Apply));
            Section(p,"02  /  СЪЁМ ТОЧЕК");
            p.Children.Add(snap);
            var cursorOptions=new WrapPanel();
            cursorOptions.Children.Add(showSquare);cursorOptions.Children.Add(showXY);
            p.Children.Add(cursorOptions);p.Children.Add(showDuringPick);
            showSquare.Checked+=delegate{CursorOptionsChanged();};
            showSquare.Unchecked+=delegate{CursorOptionsChanged();};
            showXY.Checked+=delegate{CursorOptionsChanged();};
            showXY.Unchecked+=delegate{CursorOptionsChanged();};
            p.Children.Add(Button("Снять точку",delegate{Queue(Capture);}));
            p.Children.Add(status); p.Children.Add(list);
            var output=new WrapPanel();
            output.Children.Add(Button("Копировать CSV",delegate{
                if(csv.Length>0) Clipboard.SetText("Номер;X_север_м;Y_восток_м\r\n"+csv);
            }));
            output.Children.Add(Button("Очистить список",ClearResults));
            p.Children.Add(output);
            status.Text="Новая привязка: поставьте три опоры. Для готового CDR нажмите «Загрузить из CDR».";
                        Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            overlayTimer.Interval=TimeSpan.FromMilliseconds(40);
            overlayTimer.Tick+=delegate{UpdateOverlay();};
            Loaded+=delegate{SyncTimer();};
            Unloaded+=delegate{overlayTimer.Stop();foreach(var pin in pins)pin.Close();cursorTag.Close();};
            IsVisibleChanged+=delegate{SyncTimer();};

        }
                private static void Section(Panel p,string caption)
        {
            p.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(221,230,216)),
                Margin=new Thickness(0,10,0,4),Padding=new Thickness(6,4,6,4),CornerRadius=new CornerRadius(3),
                Child=new TextBlock{Text=caption,Foreground=Brushes.DarkSlateGray,FontWeight=FontWeights.SemiBold}});
        }
        private void HideOverlay()
        {
            foreach(var pin in pins)pin.Hide();
            cursorTag.Hide();
        }
        private void SyncTimer()
        {
            if(IsLoaded&&IsVisible&&(page[0].HasValue||page[1].HasValue||page[2].HasValue))
                overlayTimer.Start();
            else {overlayTimer.Stop();projection=null;HideOverlay();}
        }
        private bool CursorEnabled {get{return showSquare.IsChecked==true||showXY.IsChecked==true;}}
        private void CursorOptionsChanged()
        {
            showDuringPick.IsEnabled=CursorEnabled;
            if(!CursorEnabled)cursorTag.Hide();
            nextViewRefresh=0;
        }
        private void RefreshView()
        {
            projection=null; Array.Clear(pinPixels,0,pinPixels.Length);
            dynamic app=App();
            if((int)app.Documents.Count==0)return;
            dynamic doc=app.ActiveDocument;
            if(!ReferenceEquals(draftDoc,(object)doc)||(int)doc.Pages.Count!=1)return;
            dynamic view=app.ActiveWindow;
            var canvas=new IntPtr(Convert.ToInt64(view.Handle,Invariant));
            var root=OverlayTag.GetAncestor(canvas,2);
            if(canvas==IntPtr.Zero||root!=OverlayTag.GetForegroundWindow())return;
            OverlayTag.RectI bounds;
            if(!OverlayTag.GetWindowRect(canvas,out bounds)||bounds.R<=bounds.L||bounds.B<=bounds.T)return;
            dynamic sheet=doc.ActivePage;
            int unit=doc.Unit;
            double mm=app.ConvertUnits(1.0,unit,3);
            double left=sheet.LeftX,bottom=sheet.BottomY;
            if(mm<=0||double.IsNaN(mm)||double.IsInfinity(mm))return;
            for(int i=0;i<3;i++)
            {
                if(!page[i].HasValue)continue;
                XY anchor=page[i].Value;
                int x=0,y=0;
                view.DocumentToScreen(left+anchor.X/mm,bottom+anchor.Y/mm,ref x,ref y);
                if(x>=bounds.L&&x<bounds.R&&y>=bounds.T&&y<bounds.B)
                    pinPixels[i]=new XY(x,y);
            }
            int px=bounds.L,py=bounds.T;
            double x0=0,y0=0,x1=0,y1=0;
            if(CursorEnabled&&confirmed!=null)
            {
                view.ScreenToDocument(px,py,ref x0,ref y0);
                view.ScreenToDocument(px+256,py+256,ref x1,ref y1);
                projection=new ViewProjection(canvas,root,bounds,
                    new XY((x0-left)*mm,(y0-bottom)*mm),new XY((x1-x0)*mm/256,(y1-y0)*mm/256));
            }
            else projection=new ViewProjection(canvas,root,bounds,new XY(0,0),new XY(1,1));
        }
        private void UpdateOverlay()
        {
            if(!IsVisible){HideOverlay();return;}
            if(busy&&showDuringPick.IsChecked!=true){cursorTag.Hide();return;}
            try
            {
                long now=System.Diagnostics.Stopwatch.GetTimestamp();
                if(!busy&&now>=nextViewRefresh)
                {
                    nextViewRefresh=now+System.Diagnostics.Stopwatch.Frequency/25;
                    RefreshView();
                }
                var view=projection;
                if(view==null||view.Root!=OverlayTag.GetForegroundWindow()){HideOverlay();return;}
                for(int i=0;i<3;i++)
                {
                    XY? q=pinPixels[i];
                    if(q.HasValue)
                        pins[i].Place((i+1).ToString(Invariant),PinColors[i],(int)q.Value.X,(int)q.Value.Y,true);
                    else pins[i].Hide();
                }
                OverlayTag.PointI mouse;
                if(!CursorEnabled||confirmed==null||!OverlayTag.GetCursorPos(out mouse)||
                    !view.Contains(mouse.X,mouse.Y)){cursorTag.Hide();return;}
                var under=OverlayTag.WindowFromPoint(mouse);
                if(under!=view.Canvas&&!OverlayTag.IsChild(view.Canvas,under)){cursorTag.Hide();return;}
                XY grid=confirmed.Map(view.ToPage(mouse.X,mouse.Y));
                string label=CursorLabel.Format(grid,CultureInfo.CurrentCulture,showSquare.IsChecked==true,showXY.IsChecked==true);
                var b=view.Bounds;
                int sx=mouse.X+320<b.R?mouse.X+16:Math.Max(b.L,mouse.X-315);
                int sy=mouse.Y+54<b.B?mouse.Y+20:Math.Max(b.T,mouse.Y-40);
                cursorTag.Place(label,Brushes.DarkSlateGray,sx,sy,false);
            }
            catch(Exception){projection=null;HideOverlay();}
        }
        private TextBox Field(string caption,Grid parent,int column)
        {
            var row=new StackPanel{Margin=new Thickness(2)};
            row.Children.Add(new TextBlock{Text=caption});
            var field=new TextBox{MinWidth=60}; row.Children.Add(field); Grid.SetColumn(row,column); parent.Children.Add(row); field.TextChanged+=delegate{InvalidateCalibration();}; return field;
        }
        private Button Button(string caption,Action action)
        {
            var button=new Button{Content=caption,Margin=new Thickness(0,3,5,3),Padding=new Thickness(6,3,6,3)};
            button.Click+=delegate{if(!busy) Run(action);};
            return button;
        }
        private void Run(Action action)
        {
            try{action();}
            catch(Exception e){status.Text=e.Message;}
        }
        private void Queue(Action task)
        {
            busy=true; if(showDuringPick.IsChecked!=true)cursorTag.Hide();
            status.Text="Щёлкните по листу. Esc отменяет съём.";
            Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
                try{if(IsLoaded) Run(task);}
                finally{busy=false;nextViewRefresh=0;UpdateOverlay();}
            }));
        }
        private dynamic App()
        {
            return host??Marshal.GetActiveObject("CorelDRAW.Application");
        }
        private static dynamic Document(dynamic app)
        {
            if((int)app.Documents.Count==0) throw new InvalidOperationException("Откройте документ.");
            dynamic doc=app.ActiveDocument;
            if((int)doc.Pages.Count!=1) throw new InvalidOperationException("Эта версия поддерживает только одностраничные документы.");
            return doc;
        }
        private static string Read(dynamic doc)
        {
            dynamic props=doc.Properties;
            return (bool)props.Exists(PropertyKey,PropertyId)?Convert.ToString(props[PropertyKey,PropertyId],Invariant):null;
        }
        private void Reset(object doc,string saved,Calibration data)
        {
            draftDoc=doc; baseline=saved; confirmed=null; projection=null; nextViewRefresh=0; HideOverlay();
            for(int i=0;i<3;i++)
            {
                page[i]=data==null?(XY?)null:data.PageAt(i);
                north[i].Text=data==null?"":data.GridAt(i).X.ToString("R",CultureInfo.CurrentCulture);
                east[i].Text=data==null?"":data.GridAt(i).Y.ToString("R",CultureInfo.CurrentCulture);
                ShowReference(i);
            }
            confirmed=data; ClearResults(); SyncTimer();
        }
        private void NewDraft()
        {
            dynamic doc=Document(App()); string saved=Read(doc);
            Reset((object)doc,saved,null);
            status.Text="Поставьте три опоры. Старая привязка заменится только после записи.";
        }
        private void Load()
        {
            dynamic doc=Document(App()); string saved=Read(doc);
            Calibration data=saved==null?null:Calibration.Decode(saved);
            Reset((object)doc,saved,data);
            status.Text=data==null?"В этом CDR нет привязки.":"Привязка загружена из CDR.";
        }
        private XY? Pick(dynamic app,dynamic doc)
        {
            double x=0,y=0; int modifiers=0;
            const int crosshair=2,mm=3;
            int result=doc.GetUserClick(ref x,ref y,ref modifiers,20,snap.IsChecked==true,crosshair);
            if(result!=0){status.Text=result==2?"Время ожидания вышло.":"Съём отменён.";return null;}
            if(!ReferenceEquals((object)app.ActiveDocument,(object)doc))
                throw new InvalidOperationException("Документ сменился во время съёма.");
            int unit=doc.Unit; dynamic sheet=doc.ActivePage;
            return new XY((double)app.ConvertUnits(x-(double)sheet.LeftX,unit,mm),
                          (double)app.ConvertUnits(y-(double)sheet.BottomY,unit,mm));
        }
        private void ShowReference(int i)
        {
            labels[i].Text=page[i].HasValue?string.Format(CultureInfo.CurrentCulture,"{0:0.###} / {1:0.###} мм",page[i].Value.X,page[i].Value.Y):"Нет точки";
        }
        private void PickReference(int i)
        {
            dynamic app=App(); dynamic doc=Document(app);
            if(draftDoc==null)
            {
                string saved=Read(doc);
                Reset((object)doc,saved,null);
            }
            CheckDraft((object)doc);
            XY? q=Pick(app,doc);
            if(q.HasValue){page[i]=q;ShowReference(i);InvalidateCalibration();SyncTimer();status.Text="Опора "+(i+1)+" установлена.";}
        }
        private void CheckDraft(object doc)
        {
            if(!ReferenceEquals(doc,draftDoc)) throw new InvalidOperationException("Документ сменился. Загрузите его привязку или начните новую.");
        }
        private static double Number(string value)
        {
            string s=value.Trim().Replace(" ","").Replace("\u00a0","").Replace("\u202f","").Replace(',','.');
            double n;
            if(!double.TryParse(s,NumberStyles.Float,Invariant,out n)||double.IsNaN(n)||double.IsInfinity(n))
                throw new FormatException("Проверьте числовые координаты всех опор.");
            return n;
        }
        private void Apply()
        {
            dynamic doc=Document(App()); CheckDraft((object)doc);
            if((string)Read(doc)!=baseline) throw new InvalidOperationException("Привязка изменилась. Загрузите её заново.");
            var p=new XY[3]; var g=new XY[3];
            for(int i=0;i<3;i++)
            {
                if(!page[i].HasValue) throw new InvalidOperationException("Поставьте все три опоры.");
                p[i]=page[i].Value;g[i]=new XY(Number(north[i].Text),Number(east[i].Text));
            }
            string encoded=new Calibration(p,g).Encode();
            dynamic props=doc.Properties;
            props[PropertyKey,PropertyId]=encoded;
            if((string)Read(doc)!=encoded) throw new InvalidOperationException("Редактор не подтвердил запись привязки.");
            baseline=encoded; confirmed=Calibration.Decode(encoded); nextViewRefresh=0; ClearResults(); SyncTimer();
            status.Text="Привязка записана в документ. Сохраните CDR (Ctrl+S).";
        }
                private void InvalidateCalibration()
        {
            if(confirmed==null)return;
            confirmed=null;cursorTag.Hide();ClearResults();
            status.Text="Опоры изменены. Запишите привязку заново.";
        }
        private void ClearResults()
        {
            list.Items.Clear();csv.Clear();resultDoc=null;resultCalibration=null;
        }
        private void Capture()
        {
            dynamic app=App();dynamic doc=Document(app);
            CheckDraft((object)doc);
            Calibration cal=confirmed;
            if(cal==null) throw new InvalidOperationException("Загрузите или запишите привязку в этой вкладке.");
            string saved=baseline;
            if((string)Read(doc)!=saved){InvalidateCalibration();throw new InvalidOperationException("Привязка в CDR изменилась. Загрузите её заново.");}
            XY? q=Pick(app,doc);
            if(!q.HasValue)return;
            if(!ReferenceEquals(cal,confirmed)||(string)Read(doc)!=saved){InvalidateCalibration();throw new InvalidOperationException("Привязка сменилась. Загрузите её заново.");}
            XY grid=cal.Map(q.Value);
            if(!ReferenceEquals(resultDoc,(object)doc)||resultCalibration!=saved)
            {ClearResults();resultDoc=(object)doc;resultCalibration=saved;}
            int n=list.Items.Count+1;
            list.Items.Add(string.Format(CultureInfo.CurrentCulture,"{0}. X {1:0.00}   Y {2:0.00}",n,grid.X,grid.Y));
            csv.AppendFormat(Invariant,"{0};{1:0.00};{2:0.00}\r\n",n,grid.X,grid.Y);
            list.ScrollIntoView(list.Items[list.Items.Count-1]);
            status.Text="Точка снята. Координаты ГК-42 в метрах.";
        }
    }
}





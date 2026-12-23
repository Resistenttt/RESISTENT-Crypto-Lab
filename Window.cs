using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Globalization;
using Path=System.IO.Path;
using File=System.IO.File;
using Forms=System.Windows.Forms;
partial class Lab:Window{
 [DllImport("user32.dll")]static extern bool SetWindowDisplayAffinity(IntPtr h,uint v);
 static bool test=Environment.GetCommandLineArgs().Contains("--test");
 static string folder=test?Path.Combine(Bridge.Root,"qa"):Environment.GetEnvironmentVariable("RCL_PORTABLE")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RESISTENT","CryptoLab11");
 string store=Path.Combine(folder,"session.json");
 [STAThread]static void Main(){
  using(var mutex=new Mutex(false,"Local\\ResistentCL11"+(test?"QA":""))){
   try{if(!mutex.WaitOne(0)){MessageBox.Show("Уже запущено / Already running");return;}}catch(AbandonedMutexException){}
   new Application().Run(new Lab());
  }
 }
 State s=new State();
 Engine eng=new Engine();
 Bridge bridge=new Bridge();
 Forms.NotifyIcon tray=new Forms.NotifyIcon();
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
 Stopwatch clock=Stopwatch.StartNew();
 Process proc=Process.GetCurrentProcess();
 double previous,cpuLast,cpu,ram;
 List<double> use=new List<double>(),mem=new List<double>();
 ScrollViewer scroll; StackPanel content,side;
 TextBlock bottom,health,notice;
 string message="";
 Brush bg,ink,muted,emerald,soft,card,edge,orange;
 int page,epoch;
 bool paused,done,closed;
 string T(string ru,string en){return s.EN?en:ru;}
 string[] menu{get{return s.EN?"Dashboard|Wallet Studio|Explorer|Portfolio|Monitor|Crypto Engine|Probability|System|Settings|Experiment".Split('|'):"Обзор|Кошельки|Обозреватель|Портфель|Мониторинг|Криптография|Вероятность|Система|Настройки|Эксперимент".Split('|');}}
 public Lab(){
  Title="RESISTENT Crypto Lab   /   1.1";Width=Math.Min(1250,SystemParameters.WorkArea.Width);Height=Math.Min(800,SystemParameters.WorkArea.Height);
  MinWidth=870;MinHeight=570;WindowStartupLocation=WindowStartupLocation.CenterScreen;WindowStyle=WindowStyle.None;
  System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0)});
  FontFamily=new FontFamily("Segoe UI");
  try{System.IO.Directory.CreateDirectory(folder);if(!test&&File.Exists(store))s=State.Read(store);}catch{store+=".recovered";message="Сбой чтения • Recovery mode";}
  tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ResourceAssembly.Location);
  tray.Click+=(sender,e)=>{WindowState=WindowState.Normal;Activate();Go(4);};
  KeyDown+=(o,e)=>{if(e.Key==Key.Escape)Clear();};
  Deactivated+=(o,e)=>Clear();
  Closing+=(o,e)=>{closed=true;timer.Stop();StopTrial();if(eng.Running||paused)Finish();Clear();Save();tray.Dispose();bridge.Dispose();};
  LoadTrial();page=9;Build();timer.Tick+=(o,e)=>Tick();timer.Start();if(test)Loaded+=async(o,e)=>await QA();
 }
 void Save(){try{s.Save(store);}catch{Say(T("Ошибка сохранения","Save failed"));}}
 void Say(string m){message=m;if(notice!=null)notice.Text=m;}
 static SolidColorBrush C(string h){var b=(SolidColorBrush)new BrushConverter().ConvertFromString("#"+h);b.Freeze();return b;}
 static TItem Add<TItem>(Panel p,TItem c)where TItem:UIElement{p.Children.Add(c);return c;}
 StackPanel Row(Panel p,int top=0){return Add(p,new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,top,0,0)});}
 TextBlock Txt(Panel p,string str,double size=15,Brush color=null,bool bold=false,int top=0,double width=0){
  var x=Add(p,new TextBlock{Text=str,FontSize=size,Foreground=color??ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
  Margin=new Thickness(0,top,0,0),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis});
  if(width>0)x.Width=width;return x;
 }
 void Desc(Panel p,string text,int top=8){var x=Txt(p,text,14,muted,false,top);x.TextWrapping=TextWrapping.Wrap;}
 StackPanel Box(Panel p,double w=938,int height=0,int pad=20){
  var x=new StackPanel();
  var b=Add(p,new Border{CornerRadius=new CornerRadius(17),Width=w,Background=card,BorderBrush=edge,BorderThickness=new Thickness(1),Padding=new Thickness(pad),Child=x,Margin=new Thickness(0,0,14,14),HorizontalAlignment=HorizontalAlignment.Left});
  if(height>0)b.Height=height;return x;
 }
 static ControlTemplate template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
 <Border CornerRadius='10' Background='{TemplateBinding Background}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center' Margin='{TemplateBinding Padding}'/></Border>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='0.75'/></Trigger>
 <Trigger Property='IsPressed' Value='True'><Setter Property='Opacity' Value='0.55'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.38'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 Button B(Panel p,string label,double width,Action click,bool primary=false,bool enabled=true,int height=40){
  var b=Add(p,new Button{Content=label,Width=width,Height=height,Template=template,Cursor=Cursors.Hand,IsEnabled=enabled,
  Background=primary?C("50E4B0"):soft,Foreground=primary?C("06281E"):ink,FontWeight=FontWeights.SemiBold,FontSize=14,
  Margin=new Thickness(0,0,8,0),Padding=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Left});
  b.Click+=(o,e)=>click();return b;
 }
 void Go(int i){Clear();page=i;Say("");Build();}
 void Zoom(){WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
 void Build(){
  if(closed)return;
  epoch++;if(secret!=null)Erase();
  bool l=s.Light;
  bg=C(l?"EFF4F6":"0D1116");ink=C(l?"102632":"F2F7FC");muted=C(l?"526575":"9FADBD");emerald=C(l?"007653":"53E5B5");orange=C(l?"9E541D":"FFBE7C");edge=C(l?"D7E4EA":"2A343C");soft=C(l?"E0EBEF":"28323D");
  card=new LinearGradientBrush(C(l?"FCFFFFFF":"EF1D262F").Color,C(l?"F7F9FCFF":"E6151B22").Color,58);
  Background=bg;
  var root=new StackPanel{Width=1220,Height=770,Background=new LinearGradientBrush(C(l?"EFF8F6":"102520").Color,bg.GetValue(SolidColorBrush.ColorProperty) is Color?((SolidColorBrush)bg).Color:Colors.Black,30){GradientStops=new GradientStopCollection{new GradientStop(C(l?"DEF4F0":"10251F").Color,0),new GradientStop(((SolidColorBrush)bg).Color,.34)}}};
  Content=new Viewbox{Child=root};
  var top=Row(root);top.Height=69;top.Background=Brushes.Transparent;
  top.MouseLeftButtonDown+=(o,e)=>{if(e.ClickCount==2)Zoom();else if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
  Txt(top,"  ◈",34,emerald,true,0,65);Txt(top,"RESISTENT",20,ink,true,0,127);Txt(top,"Crypto Lab",16,muted,false,0,402);
  health=Txt(top,"",14,muted,false,0,290);
  B(top,s.EN?"RU":"EN",56,()=>{s.EN=!s.EN;Save();Build();});
  B(top,l?"☾":"☼",56,()=>{s.Light=!s.Light;Save();Build();});B(top,"−",50,()=>WindowState=WindowState.Minimized);B(top,"□",50,Zoom);B(top,"×",50,Close);
  var main=Row(root);
  side=Add(main,new StackPanel{Width=227,Margin=new Thickness(21,12,0,0)});
  string[] glyph={"\uE80F","\uE8C7","\uE721","\uE9D2","\uEA8F","\uE950","\uE9D9","\uE7F4","\uE713","\uE9F9"};
  foreach(int j in new[]{0,1,2,3,4,9,5,6,7,8}){
   int i=j;if(j==0||j==9||j==8)Txt(side,j==0?T("РАБОЧАЯ ОБЛАСТЬ","WORKSPACE"):j==9?T("ИССЛЕДОВАНИЯ","RESEARCH"):T("ПАРАМЕТРЫ","PREFERENCES"),11,muted,true,j==0?0:16).Height=27;
   var b=B(side,"",205,()=>Go(i),j==page,true,41);b.Margin=new Thickness(0,0,0,4);b.HorizontalContentAlignment=HorizontalAlignment.Left;
   if(page!=j)b.Background=Brushes.Transparent;
   var row=new StackPanel{Orientation=Orientation.Horizontal};
   Txt(row,glyph[j],17,b.Foreground,false,0,34).FontFamily=new FontFamily("Segoe MDL2 Assets");
   Txt(row,menu[j],15,b.Foreground,true);b.Padding=new Thickness(14,0,0,0);b.Content=row;
  }
  bottom=Txt(side,"",13,emerald,true,17);Txt(side,"WINDOWS x64    /    1.1",11,muted,true,10);
  var center=Add(main,new StackPanel{Width=968});
  var title=Row(center,4);Txt(title,menu[page],31,ink,true,0,384);notice=Txt(title,message,14,orange,false,0,554);
  Txt(center,new[]{"DASHBOARD","WALLET STUDIO","BLOCKCHAIN EXPLORER","PORTFOLIO","MONITOR","CRYPTO ENGINE","PROBABILITY ENGINE","SYSTEM PERFORMANCE","SETTINGS","LOCAL SIMULATION"}[page],11,emerald,true,3).Margin=new Thickness(0,3,0,17);
  content=new StackPanel{Width=952};
  scroll=Add(center,new ScrollViewer{Content=content,Height=607,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalContentAlignment=HorizontalAlignment.Left});
  var style=new Style(typeof(System.Windows.Controls.Primitives.ScrollBar));
  style.Setters.Add(new Setter(WidthProperty,9.0));
  style.Setters.Add(new Setter(TemplateProperty,(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#788695' CornerRadius='4'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate>")));
  scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),style);
  new Action[]{Dashboard,Wallet,Explorer,Portfolio,MonitorPage,Benchmark,ProbabilityPage,SystemPage,Settings,ExperimentPage}[page]();
  center.BeginAnimation(OpacityProperty,new DoubleAnimation(.65,1,TimeSpan.FromMilliseconds(180)));UpdateView();
 }
 TextBlock Metric(Panel p,string title,string value,int width=224,Brush color=null){
  var c=Box(p,width,105,17);Txt(c,title,14,muted);return Txt(c,value,24,color??ink,true,9,width-37);
 }
 Canvas Graph(Panel p,double w,int h){
  return Add(p,new Canvas{Width=w,Height=h,Margin=new Thickness(0,14,0,5),ClipToBounds=true,HorizontalAlignment=HorizontalAlignment.Left});
 }
 void Draw(Canvas c,List<double> list,double max=0){
  c.Children.Clear();var w=c.Width;var h=c.Height;
  for(int i=0;i<5;i++)Add(c,new Line{X1=0,X2=w,Y1=(h-1)*i/4,Y2=(h-1)*i/4,Stroke=edge});
  if(list.Count==0)return;
  if(max<=0)max=Math.Max(1,list.Max());
  var line=new Polyline{Stroke=emerald,StrokeThickness=2.3,StrokeLineJoin=PenLineJoin.Round};
  var fill=new Polygon{Fill=new LinearGradientBrush(((SolidColorBrush)emerald).Color,Colors.Transparent,90),Opacity=.29};
  for(int i=0;i<list.Count;i++){
   var pt=new Point(i*w/Math.Max(12,list.Count-1),h-4-list[i]/max*(h-11));
   if(i==0)fill.Points.Add(new Point(pt.X,h));line.Points.Add(pt);fill.Points.Add(pt);
  }
  fill.Points.Add(new Point(line.Points.Last().X,h));Add(c,fill);Add(c,line);
 }
 void Tick(){
  var now=clock.Elapsed.TotalSeconds;proc.Refresh();double t=proc.TotalProcessorTime.TotalSeconds;
  cpu=Math.Max(0,Math.Min(100,(t-cpuLast)/Math.Max(.001,now-previous)/Environment.ProcessorCount*100));cpuLast=t;previous=now;ram=proc.WorkingSet64/1048576d;
  use.Add(cpu);mem.Add(ram);if(use.Count>120){use.RemoveAt(0);mem.RemoveAt(0);}
  if(eng.Running||eng.Failed&&!done){eng.Tick();if(eng.R.Seconds>=eng.Duration||eng.Failed)Finish();}
  if(secret!=null&&DateTime.UtcNow>=expires)Clear();
  TrialTick();UpdateView();if(s.Monitor&&!refreshing&&s.Watch.Count>0&&DateTime.UtcNow>=due)RefreshAll();
 }
 async Task QA(){
  try{
   await TrialQA();for(int i=0;i<10;i++){
    page=i;s.Light=i==8;s.EN=i==8;Build();await Task.Delay(350);
    if(i==5){eng.Threads=Engine.Limit;eng.Duty=100;Start();await Task.Delay(4100);File.AppendAllText("qa.txt","ticks "+eng.R.Curve.Count+" ops "+eng.R.Count+" ram "+ram+"\n");}
    UpdateLayout();var bmp=new RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);
    bmp.Render(this);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
    using(var f=File.Create("p"+i+".png"))png.Save(f);
    if(i==5)Finish();
   }
   File.AppendAllText("qa.txt","OK\n");
  }catch(Exception e){File.AppendAllText("qa.txt",e.ToString());}
  Close();
 }
}



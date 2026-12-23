using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
partial class Lab{
 TextBlock count,average,peak,rate,elapsed,entropy,processor,memory,current;
 Canvas speedGraph,cpuGraph,memGraph;
 int bits=128,period=1;
 Result Latest(){return eng.R.Count>0?eng.R:s.Tests.FirstOrDefault();}
 void Dashboard(){
  var r=Row(content);
  Metric(r,T("Оценка в USD","Value in USD"),Total(),258,emerald);
  Metric(r,T("Адреса","Addresses"),s.Watch.Count.ToString(),196);
  Metric(r,T("Тесты скорости","Benchmarks"),s.Tests.Count.ToString(),224);
  Metric(r,T("Сети","Networks"),"8   /   mainnet",218);
  r=Row(content);var left=Box(r,580,284);var right=Box(r,344,284);
  Txt(left,T("Скорость вычислений","Throughput"),18,ink,true);
  current=Txt(left,"",28,emerald,true,9);speedGraph=Graph(left,533,127);
  Txt(left,T("Последний тест   /   операций в секунду","Latest test   /   operations per second"),13,muted);
  Txt(right,T("Быстрый доступ","Quick access"),18,ink,true);
  foreach(var i in new[]{9,1,2,5}){int k=i;B(Row(right,15),menu[i]+"     →",300,()=>Go(k),i==9);}
  var bottomBox=Box(content,938,152);
  var title=Row(bottomBox);Txt(title,T("Обзор активов","Assets overview"),18,ink,true,0,660);
  B(title,T("Открыть портфель","Open portfolio"),220,()=>Go(3),false,true,34);
  if(s.Watch.Count==0){
   Desc(bottomBox,T("Портфель пуст. Проверьте публичный адрес в обозревателе и добавьте его в список наблюдения.","Your portfolio is empty. Look up a public address in Explorer and add it to the watchlist."),17);
   Desc(bottomBox,T("Без сохранённых адресов мониторинг не выполняет запросов.","Monitoring sends no requests without saved addresses."));
  }else foreach(var a in s.Watch.Take(2))Txt(bottomBox,a.k+"     "+Short(a.a)+"       "+a.balance+"     "+Usd(a)+"    ·    "+Date(a.stamp),15,muted,false,8);
 }
 void Option(Panel parent,string title,string val,int w,Action<int> change,bool enable=true){
  var col=Add(parent,new StackPanel{Width=w});
  Txt(col,title,14,muted);var r=Row(col,8);B(r,"−",34,()=>{change(-1);Build();},false,enable,33);
  Txt(r,val,16,ink,true,0,w-100).TextAlignment=TextAlignment.Center;B(r,"+",34,()=>{change(1);Build();},false,enable,33);
 }
 void Start(){done=false;eng.Start(paused);paused=false;Build();}
 void Finish(){
  eng.Stop();paused=false;done=true;
  if(!eng.Failed&&eng.R.Count>0){s.Tests.Insert(0,eng.R);if(s.Tests.Count>60)s.Tests.RemoveAt(60);Save();}
  if(eng.Failed)Say(T("Ошибка вычислений","Computation failed"));
  if(!closed&&(page==5||page==0||page==6))Build();
 }
 void Benchmark(){
  var r=Row(content);
  count=Metric(r,T("Операции","Operations"),"",254);average=Metric(r,T("Средняя / с","Average / s"),"",217);
  peak=Metric(r,T("Пик / с","Peak / s"),"",217,emerald);elapsed=Metric(r,T("Время","Elapsed"),"",208);
  var c=Box(content,938,222,17);r=Row(c);
  rate=Txt(r,"",25,emerald,true,0,394);entropy=Txt(r,"",14,muted,false,0,500);
  speedGraph=Graph(c,898,139);
  bool ok=!eng.Running&&!paused;
  c=Box(content,938,211,16);r=Row(c);
  for(int i=0;i<4;i++){int j=i;B(r,Engine.Names[j],186,()=>{eng.Algo=j;Build();},j==eng.Algo,ok,34);}
  r=Row(c,10);
  Option(r,T("Потоки","Workers"),eng.Threads.ToString(),245,d=>eng.Threads=Math.Min(Engine.Limit,Math.Max(1,eng.Threads+d)),ok);
  Option(r,T("Нагрузка","Duty"),eng.Duty+" %",260,d=>eng.Duty=Math.Min(100,Math.Max(5,eng.Duty+d*5)),ok);
  int[] lengths={10,30,60,120,300,600,1800,3600,14400,43200};
  Option(r,T("Длительность","Duration"),eng.Duration+T(" с"," s"),300,d=>eng.Duration=lengths[Math.Max(0,Math.Min(lengths.Length-1,Array.IndexOf(lengths,eng.Duration)+d))],ok);
  r=Row(c,15);
  B(r,paused?T("Продолжить","Resume"):T("Запуск","Start"),207,Start,true,!eng.Running);
  B(r,T("Пауза","Pause"),162,()=>{eng.Stop();paused=true;Build();},false,eng.Running);
  B(r,T("Стоп","Stop"),162,Finish,false,eng.Running||paused);
  B(r,T("Сравнить тесты  ↓","Compare tests  ↓"),204,()=>{scroll.ScrollToVerticalOffset(565);});
  history=Box(content);Txt(history,T("История  /  блок 64 байта","History  /  64-byte blocks"),18,ink,true);
  Desc(history,T("Сравнивайте прогоны с одинаковой нагрузкой и числом потоков. H — выборочная энтропия байта, не доказательство случайности.","Compare runs at equal duty and thread count. H is sample entropy per byte, not proof of randomness."));
  double max=s.Tests.Count==0?1:s.Tests.Max(t=>t.Mean);
  foreach(var t in s.Tests){
   var line=Row(history,12);Txt(line,t.Date,14,muted,false,0,155);Txt(line,t.Algorithm,15,ink,true,0,157);
   Txt(line,t.Threads+" × "+t.Duty+" %",14,muted,false,0,104);Txt(line,t.Mean.ToString("N0")+" / s",15,emerald,true,0,152);
   Bar(line,165,t.Mean/max);Txt(line,t.Entropy>0?"  H "+t.Entropy.ToString("F5"):"",13,muted);
  }
 }
 StackPanel history;
 void Bar(Panel p,int w,double fraction){
  var b=Add(p,new Border{Background=soft,Width=w,Height=9,CornerRadius=new CornerRadius(5)});
  b.Child=new Border{Width=Math.Max(1,Math.Min(w,w*fraction)),HorizontalAlignment=HorizontalAlignment.Left,Background=emerald,CornerRadius=new CornerRadius(5)};
 }
 void ProbabilityPage(){
  var c=Box(content);var r=Row(c);
  Option(r,T("Энтропия","Entropy"),bits+" bit",260,d=>bits=Math.Max(128,Math.Min(256,bits+32*d)));
  int[] days={1,7,30,365,3650,36500};
  Option(r,T("Период","Period"),period+T(" дн."," days"),268,d=>period=days[Math.Max(0,Math.Min(days.Length-1,Array.IndexOf(days,period)+d))]);
  var t=s.Tests.FirstOrDefault();var col=Add(r,new StackPanel());
  Txt(col,T("Сценарная скорость","Scenario rate"),14,muted);
  Txt(col,t==null?T("Сначала завершите тест","Complete a test first"):t.Algorithm+"   "+t.Mean.ToString("N0")+" / s",18,emerald,true,10);
  Txt(c,T("Допустимых фраз","Valid phrases")+"  ·  "+(bits/32*3)+T(" слов"," words"),14,muted,false,22);
  Txt(c,Probability.Space(bits).ToString(),16,ink,true,5).FontFamily=new FontFamily("Consolas");
  r=Row(content);
  Metric(r,T("Одно испытание","Single draw"),Math.Pow(2,-bits).ToString("E6"),462);
  Metric(r,T("Хотя бы одно совпадение за период","At least one match over the period"),t==null?"—":"≈ "+Probability.Chance(bits,t.Mean,period*86400d).ToString("E6"),462,emerald);
  c=Box(content);Txt(c,T("Размер пространства   /   логарифмическая шкала","Search space   /   logarithmic scale"),17,ink,true);
  for(int i=128;i<=256;i+=32){r=Row(c,11);Txt(r,i+" bit",15,i==bits?emerald:muted,true,0,92);Bar(r,528,i/256d);Txt(r,"      "+Math.Pow(2,i).ToString("E4"),15,ink);}
  Desc(c,T("Одна заданная фраза, независимые равномерные попытки. P = 1 − (1 − 2⁻ᵇ)ⁿ. Для малых P показано приближение n / 2ᵇ. Скорость последнего теста условно принята за число попыток в секунду. Реальная проверка кошельков здесь не выполняется.","One fixed phrase, independent uniform draws. P = 1 − (1 − 2⁻ᵇ)ⁿ. Small P uses n / 2ᵇ. The last test rate is a hypothetical draw rate. This does not measure wallet searches."),17);
 }
 void SystemPage(){
  var r=Row(content);processor=Metric(r,T("ЦП процесса","Process CPU"),"",300,emerald);
  memory=Metric(r,T("Память процесса","Working set"),"",310);Metric(r,T("Логические процессоры","Logical processors"),Environment.ProcessorCount.ToString(),300);
  var c=Box(content);Txt(c,T("ЦП  /  0–100 %","CPU  /  0–100%"),17,ink,true);cpuGraph=Graph(c,890,115);
  c=Box(content);Txt(c,T("ОЗУ  /  МБ  ·  шкала по пику","RAM  /  MB  ·  peak scaling"),17,ink,true);memGraph=Graph(c,890,115);
  Desc(content,T("Интервал 0,5 с. Показан основной процесс с рабочими потоками, без вспомогательных процессов Node.js.","0.5 s samples. Main application and benchmark threads only, excluding Node.js helpers."));
 }
 void UpdateView(){
  health.Text=string.Format("CPU   {0:0.0}%       RAM   {1:0} MB",cpu,ram);
  bottom.Text=trialRunning?T("●  Эксперимент","●  Experiment"):eng.Running?"●  "+eng.R.Algorithm+"   × "+eng.Threads:paused?T("Ⅱ  Пауза","Ⅱ  Paused"):T("●  Готово","●  Ready");
  if(page==0){
   var t=Latest();current.Text=t==null?T("Нет измерений","No measurements"):t.Algorithm+"    "+(eng.Running?eng.Rate:t.Mean).ToString("N0")+" / s";
   Draw(speedGraph,t==null?new List<double>():t.Curve);
  }
  if(page==5){
   var t=eng.R;count.Text=t.Count.ToString("N0");average.Text=t.Mean.ToString("N0");peak.Text=t.Peak.ToString("N0");
   elapsed.Text=TimeSpan.FromSeconds(t.Seconds).ToString(@"hh\:mm\:ss");rate.Text=eng.Rate.ToString("N0")+" / s";
   entropy.Text=(t.Algorithm??Engine.Names[eng.Algo])+"   ·   64 B   ·   "+(eng.Running?eng.Threads:0)+T(" потоков"," workers")+(t.Entropy>0?"    H = "+t.Entropy.ToString("F6"):"");Draw(speedGraph,t.Curve);
  }
  if(page==7){processor.Text=cpu.ToString("F1")+" %";memory.Text=ram.ToString("N1")+" MB";Draw(cpuGraph,use,100);Draw(memGraph,mem);}
 }
}



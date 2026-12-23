using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

public class Trial {
 public int Level=1,Duty=25;
 public bool Sound=true;
 public long Count,Millis;
 public Dictionary<string,int> Targets=new Dictionary<string,int>();
 public List<long> Hits=new List<long>();
 public static readonly long[] Sizes={10000000L,1000000000L,100000000000L};
 public void Seed(){
  var random=new Random();
  var bytes=new byte[8];
  while(Targets.Count<1000){
   random.NextBytes(bytes);
   string id=((BitConverter.ToInt64(bytes,0)&long.MaxValue)%Sizes[Level]).ToString();
   if(!Targets.ContainsKey(id))Targets.Add(id,Targets.Count<200?random.Next(1,1001):0);
  }
 }
 public Dictionary<long,int> Index(){
  var map=Targets.ToDictionary(x=>long.Parse(x.Key),x=>x.Value);
  if(Level<0||Level>=Sizes.Length||Duty<5||Duty>100||Count<0||Count>Sizes[Level]||Millis<0||
    (map.Count!=0||Count!=0)&&(map.Count!=1000||map.Count(x=>x.Value>0)!=200)||
    map.Any(x=>x.Key<0||x.Key>=Sizes[Level]||x.Value<0||x.Value>1000)||
    !Hits.SequenceEqual(map.Keys.Where(k=>k<Count).OrderBy(k=>k)))throw new InvalidDataException();
  return map;
 }
}
partial class Lab {
 Trial trial=new Trial();
 readonly object trialLock=new object();
 volatile bool trialRunning;
 Task worker;
 long sampled,at,lastSave,lastSound=-5000;
 int seen;
 string trialFile=System.IO.Path.Combine(folder,"experiment.json");
 TextBlock checkedIds,hits,funded,balance,trialStatus,progressLabel,trialRate,historyTitle;
 StackPanel logRows;
 Button exportButton;
 Border progressFill;
 double perSecond;
 int shown=-1;
 void LoadTrial(){
  try{
   if(File.Exists(trialFile)){
    var saved=new JavaScriptSerializer().Deserialize<Trial>(File.ReadAllText(trialFile));
    saved.Index();trial=saved;
   }
  }catch{trialFile+=".recovered";Say(T("Ошибка чтения опыта. Исходный файл сохранён.","Cannot load experiment. Original file preserved."));}
  seen=trial.Hits.Count;
 }
 void SaveTrial(){
  try{
   string json;
   lock(trialLock)json=new JavaScriptSerializer().Serialize(trial);
   var tmp=trialFile+".tmp";
   File.WriteAllText(tmp,json);
   if(File.Exists(trialFile))File.Replace(tmp,trialFile,null);else File.Move(tmp,trialFile);
   lastSave=clock.ElapsedMilliseconds;
  }catch{Say(T("Не удалось сохранить эксперимент","Experiment save failed"));}
 }
 void StartTrial(){
  if(worker!=null||trial.Count>=Trial.Sizes[trial.Level])return;
  trial.Seed();
  var map=trial.Index();
  long limit=Trial.Sizes[trial.Level],cursor=trial.Count,prior=trial.Millis;
  sampled=cursor;at=clock.ElapsedMilliseconds;seen=trial.Hits.Count;
  SaveTrial();trialRunning=true;
  worker=Task.Run(()=>{
   var watch=Stopwatch.StartNew();
   var batch=new List<long>();
   while(trialRunning&&cursor<limit){
    long begin=watch.ElapsedTicks;
    do{
     long end=Math.Min(cursor+4096,limit);
     for(;cursor<end;cursor++)if(map.ContainsKey(cursor))batch.Add(cursor);
    }while(trialRunning&&cursor<limit&&(watch.ElapsedTicks-begin)*1000.0/Stopwatch.Frequency<trial.Duty*.5);
    lock(trialLock){
     trial.Hits.AddRange(batch);trial.Count=cursor;trial.Millis=prior+Math.Max(1,watch.ElapsedMilliseconds);
    }
    batch.Clear();
    if(trial.Duty<100&&cursor<limit)Thread.Sleep(Math.Max(1,50-trial.Duty/2));
   }
  });
  Build();
 }
 void StopTrial(){
  trialRunning=false;
  if(worker!=null){worker.Wait();worker=null;}
  perSecond=0;SaveTrial();
 }
 void TrialTick(){
  if(worker==null)return;
  long now=clock.ElapsedMilliseconds;
  int n;
  lock(trialLock){
   n=trial.Hits.Count;
   perSecond=(trial.Count-sampled)*1000.0/Math.Max(1,now-at);
   sampled=trial.Count;at=now;
  }
  if(n>seen&&trial.Sound&&now-lastSound>=3000){
   System.Media.SystemSounds.Asterisk.Play();lastSound=now;
  }
  seen=n;
  if(worker.IsCompleted){StopTrial();if(page==9)Build();}
  else if(now-lastSave>=5000)SaveTrial();
  if(page==9)UpdateTrial();
 }
 void ResetTrial(){
  if(trial.Count>0&&MessageBox.Show(T("Заменить текущий опыт и его историю новым?","Replace this experiment and its history?"),menu[9],MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  trial=new Trial{Level=trial.Level,Duty=trial.Duty,Sound=trial.Sound};seen=0;SaveTrial();Build();
 }
 void ExperimentPage(){
  var row=Row(content);
  checkedIds=Metric(row,T("Проверено ID","IDs checked"),"",258);
  hits=Metric(row,T("Совпадения","Matches"),"",193,emerald);
  funded=Metric(row,T("С балансом","With balance"),"",194);
  balance=Metric(row,T("Виртуальные монеты","Virtual coins"),"",251,emerald);
  var c=Box(content);
  row=Row(c);
  trialStatus=Txt(row,"",17,emerald,true,0,234);
  progressLabel=Txt(row,"",15,ink,true,0,383);
  trialRate=Txt(row,"",15,muted);
  var rail=Add(c,new Border{Background=soft,Height=7,CornerRadius=new CornerRadius(4),Margin=new Thickness(0,14,0,0)});
  rail.Child=progressFill=new Border{Background=emerald,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(4)};
  row=Row(c,15);
  Option(row,T("Диапазон ID","ID range"),(s.EN?new[]{"10 million","1 billion","100 billion"}:new[]{"10 млн","1 млрд","100 млрд"})[trial.Level],275,d=>trial.Level=Math.Max(0,Math.Min(2,trial.Level+d)),!trialRunning&&trial.Targets.Count==0);
  Option(row,T("Нагрузка одного потока","Single thread duty"),trial.Duty+" %",275,d=>trial.Duty=Math.Max(5,Math.Min(100,trial.Duty+d*5)),!trialRunning);
  var sound=Add(row,new StackPanel());
  Txt(sound,T("Уведомления","Notifications"),14,muted);
  B(Row(sound,8),trial.Sound?T("Звук включён","Sound on"):T("Без звука","Sound off"),175,()=>{trial.Sound=!trial.Sound;SaveTrial();Build();},false,true,33);
  row=Row(c,17);
  bool finished=trial.Count==Trial.Sizes[trial.Level];
  B(row,finished?T("Завершено","Complete"):trial.Count==0?T("Запуск","Start"):T("Продолжить","Resume"),232,StartTrial,true,!trialRunning&&!finished);
  B(row,T("Пауза","Pause"),168,()=>{StopTrial();Build();},false,trialRunning);
  B(row,T("Новый опыт","New experiment"),182,ResetTrial,false,!trialRunning);
  exportButton=B(row,T("История в CSV","Export history"),186,ExportTrial,false,trial.Hits.Count>0);
  Desc(c,T("1 000 случайных тестовых ID, из них 200 с виртуальными монетами. Реальных кошельков и денег здесь нет.","1,000 random test IDs, 200 with virtual coins. No real wallets or money."),13);
  c=Box(content);
  historyTitle=Txt(c,"",17,ink,true);
  logRows=Add(c,new StackPanel());shown=-1;UpdateTrial();
 }
 void UpdateTrial(){
  long count,ms;long[] ids;
  lock(trialLock){count=trial.Count;ms=trial.Millis;ids=trial.Hits.ToArray();}
  long total=Trial.Sizes[trial.Level];
  checkedIds.Text=count.ToString("N0");hits.Text=ids.Length+" / 1 000";
  trialStatus.Text=trialRunning?T("●  Поиск","●  Running"):count==total?T("✓  Завершено","✓  Complete"):count==0?T("Готово к запуску","Ready"):T("Ⅱ  Пауза","Ⅱ  Paused");
  progressFill.Width=895.0*count/total;
  progressLabel.Text=(100.0*count/total).ToString("F2")+" %     /     "+TimeSpan.FromMilliseconds(ms).ToString(@"hh\:mm\:ss\.fff");
  trialRate.Text=(trialRunning?perSecond:count*1000d/Math.Max(1,ms)).ToString("N0")+(trialRunning?T(" проверок/с"," checks/s"):T(" /с в среднем"," /s avg"));
  exportButton.IsEnabled=ids.Length>0;if(shown==ids.Length)return;
  shown=ids.Length;
  funded.Text=ids.Count(i=>trial.Targets[i.ToString()]>0)+" / 200";
  balance.Text=(ids.Sum(i=>trial.Targets[i.ToString()])/100m).ToString("N2")+" SIM";
  historyTitle.Text=T("Последние совпадения","Latest matches");
  logRows.Children.Clear();
  if(shown==0)Desc(logRows,trialRunning?T("Совпадений пока нет. Поиск продолжается.","No matches yet. Still running."):T("Нажмите «Запуск». Здесь появятся тестовые ID и их виртуальные балансы.","Press Start to see matched IDs and virtual balances."),15);
  foreach(var id in ids.Reverse().Take(5)){
   var r=Row(logRows,9);int amount=trial.Targets[id.ToString()];
   Txt(r,"SIM-"+id.ToString("D11"),15,ink,true,0,273);
   Txt(r,T("Проверка № ","Check #")+(id+1).ToString("N0"),14,muted,false,0,371);
   Txt(r,(amount/100m).ToString("F2")+" SIM",15,amount>0?emerald:muted,true);
  }
 }
 void ExportTrial(){
  var dlg=new Microsoft.Win32.SaveFileDialog{FileName="experiment.csv",Filter="CSV|*.csv"};
  if(dlg.ShowDialog()!=true)return;
  try{
   long[] ids;lock(trialLock)ids=trial.Hits.ToArray();
   File.WriteAllLines(dlg.FileName,new[]{"test_id,check_number,virtual_SIM"}.Concat(ids.Select(i=>"SIM-"+i.ToString("D11")+","+(i+1)+","+(trial.Targets[i.ToString()]/100m).ToString("F2",System.Globalization.CultureInfo.InvariantCulture))));
  }catch{Say(T("Ошибка записи CSV","CSV write failed"));}
 }
 async Task TrialQA(){
  trial=new Trial{Level=0,Duty=5,Sound=false};StartTrial();await Task.Delay(130);StopTrial();
  long old=trial.Count;trial=new Trial();LoadTrial();
  if(old<=0||old!=trial.Count||old>=Trial.Sizes[0])throw new Exception("pause");
  trial.Duty=100;StartTrial();await Task.WhenAny(worker,Task.Delay(15000));StopTrial();
  if(trial.Count!=Trial.Sizes[0]||trial.Hits.Count!=1000||trial.Index().Count!=1000)throw new Exception("coverage");
  File.AppendAllText("qa.txt","Experiment pause/resume "+old+" => "+trial.Count+"; 1000 unique matches, 200 funded\n");
 }
}


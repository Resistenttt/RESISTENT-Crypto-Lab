using System;
using Forms=System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using System.Globalization;
partial class Lab{
 int coin,walletCoin,countWords=12,purpose=84;
 Address selected;
 bool loading,generating,refreshing;
 DateTime due=DateTime.UtcNow.AddSeconds(15),expires;
 WrapPanel secret;string publicAddress="",path="";
 string input="";
 void Protect(bool on){var h=new System.Windows.Interop.WindowInteropHelper(this).Handle;if(h!=IntPtr.Zero)SetWindowDisplayAffinity(h,on?17u:0u);}
 void Erase(){epoch++;if(secret!=null)secret.Children.Clear();secret=null;Protect(false);}
 void Clear(){if(secret!=null){Erase();if(page==1&&!closed)Build();}else if(page==1)epoch++;}
 void Networks(Panel c,int index,Action<int> change){
  var row=Row(c);
  for(int j=0;j<8;j++){int i=j;B(row,State.Coins[i],103,()=>{change(i);Say("");Build();},index==j,true,37);}
 }
 void Copy(string a){try{Clipboard.SetText(a);Say(T("Скопировано","Copied"));}catch{Say(T("Буфер недоступен","Clipboard busy"));}}
 void Wallet(){
  var c=Box(content);Networks(c,walletCoin,i=>{walletCoin=i;purpose=i==0||i==5?84:44;publicAddress="";});
  var r=Row(c,16);Txt(r,T("Слов","Words"),14,muted,false,0,66);
  foreach(int n in new[]{12,15,18,21,24})B(r,n.ToString(),57,()=>{countWords=n;publicAddress="";Build();},n==countWords,true,34);
  Txt(r,"   "+State.Networks.Split('|')[walletCoin],15,ink,true,0,184);
  foreach(int n in new[]{44,49,84})B(r,"BIP "+n,88,()=>{purpose=n;publicAddress="";Build();},n==purpose,n==44||walletCoin==0||walletCoin==5,34);
  c=Box(content);r=Row(c);
  B(r,T("Создать кошелёк","Create wallet"),202,async()=>{
   if(generating)return;
   Clear();generating=true;int version=epoch;Say(T("Генерация…","Generating…"));
   try{
    var wallet=await Bridge.Generate(State.Coins[walletCoin],countWords,purpose);
    if(version!=epoch||closed||!IsActive)return;
    path=wallet.path;publicAddress=wallet.address;Build();Protect(true);secret=area;secret.Children.Clear();
    int i=0;
    foreach(var word in wallet.phrase.Split(' ')){var item=Row(secret);item.Width=148;item.Height=45;Txt(item,(++i).ToString("00")+"  ",12,muted);Txt(item,word,17,emerald,true);}
    wallet.phrase=null;expires=DateTime.UtcNow.AddSeconds(60);Say(T("Контрольная сумма верна","Checksum verified"));
   }catch{Say(T("Ошибка генерации","Generation failed"));}finally{generating=false;}
  },true);
  B(r,T("Скрыть   Esc","Hide   Esc"),156,Clear);
  Txt(r,T("  Только для тестов. Слова исчезнут через 60 секунд.","  Tests only. Words disappear after 60 seconds."),14,orange);
  area=Add(c,new WrapPanel{Width=892,Height=197,Margin=new Thickness(0,8,0,0)});
  Txt(area,T("BIP-39   /   Английский словарь   /   Локальная генерация","BIP-39   /   English wordlist   /   Local generation"),18,muted,false,71,890).TextAlignment=TextAlignment.Center;
  Txt(c,publicAddress==""?T("Публичный адрес","Public address"):path,14,muted);
  r=Row(c,4);Txt(r,publicAddress==""?"—":publicAddress,17,ink,true,0,650);
  B(r,T("Копировать адрес","Copy address"),226,()=>Copy(publicAddress),false,publicAddress!="");
  Desc(content,T("Слова не сохраняются. При смене раздела или потере фокуса фраза скрывается. Не переводите средства на тестовые адреса. Независимый аудит не проводился.","Words are not saved. Switching pages or leaving the window hides the phrase. Do not send funds to test addresses. No independent audit."));
 }
 WrapPanel area;
 string Short(string a){return a==null?"—":a.Length<21?a:a.Substring(0,10)+"…"+a.Substring(a.Length-8);}
 string Date(long n){return n<=0?"—":DateTimeOffset.FromUnixTimeMilliseconds(n).LocalDateTime.ToString("yyyy-MM-dd HH:mm");}
 long Now{get{return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}}
 double Value(Address a){
  double v,p;if(!s.Quotes.TryGetValue(a.k,out p)||!double.TryParse(a.balance,NumberStyles.Float,CultureInfo.InvariantCulture,out v))return double.NaN;
  return v*p;
 }
 string Usd(Address a){var x=Value(a);return double.IsNaN(x)?"—":"$ "+x.ToString("N2");}
 string Total(){
  if(s.Watch.Count==0||s.Watch.Any(a=>double.IsNaN(Value(a))))return "—";
  return (s.Watch.Any(a=>a.stale)||Now-s.PriceTime>900000?"~ ":"")+"$ "+s.Watch.Sum(a=>Value(a)).ToString("N2");
 }
 async Task Prices(){
  if(Now-s.PriceTime<120000)return;
  var q=await bridge.Query("prices","");
  if(q.quotes!=null){s.Quotes=q.quotes;s.PriceTime=Now;}
 }
 void Explorer(){
  var c=Box(content);Networks(c,coin,i=>{coin=i;selected=null;input="";});
  Txt(c,T("Один публичный адрес   ·   Никогда не вводите ключи или фразу","One public address   ·   Never enter keys or a phrase"),14,muted,false,14);
  var r=Row(c,9);
  var field=new TextBox{Text=input,Background=soft,Foreground=ink,CaretBrush=emerald,FontSize=16,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,ContextMenu=null,IsEnabled=!loading};
  field.TextChanged+=(o,e)=>{input=field.Text;};
  Add(r,new Border{Background=soft,CornerRadius=new CornerRadius(10),Child=field,Padding=new Thickness(12,6,12,6),Height=43,Width=662,Margin=new Thickness(0,0,12,0)});
  B(r,loading?T("Запрос…","Fetching…"):T("Проверить","Look up"),214,async()=>{
   if(loading)return;
   int i=coin;string addr=input.Trim();if(addr.Length>90||addr.Length<14||addr.Any(ch=>!char.IsLetterOrDigit(ch))){input="";selected=null;Say(T("Неверный формат","Invalid format"));Build();return;}
   selected=null;loading=true;Say("");Build();
   Address a=await bridge.Query(State.Coins[i],addr);
   if(closed)return;
   loading=false;
   if(coin==i){
    if(a.error=="invalid"){input="";Say(T("Адрес не прошёл проверку","Invalid address"));}
    else if(a.error!=null)Say(T("Ошибка сети. Баланс неизвестен.","Network error. Balance unknown."));
    else {selected=a;Say("");}
   }
   if(page==2)Build();
   if(a.error==null){await Prices();Save();if(page==2&&selected==a)Build();}
  },true,!loading,43);
  Desc(c,T("Запрос раскрывает адрес и IP публичным API. В портфель адрес попадает только по кнопке ниже.","Public APIs receive your address and IP. Saving to the watchlist is a separate action."));
  if(selected==null){c=Box(content);Txt(c,State.Networks.Split('|')[coin]+"   /   Mainnet",19,ink,true);
   Desc(c,T("Здесь появятся баланс, последние операции и доступные токены. Отсутствие данных обозначено прочерком.","Balance, recent activity and supported tokens appear here. A dash means unavailable."));
   Desc(c,"BTC   Blockstream / mempool.space      ·      LTC, DOGE   BlockCypher / Blockchair");
   Desc(c,"ETH, BNB, POL   PublicNode / Blockscout / Ethplorer / Routescan     ·     TRX   TronGrid     ·     SOL   Solana RPC");return;}
  Address a1=selected;c=Box(content);r=Row(c);Txt(r,a1.balance+" "+a1.k,23,emerald,true,0,475);Txt(r,Usd(a1),17,ink,true,0,207);
  bool watched=s.Watch.Any(v=>v.a==a1.a&&v.k==a1.k);
  B(r,watched?T("В портфеле","Saved"):T("+ В портфель","+ Watch"),197,()=>{if(s.Watch.Count<40){s.Watch.Add(a1);Save();Build();}else Say(T("До 40 адресов","40 address limit"));},false,!watched);
  Desc(c,a1.a+"   ·   "+Date(a1.stamp));
  if(a1.tokens!=null)Desc(c,T("Токены  ","Tokens  ")+(a1.tokens.Count==0?"—":string.Join("     ",a1.tokens)));
  else Desc(c,T("Токены недоступны","Token data unavailable"));
  c=Box(content);var rows=a1.rows;
  Txt(c,T("Последние операции","Recent transactions"),18,ink,true);
  if(rows==null){Desc(c,T("Источник истории недоступен","History provider unavailable"));return;}
  Desc(c,T("В выборке","Sample")+"   IN "+rows.Count(x=>x.dir=="IN")+"    OUT "+rows.Count(x=>x.dir=="OUT")+"   ·   "+T("Не определено","Unknown")+" "+rows.Count(x=>x.dir=="—")+"    ·    "+T("Последняя активность","Last activity")+"  "+Date(rows.Count==0?0:rows.Max(x=>x.time)));
  foreach(var x in rows){
   r=Row(c,10);Txt(r,Date(x.time),14,muted,false,0,175);Txt(r,x.dir,14,x.dir=="IN"?emerald:orange,true,0,70);Txt(r,Short(x.id),15,ink,false,0,245);
   Txt(r,x.amount,14,muted,false,0,250);B(r,T("Копия ID","Copy ID"),132,()=>Copy(x.id),false,true,29);
  }
 }

 async void RefreshAll(){
  if(refreshing||closed)return;
  refreshing=true;if(page==3||page==4)Build();
  try{
   foreach(var old in s.Watch.ToArray()){
    if(closed)break;
    var fresh=await bridge.Query(old.k,old.a);
    if(closed||!s.Watch.Contains(old))continue;
    var top=s.Log.FirstOrDefault();s.Update(old,fresh);
    if(top!=s.Log.FirstOrDefault()){
     try{tray.Visible=true;tray.ShowBalloonTip(5000,Title,old.k+T(" · Новая активность"," · New activity"),Forms.ToolTipIcon.Info);}catch{}
    }
   }
   if(!closed)await Prices();
  }finally{refreshing=false;due=DateTime.UtcNow.AddMinutes(s.Interval);if(!closed){Save();if(page==3||page==4||page==0)Build();}}
 }
 void Export(){
  var d=new Microsoft.Win32.SaveFileDialog{FileName="Public-analytics.json",Filter="JSON|*.json"};
  if(d.ShowDialog()==true)try{s.Save(d.FileName,true);Say(T("Экспорт готов","Export complete"));}catch{Say(T("Ошибка экспорта","Export error"));}
 }
 void Portfolio(){
  var c=Box(content);var r=Row(c);Txt(r,Total(),30,emerald,true,0,410);
  B(r,refreshing?T("Обновление…","Updating…"):T("Обновить","Refresh"),145,RefreshAll,true,!refreshing&&s.Watch.Count>0);
  B(r,T("Добавить","Add address"),144,()=>Go(2));B(r,"JSON ↓",126,Export);
  Desc(c,T("Сумма по нативным монетам. Котировки USD","Native assets only. USD quotes")+"   ·   "+Date(s.PriceTime));
  Desc(c,T("Снимки на момент проверки. Сбой обновления сохраняет прошлое значение с отметкой.","Snapshots at last check. Failed refreshes keep the previous value with a warning."));
  if(!s.Watch.Any())Desc(content,T("Нет сохранённых адресов.","No saved addresses."));
  foreach(var a in s.Watch){
   c=Box(content,938,0,14);r=Row(c);Txt(r,a.k,17,emerald,true,0,68);Txt(r,Short(a.a),14,ink,false,0,214);Txt(r,a.balance,15,ink,true,0,231);Txt(r,Usd(a),15,muted,true,0,161);
   B(r,T("Детали","Details"),125,()=>{selected=a;coin=Array.IndexOf(State.Coins,a.k);input=a.a;Go(2);},false,true,32);
   B(r,"×",48,()=>{if(MessageBox.Show(T("Убрать адрес и записи мониторинга?","Remove address and related events?"),Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){s.Watch.Remove(a);s.Log.RemoveAll(x=>x.address==a.a&&x.coin==a.k);Save();Build();}},false,!refreshing,32);
   Txt(c,(a.stale?T("Сбой обновления • ","Update failed • "):"")+Date(a.stamp)+"     "+(s.Quotes.ContainsKey(a.k)?"$ "+s.Quotes[a.k].ToString("G7"):"—"),13,a.stale?orange:muted,false,5);
  }
 }
 void MonitorPage(){
  var c=Box(content);var r=Row(c);
  Option(r,T("Интервал","Interval"),s.Interval+T(" мин"," min"),270,d=>{s.Interval=Math.Max(2,Math.Min(60,s.Interval+d));Save();});
  B(r,s.Monitor?T("Выключить","Turn off"):T("Включить","Enable"),173,()=>{s.Monitor=!s.Monitor;due=DateTime.UtcNow;Save();Build();},!s.Monitor);
  B(r,refreshing?T("Проверка…","Checking…"):T("Проверить","Check now"),174,RefreshAll,false,!refreshing&&s.Watch.Count>0);
  B(r,"JSON ↓",138,Export);
  Desc(c,(s.Monitor?T("Включён","Enabled"):T("Выключен","Disabled"))+"   ·   "+T("Работает при открытом приложении. Интервал отсчитывается после завершения проверки.","Runs while the app is open. The interval starts after the last check."),18);
  Desc(c,T("Уведомления о смене баланса или новой последней операции. При недоступной истории отслеживается только баланс.","Alerts on balance changes or a new latest transaction. Only balance changes are tracked when history is unavailable."));
  Txt(content,T("События","Events"),19,ink,true);
  if(s.Log.Count==0)Desc(content,T("Изменения пока не обнаружены.","No changes detected yet."));
  foreach(var a in s.Log){c=Box(content,938,0,14);Txt(c,Date(a.stamp)+"     "+a.coin+"     "+Short(a.address)+"     "+a.oldValue+"  →  "+a.newValue,15,ink,true);if(a.tx!=null)Desc(c,a.tx);}
 }
 void Settings(){
  var c=Box(content);Txt(c,T("Оформление","Appearance"),18,ink,true);var r=Row(c,17);
  B(r,T("Тёмная","Dark"),166,()=>{s.Light=false;Save();Build();},!s.Light);B(r,T("Светлая","Light"),166,()=>{s.Light=true;Save();Build();},s.Light);
  B(r,"Русский",160,()=>{s.EN=false;Save();Build();},!s.EN);B(r,"English",160,()=>{s.EN=true;Save();Build();},s.EN);
  c=Box(content);Txt(c,T("Данные на этом компьютере","Local data"),18,ink,true);
  Desc(c,T("Публичные адреса из портфеля, события, котировки и тесты хранятся локально. Фразы и приватные ключи в файл не записываются.","Watchlist, events, quotes and tests are saved locally. No phrase or private key is written to the file."));
  Desc(c,store);B(Row(c,15),T("Экспорт аналитики","Export analytics"),221,Export);
  c=Box(content);Txt(c,T("Ограничения","Limitations"),18,ink,true);
  Desc(c,T("Запросы к бесплатным API могут быть ограничены. Операции показаны по выборке. Данные токенов не подтверждают их подлинность. Проверяйте адрес контракта.","Free APIs can be rate limited. Transactions are sampled. Token metadata does not prove authenticity. Verify contract addresses."));
  Desc(c,T("Ключи не импортируются. Переводы и подписание недоступны. Приложение не проходило независимый аудит.","No key import, signing or transfers. This software has not been independently audited."));
 }
}



using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Text;
using System.Globalization;
public class Tx{
 public string id,dir,amount;public long time;
}
public class Address{
 public string k,a,balance,error;
 public long stamp;
 public List<Tx> rows;
 public List<string> tokens;
 public Dictionary<string,double> quotes;
 public bool stale;
}
public class Studio{public string address,path,phrase;}
public class Activity{public string coin,address,oldValue,newValue,tx;public long stamp;}
public class State{
 public bool Light,EN,Monitor;
 public int Interval=5;
 public List<Result> Tests=new List<Result>();
 public List<Address> Watch=new List<Address>();
 public List<Activity> Log=new List<Activity>();
 public Dictionary<string,double> Quotes=new Dictionary<string,double>();
 public long PriceTime;
 public static readonly string[] Coins={"BTC","ETH","SOL","TRX","BNB","LTC","POL","DOGE"};
 public const string Networks="Bitcoin|Ethereum|Solana|TRON|BNB Smart Chain|Litecoin|Polygon|Dogecoin";
 public void Update(Address old,Address fresh){
  if(fresh.error!=null||fresh.balance==null){old.stale=true;return;}
  bool moved=fresh.rows!=null&&old.rows!=null&&fresh.rows.Count>0&&!old.rows.Any(t=>t.id==fresh.rows[0].id);
  if(old.balance!=fresh.balance||moved){
   Log.Insert(0,new Activity{coin=old.k,address=old.a,oldValue=old.balance,newValue=fresh.balance,stamp=fresh.stamp,tx=moved?fresh.rows[0].id:null});
   if(Log.Count>100)Log.RemoveAt(100);
  }
  int i=Watch.IndexOf(old);if(i>=0)Watch[i]=fresh;
 }
 public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=8000000};}
 public void Save(string file,bool export=false){
  var j=Json();
  string text=export?j.Serialize(new{Watch,Log,Quotes,PriceTime}):j.Serialize(this);
  File.WriteAllText(file+".new",text);
  if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);
 }
 public static State Read(string file){
  var s=Json().Deserialize<State>(File.ReadAllText(file));
  if(s.Watch.Count>40||s.Watch.Any(x=>!Coins.Contains(x.k)||x.a==null||x.a.Length>90||x.a.Any(c=>!char.IsLetterOrDigit(c))||x.balance==null)||s.Interval<2||s.Tests.Count>80||s.Log==null||s.Quotes==null)throw new InvalidDataException();
  return s;
 }
}
class Bridge:IDisposable{
 public static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 static Process Launch(string args){
  var p=new ProcessStartInfo(Path.Combine(Root,"node.exe"),args){WorkingDirectory=Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
  foreach(string key in p.EnvironmentVariables.Keys.Cast<string>().ToArray())if(key.StartsWith("NODE_",StringComparison.OrdinalIgnoreCase)||key=="SSLKEYLOGFILE"||key=="OPENSSL_CONF")p.EnvironmentVariables.Remove(key);
  return Process.Start(p);
 }
 public static async Task<Studio> Generate(string k,int count,int purpose){
  if(!State.Coins.Contains(k)||count<12||count>24||count%3!=0||!new[]{44,49,84}.Contains(purpose))throw new ArgumentException();
  using(var p=Launch("--permission studio.mjs "+k+" "+count+" "+purpose)){
   p.StandardInput.Close();
   var task=p.StandardOutput.ReadToEndAsync();
   if(await Task.WhenAny(task,Task.Delay(15000))!=task){p.Kill();throw new TimeoutException();}
   var w=State.Json().Deserialize<Studio>(await task);
   if(w==null||w.phrase.Split(' ').Length!=count||string.IsNullOrEmpty(w.address))throw new InvalidDataException();
   return w;
  }
 }
 Process worker;
 readonly SemaphoreSlim mutex=new SemaphoreSlim(1);
 bool disposed;
 public async Task<Address> Query(string coin,string address){
  if(coin!="prices"&&(!State.Coins.Contains(coin)||address==null||address.Length<14||address.Length>90||address.Any(c=>!((c>='0'&&c<='9')||(c>='a'&&c<='z')||(c>='A'&&c<='Z')))))return new Address{error="invalid"};
  await mutex.WaitAsync().ConfigureAwait(false);
  try{
   if(disposed)throw new ObjectDisposedException("Bridge");
   if(worker==null||worker.HasExited)worker=Launch("bridge.mjs");
   await worker.StandardInput.WriteLineAsync(coin=="prices"?coin:coin+" "+address).ConfigureAwait(false);
   var reply=worker.StandardOutput.ReadLineAsync();
   if(await Task.WhenAny(reply,Task.Delay(90000)).ConfigureAwait(false)!=reply)throw new TimeoutException();
   var a=State.Json().Deserialize<Address>(await reply.ConfigureAwait(false));
   if(a==null||a.error==null&&(coin=="prices"?a.quotes==null:a.a!=address||a.k!=coin||a.balance==null))throw new InvalidDataException();
   return a;
  }catch{End();return new Address{error="network"};}
  finally{mutex.Release();}
 }
 void End(){try{if(worker!=null&&!worker.HasExited)worker.Kill();}catch{}worker=null;}
 public void Dispose(){disposed=true;End();}
}

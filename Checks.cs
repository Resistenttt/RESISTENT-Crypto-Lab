using System;
using System.IO;
using System.Threading;
using System.Linq;
class Checks{
 static void Assert(bool b){if(!b)throw new Exception("Test failed");}
 static int Main(string[] args){
 try{
 using(var b=new Bridge()){
 if(args.Contains("online")){
 foreach(var pair in new[]{"BTC 1BoatSLRHtKNngkdXEeobR76b53LETtpyT","BNB 0x000000000000000000000000000000000000dead","prices -"}){
 var p=pair.Split(' ');var x=b.Query(p[0],p[1]).Result;
 Console.WriteLine(p[0]+" "+(x.error??x.balance??x.quotes.Count.ToString()));Assert(x.error==null);
 }
 return 0;
 }
 var s=new State();
 foreach(var k in State.Coins){
 var r=Bridge.Generate(k,12,k=="BTC"?84:44).Result;
 Assert(r.phrase.Split(' ').Length==12&&r.address.Length>20);
 Assert(b.Query(k,r.phrase).Result.error=="invalid");
 }
 Assert(b.Query("BTC","aaaaaaaaaaaaaaaaaaaaaaaaaaa").Result.error=="invalid");
 Console.WriteLine("Studio IPC 8/8; invalid input rejected");
 var a=new Address{k="BTC",a="1BoatSLRHtKNngkdXEeobR76b53LETtpyT",balance="2"};
 s.Watch.Add(a);s.Update(a,new Address{error="network"});Assert(a.stale&&a.balance=="2");
 var d=new Address{k="BTC",a=a.a,balance="3"};s.Update(a,d);Assert(s.Log.Count==1&&!s.Watch[0].stale);
 var e=new Engine{Threads=2};
 e.Start(false);Thread.Sleep(400);e.Stop();long n=e.R.Count;Thread.Sleep(100);Assert(n>0&&e.R.Count==n);
 e.Start(true);Thread.Sleep(300);e.Stop();Assert(e.R.Count>n);
 s.Tests.Add(e.R);
 var file=Path.GetTempFileName();
 try{
 s.Save(file);var t=State.Read(file);Assert(t.Tests[0].Count==e.R.Count&&t.Watch[0].balance=="3"&&t.Log.Count==1);
 s.Save(file,true);var text=File.ReadAllText(file);Assert(!text.Contains("phrase")&&!text.Contains("Tests")&&!text.Contains("private"));
 }finally{File.Delete(file);}
 Assert(Probability.Space(256).ToString()=="115792089237316195423570985008687907853269984665640564039457584007913129639936");
 Assert(Math.Abs(Probability.Chance(128,1,1)-2.938735877055719e-39)<1e-52);
 Console.WriteLine("Pause/resume, storage, change detection, export and probability OK");
 }
 return 0;
 }catch(Exception e){Console.WriteLine(e.GetType()+" "+e.StackTrace);return 1;}
 }
}

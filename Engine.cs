using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Numerics;
using System.Linq;

public class Result{
 public string Algorithm,Date;
 public int Threads,Duty;
 public long Count;
 public double Seconds,Peak,Entropy;
 public List<double> Curve=new List<double>();
 public double Mean{get{return Seconds>0?Count/Seconds:0;}}
}
class Engine{
 public static readonly string[] Names={"SHA-256","SHA-512","HMAC-SHA512","CSPRNG"};
 public static readonly int Limit=Math.Max(1,Math.Min(32,Environment.ProcessorCount-1));
 public volatile bool Running,Failed;
 public int Algo,Threads=Math.Min(4,Limit),Duty=60,Duration=60;
 public Result R=new Result();
 readonly object gate=new object();
 readonly long[] freq=new long[256];
 readonly List<Thread> workers=new List<Thread>();
 readonly Stopwatch sw=new Stopwatch();
 long total,prev;
 double last;
 public double Rate;
 public void Start(bool resume){
  if(Running)return;
  if(!resume){
   Failed=false;total=prev=0;last=Rate=0;Array.Clear(freq,0,256);
   R=new Result{Algorithm=Names[Algo],Threads=Threads,Duty=Duty,Date=DateTime.Now.ToString("yyyy-MM-dd HH:mm")};
   sw.Reset();
  }
  Running=true;sw.Start();
  for(int i=0;i<Threads;i++){
   var t=new Thread(Work){IsBackground=true,Priority=ThreadPriority.BelowNormal};
   workers.Add(t);t.Start();
  }
 }
 void Work(){
  try{
   using(var rng=RandomNumberGenerator.Create())
   using(var hash=Algo==0?(HashAlgorithm)SHA256.Create():Algo==1?(HashAlgorithm)SHA512.Create():new HMACSHA512()){
    var freq1=new int[256];byte[] block=new byte[64];rng.GetBytes(block);
    var watch=new Stopwatch();
    while(Running){
     watch.Restart();
     do{
      for(int j=0;j<128;j++){
       if(Algo==3)rng.GetBytes(block);
       else {byte[] digest=hash.ComputeHash(block);Buffer.BlockCopy(digest,0,block,0,digest.Length);}
       if(Algo==3)for(int m=0;m<64;m++)freq1[block[m]]++;
      }
      lock(gate){
       total+=128;
       if(Algo==3)for(int i=0;i<256;i++){freq[i]+=freq1[i];freq1[i]=0;}
      }
     }while(Running&&watch.Elapsed.TotalMilliseconds<Duty*.4);
     if(Running&&Duty<100)Thread.Sleep((100-Duty)*2/5);
    }
   }
  }catch{Failed=true;Running=false;}
 }
 public void Tick(){
  double now=sw.Elapsed.TotalSeconds;
  lock(gate){
   R.Count=total;R.Seconds=now;
   if(Algo==3&&total>0)R.Entropy=-freq.Where(x=>x>0).Sum(x=>{double p=x/(64.0*total);return p*Math.Log(p,2);});
  }
  if(now-last>=.2){
   Rate=(R.Count-prev)/(now-last);R.Peak=Math.Max(Rate,R.Peak);
   R.Curve.Add(Rate);if(R.Curve.Count>120)R.Curve.RemoveAt(0);prev=R.Count;last=now;
  }
 }
 public void Stop(){
  Running=false;sw.Stop();foreach(var t in workers)t.Join();workers.Clear();Tick();Rate=0;
 }
}
static class Probability{
 public static BigInteger Space(int bits){return BigInteger.One<<bits;}
 // One fixed target. With at most 1e21 draws and n >= 2^128, omitted terms below double precision.
 public static double Chance(int bits,double rate,double seconds){
  if(bits<128||bits>256||rate<0||seconds<0||rate*seconds>1e21)throw new ArgumentOutOfRangeException();
  return Math.Floor(rate*seconds)/Math.Pow(2,bits);
 }
}
#if LOAD
class Stress{
 static void Main(){
 var p=Process.GetCurrentProcess();
 var e=new Engine{Threads=Engine.Limit,Duty=100};
 Console.WriteLine("Workers "+e.Threads);
 for(int i=0;i<4;i++){
 e.Algo=i;e.Start(false);
 long peak=0;double gap=0,prior=0;
 for(int j=0;j<(i==0?360:24);j++){
 Thread.Sleep(500);e.Tick();p.Refresh();peak=Math.Max(peak,p.WorkingSet64);gap=Math.Max(gap,e.R.Seconds-prior);prior=e.R.Seconds;
 if(e.Failed)throw new Exception();
 }
 e.Stop();
 Console.WriteLine("{0} seconds={1:F2} mean={2:F0} peak={3:F0} RSSmax={4} gap={5:F3} entropy={6:F7}",e.R.Algorithm,e.R.Seconds,e.R.Mean,e.R.Peak,peak,gap,e.R.Entropy);
 }
 }
}
#endif

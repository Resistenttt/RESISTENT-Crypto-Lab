using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Linq;
using System.Security.Cryptography;
class Package{
 static readonly string[] files={"CryptoLab.exe","node.exe","bridge.mjs","studio.mjs","NOTICE.txt","README.md"};
 [STAThread]static int Main(string[] args){
  bool test=args.Contains("--test");
  string own=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
  string target=null;
  try{
#if SETUP
   var parent=test?Path.Combine(own,"InstallationTest"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","RESISTENT Crypto Lab 1.1");
   if(!test&&MessageBox.Show("Установить RESISTENT Crypto Lab 1.1 для текущего пользователя?\n\n"+parent+"\n\nБудет создан ярлык в меню «Пуск».","RESISTENT • Setup",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 0;
#else
   var parent=test?Path.Combine(own,"PortableTest"):Path.GetTempPath();
#endif
   target=Path.Combine(parent,"RCL-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(target);
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
   using(var z=new ZipArchive(stream,ZipArchiveMode.Read)){
    foreach(string f in files)z.GetEntry(f).ExtractToFile(Path.Combine(target,f));
   }
   string exe=Path.Combine(target,"CryptoLab.exe");
#if SETUP
   string programs=test?parent:Environment.GetFolderPath(Environment.SpecialFolder.Programs);
   var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic sh=shell;
   dynamic shortcut=sh.CreateShortcut(Path.Combine(programs,"RESISTENT Crypto Lab 1.1.lnk"));
   shortcut.TargetPath=exe;shortcut.WorkingDirectory=target;shortcut.IconLocation=exe+",0";shortcut.Save();
   if(!test&&MessageBox.Show("Установка завершена. Запустить приложение?","RESISTENT",MessageBoxButtons.YesNo)!=DialogResult.Yes)return 0;
#endif
   var start=new ProcessStartInfo(exe,test?"--test":""){WorkingDirectory=target,UseShellExecute=false};
   if(test)start.WindowStyle=ProcessWindowStyle.Hidden;
#if !SETUP
   start.EnvironmentVariables["RCL_PORTABLE"]=Path.Combine(own,"CryptoLab-1.1-Data");
#else
   start.EnvironmentVariables.Remove("RCL_PORTABLE");
#endif
   using(var process=Process.Start(start)){
#if SETUP
    if(!test)return 0;
#endif
    process.WaitForExit();return process.ExitCode;
   }
  }catch(Exception e){
   if(test)File.AppendAllText(Path.Combine(own,"launcher-errors.txt"),e.ToString());
   else MessageBox.Show("Ошибка / Error: "+e.Message,"RESISTENT Crypto Lab 1.1");return 1;
  }
#if !SETUP
  finally{
   if(!test&&target!=null)try{
    foreach(string f in files)File.Delete(Path.Combine(target,f));
    Directory.Delete(target,false);
   }catch{}
  }
#endif
 }
}


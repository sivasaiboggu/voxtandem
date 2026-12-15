using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using Sayline;
public static class GameSmoke {
  static string Read(Uri uri,string request,string host=null){
    using(var c=new TcpClient("127.0.0.1",uri.Port)){
      c.ReceiveTimeout=2000;
      using(var s=c.GetStream()){
        byte[] bytes=Encoding.ASCII.GetBytes(request+" HTTP/1.1\r\nHost: "+(host??uri.Authority)+"\r\nConnection: close\r\n\r\n");
        s.Write(bytes,0,bytes.Length);
        using(var r=new StreamReader(s))return r.ReadToEnd();
      }
    }
  }
  static void Check(bool ok,string name){
    if(!ok)throw new Exception("FAIL "+name);
    Console.WriteLine("PASS "+name);
  }
  public static void Run(){
    var b=new Board2048(new[]{2,2,2,2,0,0,0,0,0,0,0,0,0,0,0,0});
    Check(b.Move("left")&&b.Snapshot()[0]==4&&b.Snapshot()[1]==4&&b.Score==8,"one merge per tile");
    using(var g=new BrowserGame()){
      var u=new Uri(g.Url);
      Check(u.IsLoopback,"loopback only");
      Check(Read(u,"GET "+u.AbsolutePath).Contains("2048"),"serves playable board shell");
      Check(Read(u,"GET "+u.AbsolutePath+"state").Contains("\"revision\":0"),"initial live state");
      Check(Read(u,"GET /state").StartsWith("HTTP/1.1 404"),"unknown route rejected");
      Check(Read(u,"GET "+u.AbsolutePath,"unrelated.invalid").StartsWith("HTTP/1.1 404"),"other host rejected");
      Check(Read(u,"POST "+u.AbsolutePath+"state").StartsWith("HTTP/1.1 404"),"browser write rejected");
      Check(g.Move("left").Contains("Score")&&Read(u,"GET "+u.AbsolutePath+"state").Contains("\"revision\":1"),"approved-app move reflected by browser endpoint");
    }
  }
}

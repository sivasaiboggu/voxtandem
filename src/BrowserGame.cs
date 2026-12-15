using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Sayline {
  public sealed class Board2048 {
    readonly int[] tiles=new int[16];
    readonly Random rng;
    public int Score {get;private set;}
    public string Last {get;private set;}
    public int Revision {get;private set;}
    public Board2048(Random random) { rng=random; Spawn(); Spawn(); Last="Ready for a move"; }
    internal Board2048(int[] start) {
      if(start==null||start.Length!=16)throw new ArgumentException();
      rng=new Random(1);Array.Copy(start,tiles,16);Last="Ready for a move";
    }
    public int[] Snapshot(){return (int[])tiles.Clone();}
    void Spawn(){
      var vacant=new List<int>();
      for(int i=0;i<tiles.Length;i++)if(tiles[i]==0)vacant.Add(i);
      if(vacant.Count!=0)tiles[vacant[rng.Next(vacant.Count)]]=rng.Next(10)==0?4:2;
    }
    static int Index(string d,int row,int col) {
      switch(d){case "left":return row*4+col;case "right":return row*4+3-col;case "up":return col*4+row;case "down":return (3-col)*4+row;default:throw new ArgumentException("Unsupported direction.");}
    }
    public bool Move(string d){
      bool moved=false;
      for(int r=0;r<4;r++){
        var line=new List<int>(); var merged=new List<int>();
        for(int j=0;j<4;j++){var v=tiles[Index(d,r,j)];if(v!=0)line.Add(v);}
        for(int j=0;j<line.Count;j++){
          if(j+1<line.Count&&line[j+1]==line[j]){var v=line[j++]*2;merged.Add(v);Score+=v;}
          else merged.Add(line[j]);
        }
        for(int j=0;j<4;j++){var p=Index(d,r,j);int v=j<merged.Count?merged[j]:0;if(tiles[p]!=v)moved=true;tiles[p]=v;}
      }
      if(moved)Spawn();
      Revision++;
      Last=moved?"Moved "+d:"No tile could move "+d;
      return moved;
    }
  }

  public sealed class BrowserGame : IDisposable {
    readonly object sync=new object();
    readonly TcpListener http;
    readonly Board2048 board=new Board2048(new Random());
    readonly string route="/"+Guid.NewGuid().ToString("N")+"/";
    readonly string authority;
    public string Url {get{return "http://"+authority+route;}}
    public BrowserGame() {
      http=new TcpListener(IPAddress.Loopback,0);
      http.Start(8);
      authority="127.0.0.1:"+((IPEndPoint)http.LocalEndpoint).Port.ToString(CultureInfo.InvariantCulture);
      Task.Run((Action)Serve);
    }
    public void Open(){Process.Start(new ProcessStartInfo(Url){UseShellExecute=true});}
    public string Move(string direction){lock(sync){board.Move(direction); return board.Last+". Score "+board.Score+".";}}
    public void Dispose(){http.Stop();}
    void Serve(){
      while(true) {
        TcpClient client;
        try{client=http.AcceptTcpClient();}catch(SocketException){return;}catch(InvalidOperationException){return;}
        try {using(client){client.ReceiveTimeout=500;client.SendTimeout=500;using(var s=client.GetStream())Reply(s);}}
        catch(IOException){}catch(SocketException){}catch(ObjectDisposedException){}
      }
    }
    static string Request(NetworkStream stream) {
      var b=new StringBuilder();
      for(int i=0;i<4096;i++){int c=stream.ReadByte();if(c<0)break;b.Append((char)c);int n=b.Length;
        if(n>=4&&b[n-4]=='\r'&&b[n-3]=='\n'&&b[n-2]=='\r'&&b[n-1]=='\n')return b.ToString();
      }
      return "";
    }
    void Reply(NetworkStream s){
      string q=Request(s),payload="Not found",type="text/plain",status="404 Not Found";
      var lines=q.Split(new[]{"\r\n"},StringSplitOptions.None);
      string host=Array.Find(lines,x=>x.StartsWith("Host: ",StringComparison.OrdinalIgnoreCase));
      if(String.Equals(host,"Host: "+authority,StringComparison.OrdinalIgnoreCase)){
        if(lines[0]=="GET "+route+" HTTP/1.1"){status="200 OK";type="text/html";payload=Page;}
        else if(lines[0]=="GET "+route+"state HTTP/1.1"){
          status="200 OK";type="application/json";
          lock(sync){payload="{\"tiles\":["+String.Join(",",board.Snapshot())+"],\"score\":"+board.Score+",\"revision\":"+board.Revision+",\"last\":\""+board.Last+"\"}";}
        }
      }
      string security="Cache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; base-uri 'none'; frame-ancestors 'none'\r\n";
      byte[] body=Encoding.UTF8.GetBytes(payload);
      byte[] header=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+"\r\nConnection: close\r\nContent-Type: "+type+"; charset=utf-8\r\nContent-Length: "+body.Length+"\r\n"+security+"\r\n");
      s.Write(header,0,header.Length);s.Write(body,0,body.Length);
    }
    const string Page=@"<!doctype html><html lang='en'><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'><title>2048 · VoxTandem</title><style>
*{box-sizing:border-box}body{margin:0;color:#403a30;background:#f7f2e7;font:16px system-ui}main{max-width:600px;margin:auto;padding:clamp(24px,5vw,64px) 20px}header{display:flex;justify-content:space-between;align-items:end;gap:12px}.over{font-size:13px;color:#655d52;letter-spacing:.12em}h1{font-size:clamp(68px,13vw,104px);margin:0;line-height:.95;letter-spacing:-.08em}p{line-height:1.5}.score{padding:10px 16px;background:#e7ddc9;border-radius:12px;text-align:center}.score b{display:block;font-size:26px}.board{position:relative;display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:8px;background:#a89177;border-radius:16px;padding:8px;width:100%;aspect-ratio:1}.tile{display:grid;place-items:center;background:#c5ae93;border-radius:9px;color:#302a22;min-width:0;font:700 clamp(20px,8vw,46px) system-ui}.tile.hot{animation:pop 170ms ease-out}@keyframes pop{from{transform:scale(.88)}to{transform:scale(1)}}@media(prefers-reduced-motion:reduce){.tile.hot{animation:none}}aside{display:flex;align-items:center;gap:12px;margin-top:16px;background:#dcecf7;color:#183448;padding:12px;border-radius:12px}aside span{display:grid;place-items:center;background:#2879b7;color:white;width:32px;height:32px;border-radius:10px}small{color:#605a51}
</style><main><header><div><div class='over'>VOXTANDEM / LIVE DEMO</div><h1>2048</h1></div><div class='score'>Score<b id='score'>0</b></div></header><p>In VoxTandem, say <strong>Move left in 2048</strong>, then approve the move.</p><div id='board' class='board' aria-label='2048 board'></div><aside><span aria-hidden='true'>▶</span><strong id='status' role='status'>Connecting to VoxTandem</strong></aside><p><small>This local demo controls only this 2048 board. It has no access to other tabs or websites.</small></p></main><script>
const board=document.getElementById('board'),score=document.getElementById('score'),status=document.getElementById('status');
const palette=['#c5ae93','#f2e6d2','#f1d3a5','#f5bc7c','#eda566','#ef8c57','#ed7661','#f5d46e','#e9c34e','#e4b446','#dca836','#de9723'];
const tiles=Array.from({length:16},()=>{const a=document.createElement('div');a.className='tile';board.append(a);return a;});
let current=-1;
async function sync(){try{let response=await fetch('state',{cache:'no-store'});if(!response.ok)throw Error();const r=await response.json();status.textContent=r.last;if(current===r.revision)return;current=r.revision;score.textContent=r.score;r.tiles.forEach((v,i)=>{const item=tiles[i],prev=item.textContent;item.textContent=v||'';item.style.backgroundColor=palette[Math.min(11,v?Math.log2(v):0)];if(prev!==item.textContent){item.classList.remove('hot');void item.offsetWidth;if(v)item.classList.add('hot');}});}catch{status.textContent='VoxTandem is not connected.';}}
sync();setInterval(sync,300);
</script></html>";
  }
}

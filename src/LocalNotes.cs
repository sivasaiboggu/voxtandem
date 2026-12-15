using System;
using System.IO;
using System.Globalization;
using System.Text;

namespace Sayline {
  public sealed class LocalNotes {
    readonly string folder;
    string lastPath,lastText;
    public LocalNotes(string folder){this.folder=Path.GetFullPath(folder);}
    public string Folder {get{return folder;}}
    public bool CanUndo {get{return lastPath!=null;}}
    public string Save(string body){
      Directory.CreateDirectory(folder);
      string path=Path.Combine(folder,DateTime.Now.ToString("yyyy-MM-dd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,8)+".txt");
      using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
      using(var writer=new StreamWriter(stream)){writer.Write(body);}
      lastPath=path;lastText=body;return path;
    }
    static string EscapeCalendar(string text){
      var clean=new StringBuilder();
      foreach(char ch in text)if(!Char.IsControl(ch))clean.Append(ch);
      return clean.ToString().Replace("\\","\\\\").Replace(",","\\,").Replace(";","\\;");
    }
    static string FoldCalendar(string line){
      var result=new StringBuilder();
      int length=0;
      for(int i=0;i<line.Length;i++){
        int count=Char.IsHighSurrogate(line[i]) && i+1<line.Length && Char.IsLowSurrogate(line[i+1])?2:1;
        string piece=line.Substring(i,count);i+=count-1;
        int bytes=Encoding.UTF8.GetByteCount(piece);
        if(length+bytes>75){result.Append("\r\n ");length=1;}
        result.Append(piece);length+=bytes;
      }
      return result.ToString();
    }
    public string SaveCalendar(string title,DateTime date){
      string uid=Guid.NewGuid().ToString("N");
      Directory.CreateDirectory(folder);
      string path=Path.Combine(folder,"event_"+date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+"_"+uid.Substring(0,8)+".ics");
      var rows=new[]{"BEGIN:VCALENDAR","VERSION:2.0","PRODID:-//VoxTandem//Local calendar//EN","BEGIN:VEVENT","UID:"+uid+"@voxtandem.local","DTSTAMP:"+DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture),"DTSTART;VALUE=DATE:"+date.ToString("yyyyMMdd",CultureInfo.InvariantCulture),"DTEND;VALUE=DATE:"+date.AddDays(1).ToString("yyyyMMdd",CultureInfo.InvariantCulture),"SUMMARY:"+EscapeCalendar(title),"END:VEVENT","END:VCALENDAR",""};
      using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
      using(var writer=new StreamWriter(stream,new UTF8Encoding(false))){
        writer.Write(String.Join("\r\n",Array.ConvertAll(rows,FoldCalendar)));
      }
      return path;
    }
    public void OpenDraft(string saved,Action<string> launch){
      if(String.IsNullOrEmpty(saved) || !String.Equals(saved,lastPath,StringComparison.Ordinal) ||
          !String.Equals(Path.GetDirectoryName(saved),folder,StringComparison.Ordinal) ||
          !String.Equals(Path.GetExtension(saved),".txt",StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Only a draft created in this plan can be opened.");
      if((File.GetAttributes(saved)&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)
        throw new IOException("The local draft is no longer a regular file.");
      launch(saved);
    }
    public bool Undo(){
      if(lastPath==null)return false;
      string path=lastPath,text=lastText;lastPath=null;lastText=null;
      if(!File.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 || !String.Equals(File.ReadAllText(path),text,StringComparison.Ordinal))return false;
      File.Delete(path);return true;
    }
  }
}

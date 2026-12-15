using System;
using System.Globalization;
using System.IO;

namespace Sayline {
  public sealed class VoicePreferences {
    public readonly string VoiceName;
    public readonly int Pace;
    public VoicePreferences(string voiceName,int pace) {
      string candidate=(voiceName??"").Trim();
      VoiceName=candidate.Length<=180 && candidate.IndexOfAny(new[]{'\r','\n','\0'})<0?candidate:"";
      Pace=Math.Max(-3,Math.Min(pace,3));
    }
    public static VoicePreferences Load(string path) {
      try {
        if(!File.Exists(path) || new FileInfo(path).Length>1024)return new VoicePreferences(null,0);
        string[] lines=File.ReadAllLines(path);
        int pace;
        if(lines.Length!=2 || !Int32.TryParse(lines[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out pace))return new VoicePreferences(null,0);
        return new VoicePreferences(lines[1],pace);
      } catch(IOException) { return new VoicePreferences(null,0); }
      catch(UnauthorizedAccessException) { return new VoicePreferences(null,0); }
    }
    public void Save(string path) {
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
      try {
        File.WriteAllLines(temp,new[]{Pace.ToString(CultureInfo.InvariantCulture),VoiceName});
        if(File.Exists(path))File.Replace(temp,path,null);
        else File.Move(temp,path);
      } finally { if(File.Exists(temp))File.Delete(temp); }
    }
    public static string ResolveNotes(string data){
      string legacy=Path.Combine(data,"Relay","Notes"), previous=Path.Combine(data,"Sayline","Notes"), current=Path.Combine(data,"VoxTandem","Notes");
      if(Directory.Exists(current))return current;
      if(Directory.Exists(previous))return previous;
      return Directory.Exists(legacy)?legacy:current;
    }
  }
}

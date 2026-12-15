using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Sayline {
  public enum Kind { OpenGame, MoveGame, Calculator, Notepad, Clock, Display, Sound, Bluetooth, Wifi, Notifications, TextSize, Notes, SaveNote, SaveDraft, OpenDraft, SaveCalendar, Calculate, ShowHelp }
  public sealed class Step {
    public readonly Kind Kind; public readonly string Detail; public readonly DateTime Date; public CalculatorPlan Calculation {get;private set;}
    public Step(Kind kind,string detail) : this(kind,detail,DateTime.MinValue) {}
    public Step(Kind kind,string detail,DateTime date) {Kind=kind; Detail=detail; Date=date;}
    public Step(CalculatorPlan plan):this(Kind.Calculate,plan.Expression){Calculation=plan;}
    public string Label {get {
      switch(Kind) {
        case Kind.OpenGame:return "Open VoxTandem 2048 in your browser";
        case Kind.MoveGame:return "Move "+Detail+" in VoxTandem 2048";
        case Kind.Calculator:return "Open Calculator"; case Kind.Notepad:return "Open Notepad";
        case Kind.Clock:return "Open Clock"; case Kind.Display:return "Open Display settings";
        case Kind.Sound:return "Open Sound settings"; case Kind.Bluetooth:return "Open Bluetooth settings";
        case Kind.Wifi:return "Open Wi-Fi settings"; case Kind.Notifications:return "Open notification settings";
        case Kind.TextSize:return "Open text size settings"; case Kind.Notes:return "Open Sayline notes folder"; case Kind.SaveNote:return "Save a private note";
        case Kind.SaveDraft:return "Save a local draft"; case Kind.OpenDraft:return "Open the new draft in Notepad";
        case Kind.SaveCalendar:return "Export a local calendar entry";
        case Kind.Calculate:return "Operate Microsoft Calculator";
        default:return "Show available commands";
      }
    }}
  }
  public static class Planner {
    static readonly Dictionary<string,Kind> Actions=new Dictionary<string,Kind>(StringComparer.OrdinalIgnoreCase) {
      {"calculator",Kind.Calculator},{"notepad",Kind.Notepad},{"clock",Kind.Clock},
      {"display settings",Kind.Display},{"sound settings",Kind.Sound},{"bluetooth settings",Kind.Bluetooth},
      {"wi-fi",Kind.Wifi},{"wifi",Kind.Wifi},{"wi-fi settings",Kind.Wifi},{"wifi settings",Kind.Wifi},{"wi fi settings",Kind.Wifi},
      {"notifications",Kind.Notifications},{"notification settings",Kind.Notifications},{"notifications settings",Kind.Notifications},
      {"text size",Kind.TextSize},{"text size settings",Kind.TextSize},
      {"notes",Kind.Notes},{"my notes",Kind.Notes},{"notes folder",Kind.Notes}
    };
    public static string Approval(string phrase) {
      string words=(phrase??"").Trim().TrimEnd('.','!','?').ToLowerInvariant();
      return (words=="approve step" || words=="sayline approve step" || words=="voxtandem approve step" || words=="vox tandem approve step")?"approve":(words=="stop" || words=="cancel" || words=="sayline stop" || words=="voxtandem stop" || words=="vox tandem stop"?"stop":"none");
    }
    public static List<Step> Parse(string input) {
      var steps=new List<Step>(); string value=(input??"").Trim();
      if(value.Length==0 || value.Length>1200) throw new FormatException("Enter a request of 1–1,200 characters.");
      if(value.IndexOfAny(new[]{'\r','\n','\0'})>=0) throw new FormatException("Use a single line for each request.");
      var calc=Regex.Match(value,@"^(?:please +)?calculate +in +(?:Microsoft +)?Calculator(?: *: *| +)(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(calc.Success){steps.Add(new Step(CalculatorPlan.Parse(calc.Groups[1].Value)));return steps;}
      var calendar=Regex.Match(value,@"^(?:please +)?(?:(?:create|schedule|add|export) +)?(?:(?:an|a) +)?(?:calendar +)?event +(.{1,90}?) +on +(\d{4}-\d{2}-\d{2})[.!]?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(calendar.Success) {
        DateTime date;
        if(!DateTime.TryParseExact(calendar.Groups[2].Value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date) || date.Year<1970 || date.Year>2099)throw new FormatException("Choose a real date from 1970 through 2099, for example 2027-01-15.");
        steps.Add(new Step(Kind.SaveCalendar,calendar.Groups[1].Value.Trim(),date));return steps;
      }
      var draft=Regex.Match(value,@"^(?:please +)?(?:draft|write|prepare|create|make)(?: me)? (?:a )?draft(?: +in +notepad)?(?: *: *| +(?:saying|that) +)(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(!draft.Success)draft=Regex.Match(value,@"^(?:please +)?draft +(?:in +)?notepad(?: *: *| +(?:saying|that) +)(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(draft.Success) {
        string draftText=draft.Groups[1].Value.Trim();
        if(String.IsNullOrEmpty(draftText) || draftText.Length>1000)throw new FormatException("A draft can contain up to 1,000 characters.");
        steps.Add(new Step(Kind.SaveDraft,draftText));steps.Add(new Step(Kind.OpenDraft,""));
        return steps;
      }
      var note=Regex.Match(value,@"^(?:take|write|save|make|create)(?: me)? (?:a )?note(?: *: *| +(?:that +)?)(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(note.Success) {
        string contents=note.Groups[1].Value.Trim();
        if(contents.Length==0 || contents.Length>1000) throw new FormatException("A note can contain up to 1,000 characters.");
        steps.Add(new Step(Kind.SaveNote,contents));return steps;
      }
      if(Regex.IsMatch(value,@"^(?:help|what can you do|show me (?:the )?commands)[?.!]*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)) {
        steps.Add(new Step(Kind.ShowHelp,""));return steps;
      }
      if(Regex.IsMatch(value,@"^(?:open|start|play) (?:voxtandem )?2048(?: in (?:the |my )?browser)?[.!?]*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)){
        steps.Add(new Step(Kind.OpenGame,""));return steps;
      }
      var game=Regex.Match(value,@"^move (up|down|left|right) in (?:voxtandem )?2048[.!?]*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(game.Success){steps.Add(new Step(Kind.MoveGame,game.Groups[1].Value.ToLowerInvariant()));return steps;}
      var pieces=Regex.Split(value,@"\s*(?:;\s*|,\s+then\s+|\s+and then\s+|\s+then\s+|\s+and\s+)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      if(pieces.Length>4) throw new FormatException("Use at most four actions in a request.");
      foreach(string piece in pieces) {
        string target=Regex.Replace(piece.Trim().TrimEnd('.','!','?'),@"^(?:(?:please|could you|can you|would you)\s+)?(?:(?:open|launch|show me|bring up|take me to)\s+)?(?:the\s+)?",@"",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        target=Regex.Replace(target,@"\s+please$",@"",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant).Trim();
        Kind kind;
        if(!Actions.TryGetValue(target,out kind)) throw new FormatException("That action isn’t supported. Try “Open Calculator then Notepad” or “Show me commands”.");
        steps.Add(new Step(kind,""));
      }
      return steps;
    }
  }
  public sealed class Run {
    readonly List<Step> plan; int next;
    public bool Stopped {get;private set;}
    public Run(List<Step> steps){plan=new List<Step>(steps);}
    public int Count {get{return plan.Count;}}
    public Step At(int index){return plan[index];}
    public int Completed {get{return next;}}
    public bool Done {get{return Stopped || next==Count;}}
    public Step Pending {get{return Done?null:plan[next];}}
    public Step Approve(Step shown,Action<Step> perform) {
      if(Done || !Object.ReferenceEquals(Pending,shown))throw new InvalidOperationException("This preview is no longer active.");
      Step approved=Pending;
      perform(approved);
      next++;
      return approved;
    }
    public void Stop(){Stopped=true;}
  }
}

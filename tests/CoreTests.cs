using System;
using System.IO;
using System.Collections.Generic;
using Sayline;

public static class CoreTests {
  static int count;
  static void Check(bool condition,string name){if(!condition)throw new Exception("FAIL: "+name); count++; Console.WriteLine("PASS "+name);}
  static bool Throws<T>(Action f) where T:Exception {try{f();return false;}catch(T){return true;}}
  public static void Main(){
    Check(Planner.Parse("Please open the Calculator.")[0].Kind==Kind.Calculator,"case and natural prefix");
    Check(Planner.Parse("Could you bring up Wi Fi settings?")[0].Kind==Kind.Wifi,"voice phrasing and Wi-Fi alias");
    Check(Planner.Parse("open calculator and notepad").Count==2,"conjunction from speech");
    Check(Planner.Parse("save a note that call Mom")[0].Detail=="call Mom","voice note without punctuation");
    Check(Planner.Parse("take me to notification settings")[0].Kind==Kind.Notifications,"navigation wording");
    Check(Planner.Approval("Approve step.")=="approve","specific explicit voice confirmation");
    Check(Planner.Approval("do not approve step")=="none","negated speech cannot approve");
    Check(Planner.Approval("approve step two")=="none","approval with trailing words denied");
    Check(Planner.Approval("stop")=="stop","voice cancellation");
    Check(Planner.Approval("Sayline approve step.")=="approve" && Planner.Approval("Sayline stop.")=="stop","named voice controls");
    Check(Planner.Approval("Vox Tandem approve step")=="approve" && Planner.Approval("voxtandem stop")=="stop" && Planner.Approval("not voxtandem approve step")=="none","VoxTandem exact phrase and negation");
    string prefsRoot=Path.Combine(Path.GetTempPath(),"voxtandem-prefs-"+Guid.NewGuid().ToString("N"));
    try {
      string file=Path.Combine(prefsRoot,"VoxTandem","voice.txt");
      Check(VoicePreferences.Load(file).Pace==0,"voice setting defaults with no file");
      new VoicePreferences("Desktop Voice",9).Save(file);
      Check(VoicePreferences.Load(file).VoiceName=="Desktop Voice" && VoicePreferences.Load(file).Pace==3,"local voice preference persists with bounds");
      new VoicePreferences("Line\nBreak",-8).Save(file);
      Check(VoicePreferences.Load(file).VoiceName=="" && VoicePreferences.Load(file).Pace==-3,"unsafe voice names rejected on replacement");
      File.WriteAllText(file,"invalid content");
      Check(VoicePreferences.Load(file).Pace==0,"corrupt voice file falls back safely");
      string relay=Path.Combine(prefsRoot,"Relay","Notes"), sayline=Path.Combine(prefsRoot,"Sayline","Notes"), vox=Path.Combine(prefsRoot,"VoxTandem","Notes");
      Directory.CreateDirectory(relay); Check(VoicePreferences.ResolveNotes(prefsRoot)==relay,"legacy Relay notes stay in place");
      Directory.CreateDirectory(sayline); Check(VoicePreferences.ResolveNotes(prefsRoot)==sayline,"Sayline notes are reused without migration");
      Directory.CreateDirectory(vox); Check(VoicePreferences.ResolveNotes(prefsRoot)==vox,"existing VoxTandem notes take priority");
    }finally{if(Directory.Exists(prefsRoot))Directory.Delete(prefsRoot,true);}
    var calendar=Planner.Parse("Create calendar event Design, review; stage one on 2027-01-31");
    Check(calendar.Count==1 && calendar[0].Kind==Kind.SaveCalendar && calendar[0].Date==new DateTime(2027,1,31),"calendar plans a local date-only export and keeps literal title");
    Check(Throws<FormatException>(()=>Planner.Parse("event Design review on 2027-02-29")),"invalid calendar day rejected");
    var draft=Planner.Parse("Draft in Notepad: Call Mom; then read and review");
    Check(draft.Count==2 && draft[0].Kind==Kind.SaveDraft && draft[0].Detail=="Call Mom; then read and review" && draft[1].Kind==Kind.OpenDraft,"two explicit draft steps, with literal body");
    Check(Planner.Parse("please create a draft in Notepad saying Review the launch.")[0].Detail=="Review the launch.","spoken draft with no punctuation");
    Check(Throws<FormatException>(()=>Planner.Parse("Draft in Notepad: "+new string('x',1001))),"draft size limit");
    var multi=Planner.Parse("Open Calculator and then Notepad; show me Bluetooth settings");
    Check(multi.Count==3 && multi[1].Kind==Kind.Notepad && multi[2].Kind==Kind.Bluetooth,"multi-step order");
    Check(Planner.Parse("Open Clock, then open Sound settings").Count==2,"speech punctuation");
    Check(Planner.Parse("Save a note: lunch then gym; call Mom")[0].Detail=="lunch then gym; call Mom","note content is literal");
    Check(Planner.Parse("Show me commands?")[0].Kind==Kind.ShowHelp,"examples");
    Check(Throws<FormatException>(()=>Planner.Parse("open calculator then https://example.com")),"invalid step rejects full plan");
    Check(Throws<FormatException>(()=>Planner.Parse("open powershell")),"no shell actions");
    Check(Throws<FormatException>(()=>Planner.Parse("calculator;notepad;clock;calculator;notepad")),"step limit");
    Check(Throws<FormatException>(()=>Planner.Parse(" ")), "blank");
    Check(Throws<FormatException>(()=>Planner.Parse("save a note: "+new string('x',1001))),"note size limit");
    var calls=new List<Kind>(); var run=new Run(multi); Action<Step> call=s=>calls.Add(s.Kind);
    Check(calls.Count==0 && run.Pending==multi[0],"preview does not execute");
    Check(Throws<InvalidOperationException>(()=>run.Approve(multi[1],call)) && calls.Count==0,"future step cannot be approved");
    run.Approve(run.Pending,call);
    Check(run.Completed==1 && calls.Count==1 && run.Pending==multi[1],"one approval executes one step");
    Check(Throws<InvalidOperationException>(()=>run.Approve(multi[0],call)) && calls.Count==1,"stale preview denied");
    run.Stop();Check(run.Done && run.Pending==null && Throws<InvalidOperationException>(()=>run.Approve(multi[1],call)),"stop invalidates pending actions");
    var failing=new Run(multi);
    Check(Throws<IOException>(()=>failing.Approve(failing.Pending,s=>{throw new IOException();})) && failing.Completed==0,"failed action not acknowledged");
    string dir=Path.Combine(Path.GetTempPath(),"relay-notes-test-"+Guid.NewGuid().ToString("N"));
    try{
      var notes=new LocalNotes(dir);string first=notes.Save("a");string next=notes.Save("b");
      Check(first!=next && File.ReadAllText(next)=="b","local note saved without overwrite");
      Check(notes.Undo() && !File.Exists(next) && File.Exists(first),"undo removes only most recent note");
      next=notes.Save("b");File.WriteAllText(next,"edited");
      Check(!notes.Undo() && File.ReadAllText(next)=="edited","undo leaves edited note alone");
      var calendarRun=new Run(calendar);string calendarPath=null;
      Check(Directory.GetFiles(dir,"*.ics").Length==0,"preview exports nothing");
      calendarRun.Approve(calendarRun.Pending,step=>calendarPath=notes.SaveCalendar(step.Detail,step.Date));
      string export=File.ReadAllText(calendarPath);
      Check(export.Contains("DTSTART;VALUE=DATE:20270131\r\nDTEND;VALUE=DATE:20270201") && export.Contains("SUMMARY:Design\\, review\\; stage one"),"calendar export uses next day and escapes special characters");
      var draftRun=new Run(Planner.Parse("Draft in Notepad: Local text"));
      string saved=null, opened=null;
      Action<Step> doDraft=step=>{
        if(step.Kind==Kind.SaveDraft)saved=notes.Save(step.Detail);
        if(step.Kind==Kind.OpenDraft)notes.OpenDraft(saved,f=>opened=f);
      };
      Check(Throws<InvalidOperationException>(()=>draftRun.Approve(draftRun.At(1),doDraft))&&saved==null,"draft can't open before separate first approval");
      draftRun.Approve(draftRun.Pending,doDraft);
      Check(File.ReadAllText(saved)=="Local text" && opened==null,"approval one creates but does not open draft");
      Check(Throws<InvalidOperationException>(()=>notes.OpenDraft(first,f=>opened=f))&&opened==null,"don't open older or arbitrary file as a draft");
      draftRun.Approve(draftRun.Pending,doDraft);
      Check(opened==saved && draftRun.Done,"second approval hands just created local draft to fixed launcher");
    }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    Console.WriteLine(count+" checks passed.");
  }
}
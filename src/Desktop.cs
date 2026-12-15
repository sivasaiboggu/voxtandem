using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Speech.Synthesis;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using Timer=System.Windows.Forms.Timer;

namespace Sayline {
  public sealed class CommandBar:Form {
    static readonly Color Background=ColorTranslator.FromHtml("#102623"), Surface=ColorTranslator.FromHtml("#1A322D"), TextColor=ColorTranslator.FromHtml("#F7F7EE"), Muted=ColorTranslator.FromHtml("#AFC5BA"), Lime=ColorTranslator.FromHtml("#D9F38F");
    static readonly string Data=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string NoteFolder=VoicePreferences.ResolveNotes(Data);
    static readonly string VoiceFile=Path.Combine(Data,"VoxTandem","voice.txt");
    VoicePreferences voicePrefs=VoicePreferences.Load(VoiceFile);
    bool settingsOpen;
    CancellationTokenSource calcWork;
    readonly LocalNotes notes=new LocalNotes(NoteFolder);
    TextBox command;
    Label state,hint;
    readonly VoiceWave wave=new VoiceWave{Dock=DockStyle.Fill,Margin=new Padding(0)};
    readonly Timer settle=new Timer{Interval=425};
    string savedDraft;
    string eventFile;
    VoiceBar compact;
    bool closing;
    TextBox preview;
    Button go,stop,undo,talk,planButton;
    TextBox timeline;
    LocalSpeech listener;
    SpeechSynthesizer narrator;
    int voiceVersion;
    bool voiceFlow, writingTranscript;
    int lastAudio;
    readonly Timer timeout=new Timer{Interval=12000};
    TableLayoutPanel layout;
    Run run;
    Step shown;
    bool hotkey;
    const int HotkeyId=7319;
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    static Label Line(string content,float size,Color color,FontStyle style=FontStyle.Regular){
      return new Label{Text=content,ForeColor=color,Font=new Font("Segoe UI",size,style),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Margin=new Padding(0)};
    }
    static Button ButtonOf(string name,bool primary,Action onClick){
      var button=new Button{Text=name,AutoSize=true,MinimumSize=new Size(74,38),Padding=new Padding(9,0,9,0),FlatStyle=FlatStyle.Flat,BackColor=primary?Lime:Surface,ForeColor=primary?Background:TextColor,Font=new Font("Segoe UI",10,FontStyle.Bold),Margin=new Padding(0,0,9,0),UseVisualStyleBackColor=false};
      button.FlatAppearance.BorderSize=primary?0:1;button.FlatAppearance.BorderColor=Muted;
      button.Click+=(s,e)=>onClick();return button;
    }
    FlowLayoutPanel Bar(){return new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=new Padding(0),AutoScroll=false};}
    public CommandBar(){
      Text="VoxTandem | Windows command bar"; Font=new Font("Segoe UI",10); BackColor=Background; ForeColor=TextColor;
      StartPosition=FormStartPosition.CenterScreen; ClientSize=new Size(738,606); MinimumSize=new Size(650,611);
      AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true; MaximizeBox=false;
      layout=new TableLayoutPanel{ColumnCount=1,RowCount=11,Dock=DockStyle.Fill,Padding=new Padding(28,19,28,18),Margin=new Padding(0)};
      layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
      foreach(var height in new[]{27,53,30,44,50,35,103,-1,47,27,27})layout.RowStyles.Add(height<0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,height));
      Controls.Add(layout);
      var header=new TableLayoutPanel{ColumnCount=2,RowCount=1,Dock=DockStyle.Fill,Margin=new Padding(0)};
      header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,94));
      header.Controls.Add(Line("V O X T A N D E M    /    W I N D O W S",10,Lime,FontStyle.Bold),0,0);
      header.Controls.Add(wave,1,0);
      layout.Controls.Add(header,0,0);
      layout.Controls.Add(Line("Say what you need.",30,TextColor,FontStyle.Bold),0,1);
      layout.Controls.Add(Line("Say it, review the next step, and stay in control.",10,Muted),0,2);
      command=new TextBox{Dock=DockStyle.Fill,AccessibleName="Say what you need.",Font=new Font("Segoe UI",14),BackColor=Surface,ForeColor=TextColor,BorderStyle=BorderStyle.FixedSingle,MaxLength=1200,Margin=new Padding(0,2,0,0)};
      layout.Controls.Add(command,0,3);
      var actions=Bar();
      talk=ButtonOf("Start listening",true,Voice);
      actions.Controls.Add(talk);
      planButton=ButtonOf("Preview",false,()=>{Quiet();Plan();});
      actions.Controls.Add(planButton);
      actions.Controls.Add(ButtonOf("Examples",false,Help));
      actions.Controls.Add(ButtonOf("Float bar",false,FloatBar));
      actions.Controls.Add(ButtonOf("Voice settings",false,ConfigureVoice));
      layout.Controls.Add(actions,0,4);
      state=Line("READY",10,Lime,FontStyle.Bold); state.AccessibleName="Status"; layout.Controls.Add(state,0,5);
      state.TextChanged+=(s,e)=>SyncBar();
      preview=new TextBox{Text="Every action is shown before it runs.",Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.FixedSingle,BackColor=Surface,ForeColor=TextColor,Font=new Font("Segoe UI",12),Dock=DockStyle.Fill,AccessibleName="Action preview",Margin=new Padding(0,0,0,8)}; timeline=new TextBox{Text="Try: Open Calculator and Notepad",Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.FixedSingle,BackColor=Surface,ForeColor=Muted,Font=new Font("Segoe UI",11),Dock=DockStyle.Fill,AccessibleName="Plan and progress",Margin=new Padding(0,0,0,8)};
      layout.Controls.Add(timeline,0,6);
      layout.Controls.Add(preview,0,7);
      var confirmation=Bar();
      go=ButtonOf("Approve step",true,Approve);stop=ButtonOf("Stop",false,Stop);undo=ButtonOf("Undo last note",false,Undo);
      confirmation.Controls.Add(go);confirmation.Controls.Add(stop);confirmation.Controls.Add(undo);
      go.Enabled=false;stop.Enabled=false;undo.Enabled=false;layout.Controls.Add(confirmation,0,8);
      hint=Line("Ctrl+Alt+Space  Talk or stop    ·    Esc  Stop    ·    Win+H  Dictate into the field",9,Muted);
      layout.Controls.Add(hint,0,9);
      layout.Controls.Add(Line("NO SCREEN CAPTURE  ·  VoxTandem uses Windows speech and voices",9,Muted,FontStyle.Bold),0,10);
      settle.Tick+=(s,e)=>{settle.Stop();if(voiceFlow && run!=null && !run.Done)Listen(true);};
      timeout.Tick+=(s,e)=>{Quiet();if(run!=null && !run.Done){ShowNext();state.Text="VOICE TIMED OUT · REVIEW THE PLAN";}else Reset("READY","Try again or use Windows + H.");};
      command.TextChanged+=(s,e)=>{
        if(writingTranscript)return;
        bool hadActiveVoice=listener!=null || narrator!=null || settle.Enabled;
        Quiet();
        if(run!=null && !run.Done){run.Stop();PaintPlan();Reset("EDITING","Preview again to use your updated request.");}
        else if(hadActiveVoice)Reset("EDITING","Microphone off. Press Enter to preview the request.");
      };
      KeyDown+=(s,e)=>{
        if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Stop();}
        if(e.KeyCode==Keys.Enter && command.Focused){e.SuppressKeyPress=true;Quiet();Plan();}
      };
      Shown+=(s,e)=>{
        hotkey=RegisterHotKey(Handle,HotkeyId,0x4003,0x20);
        if(!hotkey)hint.Text="Enter  Preview    •    Esc  Stop    •    Global shortcut unavailable";
        command.Focus();
      };
    }
    protected override void WndProc(ref Message m){
      if(m.Msg==0x0312 && m.WParam.ToInt32()==HotkeyId){
        if(settingsOpen)return;
        if(calcWork!=null){Stop();return;}
        if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(compact==null){Show();Activate();} else compact.PositionOnScreen();
        Voice();return;
      }
      base.WndProc(ref m);
    }
    void FloatBar(){ShowBar(true);}
    void ShowBar(bool hideMain){
      if(compact!=null)return;
      var bar=new VoiceBar(Voice,Stop,OpenPanel);
      compact=bar;
      bar.FormClosed+=(s,e)=>{if(Object.ReferenceEquals(compact,bar))compact=null;if(!closing){Show();Activate();}};
      bar.Show();SyncBar();if(hideMain)Hide();
    }
    void OpenPanel(){
      if(compact!=null){var bar=compact;compact=null;bar.Close();}
      if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
      Show();Activate();
      if(go.Enabled && shown!=null)go.Focus();else command.Focus();
    }
    void SyncBar(){
      if(compact==null || compact.IsDisposed || state==null)return;
      string progress=run!=null && !run.Done && shown!=null?shown.Label:null;
      compact.Sync(state.Text,progress,listener!=null,lastAudio,stop!=null && stop.Enabled,run!=null && !run.Done);
    }
    BrowserGame browserGame;
    string boardFeedback;
    protected override void OnFormClosing(FormClosingEventArgs e){
      if(browserGame!=null){browserGame.Dispose();browserGame=null;}

      closing=true;
      if(calcWork!=null)calcWork.Cancel();
      if(compact!=null)compact.Close();
      if(hotkey){UnregisterHotKey(Handle,HotkeyId);hotkey=false;}
      Quiet();
      settle.Dispose();timeout.Dispose();
      if(run!=null)run.Stop();
      base.OnFormClosing(e);
    }
    void Reset(string status,string message){shown=null;preview.Text=message;go.Enabled=false;stop.Enabled=false;undo.Enabled=notes.CanUndo;state.Text=status;SyncBar();}
    void PaintPlan() {
      if(run==null){timeline.Text="Try: Open Calculator and Notepad";return;}
      var lines=new System.Collections.Generic.List<string>();
      for(int i=0;i<run.Count;i++){
        string stage=i<run.Completed?"Done":run.Stopped?"Cancelled":i==run.Completed?"Next":"Waiting";
        lines.Add((i+1).ToString("00")+"   "+stage+"   /   "+run.At(i).Label);
      }
      timeline.Lines=lines.ToArray();
    }
    void DropListener(){
      timeout.Stop();
      var current=listener;listener=null;
      if(current!=null)current.Dispose();
      planButton.Enabled=true;
      talk.Text="Start listening";
      wave.Set(false,0);lastAudio=0;SyncBar();
    }
    void Quiet(){
      voiceVersion++;
      settle.Stop();
      voiceFlow=false;
      DropListener();
      var current=narrator;narrator=null;
      if(current!=null){current.SpeakAsyncCancelAll();current.Dispose();}
    }
    void OnUi(Action callback){
      if(IsDisposed || !IsHandleCreated)return;
      try{BeginInvoke(callback);}catch(InvalidOperationException){}
    }
    void ConfigureVoice(){
      if(calcWork!=null)return;
      Quiet();
      settingsOpen=true;
      try{
        using(var dialog=new VoiceSettings(voicePrefs,listener==null && narrator==null && !settle.Enabled)){
          if(dialog.ShowDialog(this)==DialogResult.OK && dialog.Selection!=null){
            voicePrefs=dialog.Selection;
            try{voicePrefs.Save(VoiceFile);}
            catch(Exception){
              MessageBox.Show(this,"The new voice is selected for this session, but Windows couldn’t save the preference.","VoxTandem",MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
          }
        }
      }finally{
        settingsOpen=false;
        if(run!=null && !run.Done)ShowNext();
        else Reset("READY  /  MICROPHONE OFF","Speak or type your next request.");
      }
    }
    void Voice(){
      if(settingsOpen)return;
      if(calcWork!=null){Stop();return;}
      if(listener!=null || narrator!=null || settle.Enabled){Stop();return;}
      voiceVersion++;
      voiceFlow=true;
      if(run!=null && !run.Done){SpeakNext();return;}
      Listen(false);
    }
    void Listen(bool approval){
      int version=voiceVersion;
      try{
        DropListener();
        listener=new LocalSpeech();
        LocalSpeech current=listener;
        talk.Text="Stop listening";
        planButton.Enabled=false;
        stop.Enabled=true;
        state.Text=approval?"LISTENING  /  SAY APPROVE STEP OR STOP":"LISTENING  /  SAY A REQUEST";
        if(!approval)preview.Text="I’m listening. Try “open Calculator and Notepad.”";
        timeout.Start();
        wave.Set(true,0);lastAudio=0;SyncBar();
        listener.Start(approval,(level)=>OnUi(()=>{
          if(version!=voiceVersion || !Object.ReferenceEquals(listener,current))return;
          if(Math.Abs(level-lastAudio)>=3){lastAudio=level;wave.Set(true,level);SyncBar();}
        }),(text,error)=>OnUi(()=>{
          if(version!=voiceVersion || !Object.ReferenceEquals(listener,current))return;
          DropListener();
          if(error!=null){
            voiceFlow=false;
            if(approval && run!=null && !run.Done){ShowNext();state.Text="NO VOICE CONFIRMATION  /  APPROVE OR TRY AGAIN";}
            else Reset("DIDN’T HEAR THAT",error);
            return;
          }
          if(approval){
            if(Planner.Approval(text)=="approve"){Approve();return;}
            if(Planner.Approval(text)=="stop"){Stop();return;}
            voiceFlow=false;
            ShowNext();
            state.Text="NOT APPROVED  /  TRY AGAIN OR USE THE BUTTON";
            return;
          }
          if(Planner.Approval(text)=="stop"){Quiet();Reset("STOPPED","The microphone is off.");return;}
          writingTranscript=true;
          try{ command.Text=text; }finally{ writingTranscript=false; }
          Plan();
        }));
      }catch(Exception){
        Quiet();
        if(approval && run!=null && !run.Done){ShowNext();state.Text="VOICE UNAVAILABLE  /  APPROVE FROM THE SCREEN";}
        else Reset("VOICE UNAVAILABLE","No local English recognizer or microphone. Check Windows Speech settings, or use Win+H or type.");
      }
    }
    void SpeakNext(){
      if(shown==null || !voiceFlow)return;
      int version=voiceVersion;
      go.Enabled=true;stop.Enabled=true;
      state.Text="READING THE NEXT STEP  /  MICROPHONE OFF";
      talk.Text="Stop speaking";
      try{
        narrator=new SpeechSynthesizer();
        VoiceSettings.ApplyVoice(narrator,voicePrefs);
        narrator.SpeakCompleted+=(s,e)=>OnUi(()=>{
          if(version!=voiceVersion || narrator==null)return;
          narrator.Dispose();narrator=null;
          if(e.Error==null && !e.Cancelled && run!=null && !run.Done){
            talk.Text="Stop voice";
            state.Text="MICROPHONE STARTING";
            settle.Start();
          }
          else {voiceFlow=false; talk.Text="Start listening";if(run!=null&&!run.Done)ShowNext();}
        });
        narrator.SpeakAsync("Next, "+shown.Label+". "+((shown.Kind==Kind.SaveNote || shown.Kind==Kind.SaveDraft)?"Review the text on screen. ":"")+"Say approve step to continue, or say stop.");
      }catch(Exception){
        Quiet();
        state.Text="VOICE OUTPUT UNAVAILABLE  /  APPROVE FROM THE SCREEN";
      }
    }
    void Help(){
      if(calcWork!=null)return;
      Quiet();
      if(run!=null)run.Stop();
      run=null;PaintPlan();
      Reset("TRY A REQUEST","Open Calculator then Notepad  ·  Show me Sound settings  ·  Draft in Notepad: Thank you for the update  ·  Event Design Review on 2027-01-15  ·  Calculate in Calculator: 12 + 7");
      command.Focus();
    }
    void Plan(){
      if(calcWork!=null)return;
      savedDraft=null;eventFile=null;
      if(run!=null)run.Stop();
      try{
        var steps=Planner.Parse(command.Text);
        if(steps.Count==1 && steps[0].Kind==Kind.ShowHelp){Help();return;}
        run=new Run(steps);ShowNext();if(voiceFlow)SpeakNext();
      }catch(FormatException err){Quiet();run=null;PaintPlan();Reset("NOT RUN",err.Message);}
    }
    void ShowNext(){
      PaintPlan();shown=run.Pending;state.Text="PREVIEW  /  "+(run.Completed+1)+" OF "+run.Count;
      string detail="";
      if(shown.Kind==Kind.SaveNote || shown.Kind==Kind.SaveDraft)detail=shown.Detail;
      else if(shown.Kind==Kind.OpenDraft)detail="Open the text saved in the previous step. Nothing is sent.";
      else if(shown.Kind==Kind.Calculate)detail=shown.Detail+Environment.NewLine+"Open or bring forward one verified Microsoft Calculator window; clear its current expression, press the visible keypad buttons, and verify its result. No other app is controlled. Keep Calculator in Standard mode and foreground. Esc in VoxTandem or the global shortcut cancels further steps.";
      else if(shown.Kind==Kind.SaveCalendar)detail=shown.Detail+Environment.NewLine+shown.Date.ToString("D")+Environment.NewLine+"Save an .ics file only. No event is added to a calendar and no invitations are sent.";
      preview.Text=shown.Label+(detail.Length==0?"":Environment.NewLine+Environment.NewLine+detail);
      go.Enabled=true;stop.Enabled=true;undo.Enabled=notes.CanUndo;
      if(compact!=null&&(shown.Kind==Kind.SaveNote || shown.Kind==Kind.SaveDraft || shown.Kind==Kind.SaveCalendar || shown.Kind==Kind.Calculate))OpenPanel();
      SyncBar();
    }
    void Stop(){
      if(calcWork!=null){
        calcWork.Cancel();if(run!=null)run.Stop();PaintPlan();
        state.Text="STOP REQUESTED";preview.Text="Stopping Calculator control. A button already pressed is not undone.";
        SyncBar();return;
      }
      bool wasListening=listener!=null || narrator!=null || settle.Enabled;Quiet();
      if(run!=null && !run.Done){run.Stop();PaintPlan();Reset("STOPPED",run.Completed>0?"Remaining steps cancelled. Completed steps were not undone.":"No pending actions ran.");}
      else if(wasListening)Reset("STOPPED","The microphone is off.");
      command.Focus();
    }
    void Undo(){
      if(calcWork!=null)return;
      Quiet();
      if(run!=null && !run.Done)run.Stop();
      PaintPlan();
      try{Reset("NOTES",notes.Undo()?"Removed the last note created in this session.":"Nothing removed. The last note was changed or is missing.");}
      catch(Exception){Reset("NOTES","Couldn’t remove the note. Check the notes folder.");}
    }
    void Approve(){
      if(run==null || shown==null || calcWork!=null)return;
      if(shown.Kind==Kind.Calculate){RunCalculator();return;}
      bool continueVoice=voiceFlow;
      Quiet();
      voiceFlow=continueVoice;
      try{
        Step completed=run.Approve(shown,Perform);
        if(run.Done){voiceFlow=false;PaintPlan();Reset("DONE  /  "+run.Completed+" OF "+run.Count,(completed.Kind==Kind.MoveGame || completed.Kind==Kind.OpenGame)?boardFeedback:completed.Kind==Kind.SaveNote?"Saved to your local notes folder.":completed.Kind==Kind.OpenDraft?"Draft saved locally. Windows received the request to open it in Notepad.":completed.Kind==Kind.SaveCalendar?"Calendar export: "+Path.GetFileName(eventFile)+Environment.NewLine+"Use Open Notes folder to retrieve it. No invitations were sent.":"Windows received the launch request.");}
        else {ShowNext();if(voiceFlow)SpeakNext();}
      }catch(Exception err){
        Quiet();run.Stop();PaintPlan(); string message=err is System.ComponentModel.Win32Exception?"Windows couldn’t open that app or setting.":"Windows couldn’t complete that action.";
        Reset("STOPPED",message+" No remaining steps ran.");
      }
    }
    async void RunCalculator(){
      var intended=shown; var current=run; bool readResult=voiceFlow;
      Quiet();
      var stopScope=new CancellationTokenSource();
      calcWork=stopScope; stopScope.CancelAfter(11000);
      var token=stopScope.Token;
      go.Enabled=false;stop.Enabled=true;undo.Enabled=false;planButton.Enabled=false;command.ReadOnly=true;
      state.Text="WAITING FOR CALCULATOR";
      ShowBar(false);
      preview.Text="Approved: "+intended.Detail+Environment.NewLine+"If needed, switch to one Microsoft Calculator window in Standard mode. Keep it foreground.";
      SyncBar();
      // UI Automation is isolated from the WinForms UI thread. A stuck provider can
      // delay completion; Stop cancels every later invocation, not an in-flight COM call.
      var watchdog=new Timer{Interval=11300};
      watchdog.Tick+=(sender,args)=>{
        watchdog.Stop();
        if(!Object.ReferenceEquals(calcWork,stopScope))return;
        state.Text="CALCULATOR TIMED OUT";
        preview.Text="Time is up. VoxTandem will invoke no additional controls after any in-flight request returns.";
        SyncBar();
      };
      watchdog.Start();
      try{
        string result=await Task.Run(()=>{
          using(var target=CalculatorSurface.Connect(token)){
            target.Preflight(intended.Calculation,token);
            return CalculatorWorkflow.Run(intended.Calculation,target,token,(done,total)=>OnUi(()=>{
              if(!Object.ReferenceEquals(calcWork,stopScope)||token.IsCancellationRequested)return;
              state.Text="CALCULATOR  /  "+done+" OF "+total;
              preview.Text="Working on "+intended.Detail+" in Microsoft Calculator.";
              SyncBar();
            }));
          }
        });
        token.ThrowIfCancellationRequested();
        if(!Object.ReferenceEquals(run,current)||current.Stopped || closing)return;
        current.Approve(intended,_=>{});
        PaintPlan();Reset("VERIFIED IN CALCULATOR",intended.Detail+" = "+result+Environment.NewLine+"Read from the verified Microsoft Calculator window.");
        if(readResult && !closing)SpeakResult("Calculator shows "+result+".");
      }catch(OperationCanceledException){
        if(!closing){current.Stop();PaintPlan();Reset("STOPPED","Calculator control ended. Already-pressed buttons may have changed Calculator; no result was verified.");}
      }catch(InvalidOperationException e){
        if(!closing){current.Stop();PaintPlan();Reset("NOT VERIFIED",e.Message);}
      }catch(Exception){
        if(!closing){current.Stop();PaintPlan();Reset("NOT VERIFIED","Windows Calculator controls or package verification were unavailable. No result was verified.");}
      }finally{
        watchdog.Dispose();stopScope.Dispose();calcWork=null;
        if(!closing){command.ReadOnly=false;planButton.Enabled=true;SyncBar();}
      }
    }
    void SpeakResult(string text){
      try{
        var outgoing=new SpeechSynthesizer();narrator=outgoing;VoiceSettings.ApplyVoice(outgoing,voicePrefs);
        outgoing.SpeakCompleted+=(s,e)=>OnUi(()=>{
          if(!Object.ReferenceEquals(narrator,outgoing))return;
          narrator=null;outgoing.Dispose();talk.Text="Start listening";stop.Enabled=false;SyncBar();
        });
        talk.Text="Stop speaking";stop.Enabled=true;SyncBar();outgoing.SpeakAsync(text);
      }catch(Exception){Quiet();}
    }
    void Perform(Step step){
      string target;
      switch(step.Kind){
        case Kind.OpenGame:
          if(browserGame==null)browserGame=new BrowserGame();
          browserGame.Open();
          boardFeedback="Windows received the request to open VoxTandem 2048 in your browser.";
          return;
        case Kind.MoveGame:
          if(browserGame==null)throw new InvalidOperationException("Open VoxTandem 2048 first.");
          boardFeedback=browserGame.Move(step.Detail);
          return;

        case Kind.Calculator:target="calculator:";break;
        case Kind.Notepad:target=Path.Combine(Environment.SystemDirectory,"notepad.exe");break;
        case Kind.Clock:target="ms-clock:";break;
        case Kind.Display:target="ms-settings:display";break;
        case Kind.Sound:target="ms-settings:sound";break;
        case Kind.Bluetooth:target="ms-settings:bluetooth";break;
        case Kind.Wifi:target="ms-settings:network-wifi";break;
        case Kind.Notifications:target="ms-settings:notifications";break;
        case Kind.TextSize:target="ms-settings:easeofaccess-display";break;
        case Kind.Notes:Directory.CreateDirectory(notes.Folder);target=notes.Folder;break;
        case Kind.SaveNote:notes.Save(step.Detail);return;
        case Kind.SaveCalendar:eventFile=notes.SaveCalendar(step.Detail,step.Date);return;
        case Kind.SaveDraft:savedDraft=notes.Save(step.Detail);return;
        case Kind.OpenDraft:
          notes.OpenDraft(savedDraft,file=>{
            var executable=Path.Combine(Environment.SystemDirectory,"notepad.exe");
            Process.Start(new ProcessStartInfo(executable,"\""+file+"\""){UseShellExecute=false});
          });
          return;
        default:throw new InvalidOperationException();
      }
      Process.Start(new ProcessStartInfo(target){UseShellExecute=true});
    }
    [STAThread] public static void Main(){
      Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new CommandBar());
    }
  }
}

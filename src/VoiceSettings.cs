using System;
using System.Drawing;
using System.Speech.Synthesis;
using System.Windows.Forms;

namespace Sayline {
  internal sealed class VoiceSettings:Form {
    static readonly Color Ink=ColorTranslator.FromHtml("#102623"), Ivory=ColorTranslator.FromHtml("#F7F7EE"), Lime=ColorTranslator.FromHtml("#D9F38F"), Muted=ColorTranslator.FromHtml("#AFC5BA"), Surface=ColorTranslator.FromHtml("#24433B");
    readonly ComboBox voices=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,AccessibleName="Installed Windows reply voice"};
    readonly TrackBar pace=new TrackBar{Minimum=-3,Maximum=3,TickFrequency=1,Dock=DockStyle.Fill,AccessibleName="Reply pace"};
    readonly Label paceText, status;
    readonly Button play;
    SpeechSynthesizer sample;
    bool microphoneOff;
    public VoicePreferences Selection {get;private set;}
    public VoiceSettings(VoicePreferences current, bool safe) {
      microphoneOff=safe;
      Text="VoxTandem voice settings";ClientSize=new Size(475,342);MinimumSize=new Size(470,376);MaximizeBox=false;MinimizeBox=false;
      AutoScaleMode=AutoScaleMode.Dpi;StartPosition=FormStartPosition.CenterParent;
      Font=new Font("Segoe UI",10);BackColor=Ink;ForeColor=Ivory;ShowInTaskbar=false;
      var layout=new TableLayoutPanel{ColumnCount=1,RowCount=8,Dock=DockStyle.Fill,Padding=new Padding(20,14,20,14)};
      foreach(var h in new[]{41,36,24,39,26,45,-1,47})layout.RowStyles.Add(h<0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
      Controls.Add(layout);
      layout.Controls.Add(Line("Choose a reply voice.",19,Ivory,true),0,0);
      layout.Controls.Add(Line("Choose an installed Windows voice for spoken replies. The microphone stays off here.",9,Muted,false),0,1);
      layout.Controls.Add(Line("REPLY VOICE",9,Lime,true),0,2);layout.Controls.Add(voices,0,3);
      paceText=Line("",9,Lime,true);layout.Controls.Add(paceText,0,4);layout.Controls.Add(pace,0,5);
      status=Line("",9,Muted,false);layout.Controls.Add(status,0,6);
      var controls=new FlowLayoutPanel{Dock=DockStyle.Fill,Margin=new Padding(0),WrapContents=false};
      play=Button("Preview voice",false,Preview);var apply=Button("Use this voice",true,Apply);var cancel=Button("Cancel",false,()=>{DialogResult=DialogResult.Cancel;Close();});
      controls.Controls.Add(play);controls.Controls.Add(apply);controls.Controls.Add(cancel);layout.Controls.Add(controls,0,7);
      AcceptButton=apply;
      voices.Items.Add("Windows default");
      try{
        using(var probe=new SpeechSynthesizer()){
          foreach(var item in probe.GetInstalledVoices())if(item.Enabled)voices.Items.Add(item.VoiceInfo.Name);
        }
      }catch(Exception){status.Text="Windows voice discovery failed. You can keep using typed commands.";}
      int match=voices.Items.IndexOf(current.VoiceName); voices.SelectedIndex=match>0?match:0;
      pace.Value=current.Pace;pace.ValueChanged+=(s,e)=>RenderPace();RenderPace();
      if(!microphoneOff){play.Enabled=false;status.Text="The microphone has not been released. Close this dialog and press Stop.";}
      else if(voices.Items.Count==1 && status.Text.Length==0)status.Text="No selectable installed voice was found. Windows default may still work.";
    }
    static Label Line(string text,float size,Color color,bool bold){return new Label{Text=text,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill,Margin=new Padding(0)};}
    static Button Button(string text,bool accent,Action click){
      var btn=new Button{Text=text,AutoSize=true,MinimumSize=new Size(90,38),Padding=new Padding(7,0,7,0),Margin=new Padding(0,0,6,0),FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold),BackColor=accent?Lime:Surface,ForeColor=accent?Ink:Ivory,UseVisualStyleBackColor=false};
      btn.FlatAppearance.BorderSize=0;btn.Click+=(s,e)=>click();return btn;
    }
    void RenderPace(){paceText.Text="REPLY PACE  /  "+(pace.Value==0?"NORMAL":pace.Value<0?"SLOWER "+(-pace.Value):"FASTER "+pace.Value);}
    VoicePreferences ReadChoice(){return new VoicePreferences(voices.SelectedIndex>0?Convert.ToString(voices.SelectedItem):null,pace.Value);}
    internal static void ApplyVoice(SpeechSynthesizer engine,VoicePreferences prefs){
      if(prefs.VoiceName.Length>0){
        try{engine.SelectVoice(prefs.VoiceName);}catch(ArgumentException){}catch(InvalidOperationException){}
      }
      engine.Rate=prefs.Pace;
      engine.SetOutputToDefaultAudioDevice();
    }
    void Preview(){
      if(!microphoneOff)return;
      if(sample!=null){StopSample();status.Text="Preview stopped. Microphone is off.";return;}
      try{
        var speaker=new SpeechSynthesizer();
        sample=speaker;
        ApplyVoice(speaker,ReadChoice());
        speaker.SpeakCompleted+=(s,e)=>{
          if(IsDisposed || !IsHandleCreated)return;
          try{BeginInvoke((Action)(()=>{
            if(!Object.ReferenceEquals(sample,speaker))return;
            StopSample();status.Text=e.Error==null?"Preview finished. Microphone is off.":"Windows could not play this voice.";
          }));}catch(InvalidOperationException){}
        };
        play.Text="Stop preview";status.Text="Playing a sample. Microphone is off.";
        speaker.SpeakAsync("Hi, this is Vox Tandem. I’ll read back the next step and wait for your approval.");
      }catch(Exception){StopSample();status.Text="Windows could not play this voice. The microphone is off.";}
    }
    void StopSample(){
      var current=sample;sample=null;
      if(current!=null){try{current.SpeakAsyncCancelAll();}catch(InvalidOperationException){}finally{current.Dispose();}}
      if(!play.IsDisposed)play.Text="Preview voice";
    }
    void Apply(){StopSample();Selection=ReadChoice();DialogResult=DialogResult.OK;Close();}
    protected override bool ProcessCmdKey(ref Message msg,Keys keys){
      if(keys==Keys.Escape && sample!=null){StopSample();status.Text="Preview stopped. Microphone is off.";return true;}
      if(keys==Keys.Escape){DialogResult=DialogResult.Cancel;Close();return true;}
      return base.ProcessCmdKey(ref msg,keys);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){StopSample();base.OnFormClosing(e);}
  }
}

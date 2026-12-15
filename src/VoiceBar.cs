using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sayline {
  public sealed class VoiceBar:Form {
    static readonly Color Ink=ColorTranslator.FromHtml("#102623"), Ivory=ColorTranslator.FromHtml("#F7F7EE"), Lime=ColorTranslator.FromHtml("#D9F38F"), Teal=ColorTranslator.FromHtml("#24433b");
    readonly Label status;
    readonly VoiceWave meter=new VoiceWave{Width=70,Height=46,Margin=new Padding(0)};
    readonly Button listen,stop,expand;
    public VoiceBar(Action toggle,Action cancel,Action review) {
      Text="VoxTandem voice bar"; ShowInTaskbar=false; FormBorderStyle=FormBorderStyle.None;
      TopMost=true; AutoScaleMode=AutoScaleMode.Dpi; BackColor=Ink; ForeColor=Ivory;
      StartPosition=FormStartPosition.Manual; ClientSize=new Size(510,66);
      var layout=new TableLayoutPanel{RowCount=1,ColumnCount=5,Dock=DockStyle.Fill,Padding=new Padding(9),Margin=new Padding(0)};
      layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,70)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
      layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,76));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,64));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,70));
      layout.Controls.Add(meter,0,0);
      status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Font=new Font("Segoe UI",9,FontStyle.Bold),ForeColor=Ivory,Margin=new Padding(0,0,7,0),AccessibleName="VoxTandem voice and action status"};
      layout.Controls.Add(status,1,0);listen=Button("Talk",Lime,Ink,toggle);stop=Button("Stop",Teal,Ivory,cancel);expand=Button("Review",Teal,Ivory,review);
      layout.Controls.Add(listen,2,0); layout.Controls.Add(stop,3,0); layout.Controls.Add(expand,4,0);
      Controls.Add(layout);
      Shown+=(s,e)=>PositionOnScreen();
    }
    static Button Button(string name,Color bg,Color fg,Action action) {
      var b=new Button{Text=name,AccessibleName=name,Font=new Font("Segoe UI",9,FontStyle.Bold),Dock=DockStyle.Fill,Margin=new Padding(3),FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=fg,UseVisualStyleBackColor=false};
      b.FlatAppearance.BorderSize=0; b.Click+=(s,e)=>action(); return b;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
    public void PositionOnScreen(){
      var area=Screen.FromPoint(Cursor.Position).WorkingArea;
      Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Bottom-Height-22);
    }
    public void Sync(string phase,string progress,bool listening,int level,bool cancelable,bool ready){
      string shortPhase=phase;
      int slash=phase.IndexOf("  /  ",StringComparison.Ordinal);
      if(slash>=0 && !phase.StartsWith("DONE",StringComparison.Ordinal))shortPhase=phase.Substring(0,slash);
      if(shortPhase.StartsWith("READING",StringComparison.Ordinal))shortPhase="READBACK";
      if(shortPhase.StartsWith("MICROPHONE STARTING",StringComparison.Ordinal))shortPhase="READYING MIC";
      status.Text="VOXTANDEM  /  "+shortPhase+(String.IsNullOrEmpty(progress)?"":"\n"+progress);
      meter.Set(listening,level);
      listen.Text=listening?"Listening":"Talk";
      stop.Enabled=cancelable;
      expand.Text=ready?"Review":"Open";
    }
  }
}

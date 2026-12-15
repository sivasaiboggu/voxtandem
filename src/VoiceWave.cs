using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sayline {
  public sealed class VoiceWave:Control {
    static readonly Color Idle=ColorTranslator.FromHtml("#527670"), Live=ColorTranslator.FromHtml("#d9f38f");
    readonly int[] bars={4,7,12,18,24,32,21,27,16,11,6,4};
    readonly Timer animation=new Timer{Interval=54};
    int phase,level;
    public bool Active{get;private set;}
    public VoiceWave(){
      SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
      BackColor=ColorTranslator.FromHtml("#102623"); TabStop=false; AccessibleName="Microphone indicator";
      animation.Tick+=(s,e)=>{phase++;Invalidate();};
    }
    public void Set(bool active,int actual){
      Active=active;level=Math.Max(0,Math.Min(actual,100));
      if(active && SystemInformation.UIEffectsEnabled){if(!animation.Enabled)animation.Start();}else animation.Stop();
      Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      float cx=(ClientSize.Width-72)/2f,cy=ClientSize.Height/2f;
      using(var pen=new Pen(Active?Live:Idle,2.3f)){
        pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
        for(int i=0;i<bars.Length;i++){
          double mod=Active && SystemInformation.UIEffectsEnabled?0.38+level/165.0+0.17*Math.Sin(phase*.34+i*.69):.42;
          float y=(float)(bars[i]*mod/2.0), x=cx+i*6.5f;g.DrawLine(pen,x,cy-y,x,cy+y);
        }
      }
    }
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
  }
}

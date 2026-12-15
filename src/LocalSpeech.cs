using System;
using System.Speech.Recognition;

namespace Sayline {
  public sealed class LocalSpeech : IDisposable {
    SpeechRecognitionEngine engine;
    public void Start(bool approval, Action<int> level, Action<string, string> completed) {
      var recognizers=SpeechRecognitionEngine.InstalledRecognizers();
      RecognizerInfo selected=null;
      var preferred=System.Globalization.CultureInfo.CurrentUICulture;
      foreach(var info in recognizers) {
        if(info.Culture.TwoLetterISOLanguageName!="en")continue;
        if(selected==null)selected=info;
        if(String.Equals(info.Culture.Name,preferred.Name,StringComparison.OrdinalIgnoreCase)){selected=info;break;}
      }
      if(selected==null)throw new InvalidOperationException("Install a Windows English speech pack.");
      engine=new SpeechRecognitionEngine(selected);
      engine.InitialSilenceTimeout=TimeSpan.FromSeconds(5);
      engine.BabbleTimeout=TimeSpan.FromSeconds(6);
      engine.EndSilenceTimeout=TimeSpan.FromMilliseconds(450);
      engine.LoadGrammar(new DictationGrammar());
      engine.SetInputToDefaultAudioDevice();
      engine.AudioLevelUpdated+=(s,e)=>level(e.AudioLevel);
      engine.RecognizeCompleted+=(s,e)=>{
        if(e.Cancelled)return;
        if(e.Error!=null){completed(null,"Dictation was interrupted. Try again or use Windows + H.");return;}
        if(e.Result==null || e.Result.Confidence<(approval?0.84f:0.42f)){completed(null,"I didn’t catch that. Try again or type your request.");return;}
        if(approval){
          string top=Planner.Approval(e.Result.Text);
          if(top=="approve")
            foreach(var alt in e.Result.Alternates){
              if(alt.Confidence>0.75f && alt.Confidence>=e.Result.Confidence-0.10f && Planner.Approval(alt.Text)!="approve"){
                completed(null,"That approval was ambiguous. Please use the button or try again.");return;
              }
            }
        }
        completed(e.Result.Text,null);
      };
      engine.RecognizeAsync(RecognizeMode.Single);
    }
    public void Dispose() {
      var active=engine;engine=null;
      if(active==null)return;
      try { active.RecognizeAsyncCancel(); } catch(InvalidOperationException) {}
      finally { active.Dispose(); }
    }
  }
}

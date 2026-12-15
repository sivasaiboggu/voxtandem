using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Sayline {
  internal sealed class CalculatorSurface:ICalculatorSurface, IDisposable {
    const string Family="Microsoft.WindowsCalculator_8wekyb3d8bbwe";
    const uint QueryLimited=0x1000, Synchronize=0x00100000;
    readonly IntPtr subject,frame,proc;
    readonly uint pid;
    readonly AutomationElement root;
    static readonly HashSet<string> SafeButtons=new HashSet<string>(StringComparer.Ordinal){
      "clearButton","plusButton","minusButton","multiplyButton","divideButton","equalButton",
      "num0Button","num1Button","num2Button","num3Button","num4Button","num5Button","num6Button","num7Button","num8Button","num9Button"
    };
    delegate bool WindowProc(IntPtr h,IntPtr context);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowProc cb,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h,WindowProc cb,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint how);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int capacity);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h,uint delay);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetPackageFamilyName(IntPtr h,ref uint len,StringBuilder name);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool QueryFullProcessImageName(IntPtr h,uint flags,StringBuilder name,ref uint length);
    static uint Owner(IntPtr h){uint id;GetWindowThreadProcessId(h,out id);return id;}
    static bool IsCalc(IntPtr handle){
      if(handle==IntPtr.Zero || WaitForSingleObject(handle,0)!=258)return false;
      uint length=256;var family=new StringBuilder((int)length);
      length=256;
      if(GetPackageFamilyName(handle,ref length,family)!=0 || !String.Equals(family.ToString(),Family,StringComparison.OrdinalIgnoreCase))return false;
      uint size=8192;var image=new StringBuilder((int)size);
      if(!QueryFullProcessImageName(handle,0,image,ref size))return false;
      string leaf=Path.GetFileName(image.ToString());
      return String.Equals(leaf,"CalculatorApp.exe",StringComparison.OrdinalIgnoreCase) || String.Equals(leaf,"Calculator.exe",StringComparison.OrdinalIgnoreCase);
    }
    static List<IntPtr> EnumerateWindows(){
      var hits=new List<IntPtr>();var seen=new HashSet<IntPtr>();
      Action<IntPtr> consider=h=>{
        if(!IsWindowVisible(h)||!seen.Add(h))return;
        uint p=Owner(h);if(p==0 || p==GetOwnProcess())return;
        IntPtr candidate=OpenProcess(QueryLimited|Synchronize,false,p);
        if(candidate==IntPtr.Zero)return;
        try {if(IsCalc(candidate))hits.Add(h);}finally{CloseHandle(candidate);}
      };
      EnumWindows((h,data)=>{
        if(!IsWindowVisible(h))return true;
        consider(h);
        var name=new StringBuilder(128);GetClassName(h,name,128);
        if(name.ToString()=="ApplicationFrameWindow"){
          EnumChildWindows(h,(child,ignored)=>{
            var cls=new StringBuilder(128);GetClassName(child,cls,128);
            if(cls.ToString()=="Windows.UI.Core.CoreWindow" || cls.ToString()=="Microsoft.UI.Content.DesktopChildSiteBridge")consider(child);
            return true;
          },IntPtr.Zero);
        }
        return true;
      },IntPtr.Zero);
      return hits;
    }
    [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
    static uint GetOwnProcess(){return GetCurrentProcessId();}
    CalculatorSurface(IntPtr h,CancellationToken stop) {
      subject=h;frame=GetAncestor(h,2);pid=Owner(h);if(pid==0)throw new InvalidOperationException("Calculator closed before VoxTandem could connect.");
      proc=OpenProcess(QueryLimited|Synchronize,false,pid);
      try{
        Check(stop);root=AutomationElement.FromHandle(subject);
        if(root==null || root.Current.ProcessId!=(int)pid)throw new InvalidOperationException("Couldn't bind to the verified Calculator window.");
      } catch {if(proc!=IntPtr.Zero)CloseHandle(proc);throw;}
    }
    public static CalculatorSurface Connect(CancellationToken stop){
      bool launchIssued=false, focusAsked=false;
      for(int attempt=0;attempt<28;attempt++){
        stop.ThrowIfCancellationRequested();
        var hits=EnumerateWindows();
        stop.ThrowIfCancellationRequested();
        if(hits.Count>1)throw new InvalidOperationException("More than one Calculator surface matched. Close other Calculator windows and try again.");
        if(hits.Count==1){
          var target=hits[0];
          IntPtr rootHandle=GetAncestor(target,2);
          if(rootHandle==GetForegroundWindow())return new CalculatorSurface(target,stop);
          if(!focusAsked && rootHandle!=IntPtr.Zero){
            uint p=Owner(target); IntPtr verify=OpenProcess(QueryLimited|Synchronize,false,p);
            try{
              stop.ThrowIfCancellationRequested();
              if(IsCalc(verify) && Owner(target)==p && GetAncestor(target,2)==rootHandle){
                SetForegroundWindow(rootHandle);focusAsked=true;
              }
            }finally{if(verify!=IntPtr.Zero)CloseHandle(verify);}
          }
        } else if(!launchIssued){
          stop.ThrowIfCancellationRequested();
          using(var launched=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"calc.exe")){UseShellExecute=false})){}
          launchIssued=true;
        }
        if(stop.WaitHandle.WaitOne(160))stop.ThrowIfCancellationRequested();
      }
      throw new InvalidOperationException("Couldn't connect to one foreground Windows Calculator window. Open Microsoft Calculator in Standard mode and try again.");
    }
    public void Check(CancellationToken stop){
      stop.ThrowIfCancellationRequested();
      if(frame==IntPtr.Zero || !IsWindowVisible(subject) || GetAncestor(subject,2)!=frame || Owner(subject)!=pid || !IsCalc(proc) || GetForegroundWindow()!=frame)
        throw new InvalidOperationException("Calculator lost focus or changed. No further controls were invoked.");
    }
    AutomationElement Unique(string id,ControlType type,CancellationToken stop){
      Check(stop);
      Condition idCondition=new PropertyCondition(AutomationElement.AutomationIdProperty,id);
      var matches=root.FindAll(TreeScope.Descendants,idCondition);
      AutomationElement matched=null;
      foreach(AutomationElement item in matches){
        stop.ThrowIfCancellationRequested();
        var info=item.Current;
        if(info.ProcessId!=(int)pid || info.IsOffscreen || (type!=null && info.ControlType!=type))continue;
        if(matched!=null)throw new InvalidOperationException("Calculator reported duplicate controls. No further controls were invoked.");
        matched=item;
      }
      if(matched==null)throw new InvalidOperationException("Expected Calculator controls weren't available. Switch Calculator to Standard mode and show the full keypad.");
      return matched;
    }
    public void Preflight(CalculatorPlan plan,CancellationToken stop){
      foreach(string id in new HashSet<string>(plan.Buttons())) {
        var item=Unique(id,ControlType.Button,stop);object mode;
        if(!SafeButtons.Contains(id)||!item.Current.IsEnabled||!item.TryGetCurrentPattern(InvokePattern.Pattern,out mode))
          throw new InvalidOperationException("A required Calculator button was disabled or could not be invoked.");
      }
      Unique("CalculatorResults",null,stop);
    }
    public void Invoke(string button,CancellationToken stop){
      if(!SafeButtons.Contains(button))throw new InvalidOperationException("That Calculator action is not allowed.");
      var item=Unique(button,ControlType.Button,stop);object mode;
      if(!item.Current.IsEnabled||!item.TryGetCurrentPattern(InvokePattern.Pattern,out mode))
        throw new InvalidOperationException("A Calculator button became unavailable. No further controls were invoked.");
      Check(stop);
      if(item.Current.ProcessId!=(int)pid || !String.Equals(item.Current.AutomationId,button,StringComparison.Ordinal))throw new InvalidOperationException("The intended Calculator control changed.");
      Check(stop);
      ((InvokePattern)mode).Invoke();
      if(stop.WaitHandle.WaitOne(48))stop.ThrowIfCancellationRequested();
    }
    public string Expression(CancellationToken stop){var el=Unique("CalculatorExpression",null,stop);return el.Current.Name??"";}
    public string Result(CancellationToken stop){var el=Unique("CalculatorResults",null,stop);return el.Current.Name??"";}
    public void Dispose(){if(proc!=IntPtr.Zero)CloseHandle(proc);}
  }
}

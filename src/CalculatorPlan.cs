using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Sayline {
  public sealed class CalculatorPlan {
    public readonly string Expression;
    public readonly long Expected;
    readonly string left,right,symbol;
    readonly List<string> buttonIds;
    CalculatorPlan(string l,string op,string r,long expected,string opId){
      Expected=expected;Expression=l+" "+op+" "+r;left=l;right=r;symbol=op;
      buttonIds=new List<string>();buttonIds.Add("clearButton");
      foreach(char c in l)buttonIds.Add(Digit(c));buttonIds.Add(opId);
      foreach(char c in r)buttonIds.Add(Digit(c));buttonIds.Add("equalButton");
    }
    static string Digit(char c){return "num"+c+"Button";}
    public static CalculatorPlan Parse(string raw){
      if(String.IsNullOrEmpty(raw)||raw.Length>100)throw new FormatException("Use two whole numbers and one operator, for example 12 + 7.");
      string words=raw.Trim().TrimEnd('.','!','?');
      words=Regex.Replace(words,@"\s+(plus|minus|times|multiplied by|divided by|over)\s+",m=>{
        string word=m.Groups[1].Value.ToLowerInvariant();
        return word=="plus"?"+":word=="minus"?"-":word=="times"||word=="multiplied by"?"*":"/";
      },RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
      words=words.Replace('×','*').Replace('÷','/').Replace('−','-');
      var m1=Regex.Match(words,@"^([0-9]{1,5})\s*([+*/-])\s*([0-9]{1,5})$",RegexOptions.CultureInvariant);
      if(!m1.Success)throw new FormatException("Use two whole numbers of up to five digits and one of +, -, ×, ÷.");
      long a=Int64.Parse(m1.Groups[1].Value,CultureInfo.InvariantCulture), b=Int64.Parse(m1.Groups[3].Value,CultureInfo.InvariantCulture),result;
      string op=m1.Groups[2].Value,id;
      switch(op){
        case "+":id="plusButton";result=a+b;break;
        case "-":id="minusButton";result=a-b;break;
        case "*":id="multiplyButton";result=a*b;break;
        case "/":
          if(b==0 || a%b!=0)throw new FormatException("This Calculator preview supports only exact whole-number division and cannot divide by zero.");
          id="divideButton";result=a/b;break;
        default:throw new FormatException("Unsupported operator.");
      }
      if(Math.Abs(result)>999999999)throw new FormatException("Choose a result with no more than nine digits.");
      return new CalculatorPlan(a.ToString(CultureInfo.InvariantCulture),op,b.ToString(CultureInfo.InvariantCulture),result,id);
    }
    static string LocalDigits(string value){
      var result=new StringBuilder();
      foreach(char c in value??""){
        if(Char.IsDigit(c)){int digit=(int)Char.GetNumericValue(c);if(digit>=0 && digit<=9){result.Append((char)('0'+digit));continue;}}
        result.Append(c=='−'?'-':c=='×'?'*':c=='÷'?'/':c);
      }
      return result.ToString();
    }
    static bool NumberMatches(string raw,string expected) {
      string candidate=LocalDigits(raw.Trim());
      if(candidate==expected)return true;
      var culture=CultureInfo.CurrentCulture;
      long number;
      if(!Int64.TryParse(expected,NumberStyles.Integer,CultureInfo.InvariantCulture,out number))return false;
      return candidate==number.ToString("N0",culture);
    }
    public bool MatchesExpression(string actual){
      var m=Regex.Match(LocalDigits(actual),@"(?<left>[0-9][0-9.,'  ٬]*)\s*(?<op>[+*/-])\s*(?<right>[0-9][0-9.,'  ٬]*)\s*=\s*$",RegexOptions.CultureInvariant);
      if(!m.Success || m.Index>0 && Char.IsDigit(LocalDigits(actual)[m.Index-1]))return false;
      string prefix=LocalDigits(actual).Substring(0,m.Index);
      if(Regex.IsMatch(prefix,@"[0-9+*/]"))return false;
      return m.Groups["op"].Value==symbol && NumberMatches(m.Groups["left"].Value,left) && NumberMatches(m.Groups["right"].Value,right);
    }
    public bool MatchesResult(string actual){
      var m=Regex.Match(LocalDigits(actual),@"(?<result>-?[0-9][0-9.,'  ٬]*)\s*$",RegexOptions.CultureInvariant);
      if(!m.Success || Regex.IsMatch(LocalDigits(actual).Substring(0,m.Index),@"[0-9+*/-]"))return false;
      return NumberMatches(m.Groups["result"].Value,Expected.ToString(CultureInfo.InvariantCulture));
    }
    public string[] Buttons(){return buttonIds.ToArray();}
  }
  public interface ICalculatorSurface {
    void Check(CancellationToken stop);
    void Invoke(string button,CancellationToken stop);
    string Expression(CancellationToken stop);
    string Result(CancellationToken stop);
  }
  public static class CalculatorWorkflow {
    public static string Run(CalculatorPlan plan,ICalculatorSurface surface,CancellationToken stop,Action<int,int> progress){
      var ids=plan.Buttons();
      for(int i=0;i<ids.Length;i++){
        stop.ThrowIfCancellationRequested();surface.Check(stop);
        surface.Invoke(ids[i],stop);
        if(progress!=null)progress(i+1,ids.Length);
      }
      for(int attempt=0;attempt<20;attempt++){
        stop.ThrowIfCancellationRequested();surface.Check(stop);
        string observedExpression=surface.Expression(stop);
        string observedResult=surface.Result(stop);
        if(plan.MatchesExpression(observedExpression) && plan.MatchesResult(observedResult))
          return plan.Expected.ToString(CultureInfo.InvariantCulture);
        if(stop.WaitHandle.WaitOne(60))stop.ThrowIfCancellationRequested();
      }
      throw new InvalidOperationException("Calculator did not show the approved expression and matching result. No result was reported.");
    }
  }
}

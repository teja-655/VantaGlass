using System;
using System.Collections.Generic;
namespace VantaGlass
{
    internal static class MaterialChecks
    {
        sealed class Bar:NativeStyle
        {
            internal uint Owner=7;
            internal TaskbarAccent Current=new TaskbarAccent{State=1,Color=987};
            internal string ConflictText;
            internal override string Conflict(bool bar){return ConflictText;}
            internal override Dictionary<IntPtr,uint> Taskbars(){return new Dictionary<IntPtr,uint>{{new IntPtr(25),Owner}};}
            internal override TaskbarAccent? Read(IntPtr hwnd){return Current;}
            internal override bool Write(IntPtr hwnd,TaskbarAccent value){Current=value;return true;}
        }
        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception("Material - "+name);count++;};
            foreach(var name in new[]{"Frost","Tint"}){
                foreach(int alpha in new[]{1,10,50,75,100}){
                    var next=TaskbarAccent.Create(name,"#DD4466",alpha);
                    check((next.Color>>24)==(alpha*255+50)/100,"alpha");
                    check(next.State==(name=="Tint"?2:4),"policy");
                }
            }
            var api=new Bar();var old=api.Current;
            using(var p=new Personalization(api)){
                p.SetTaskbar("Clear",null);
                check(api.Current.Color==0&&p.TaskbarStyle=="Clear"&&p.LastMaterialApplied,"native clear");
                api.ConflictText="Busy";p.SetTaskbar("Clear",null);
                check(!p.LastMaterialApplied && p.TaskbarStyle=="Clear","declined retry does not start another timer");
                api.ConflictText=null;
                p.SetTaskbar("Tint","#FF0011",100);
                check((api.Current.Color>>24)==255,"native tint");
                p.SetTaskbar("Windows",null);check(api.Current.Equals(old),"original restored");
                p.SetTaskbar("Clear",null);api.Current.State=22;p.SetTaskbar("Windows",null);
                check(api.Current.State==22,"keep another editor's change");
                api.ConflictText="In use";check(p.SetTaskbar("Clear",null)=="In use" && api.Current.State==22,"conflict guard");
                api.ConflictText=null;p.SetTaskbar("Frost",null);api.Owner++;api.Current.State=44;
            }
            check(api.Current.State==44,"skip stale window");
            return count;
        }
    }
}

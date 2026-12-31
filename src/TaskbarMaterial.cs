using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        DateTime materialEnd;
        string requestedMaterial="",draftMaterial,draftInk;
        int draftIntensity;
        Button releaseMaterial;
        bool TryingMaterial {get{return materialEnd!=DateTime.MinValue;}}
        void UpdateTaskbarMaterial(bool changed)
        {
            if(test || TryingMaterial)return;
            string name=o.Enabled?o.Taskbar:"Windows";
            string inkColor=o.TaskbarTint=="Scene"?Tint:o.TaskbarTint;
            string key=name=="Windows"?"Windows":name+inkColor+o.TaskbarStrength;
            if(requestedMaterial==key && style.TaskbarStyle==name)return;
            requestedMaterial=key;
            if(name=="Windows" && style.TaskbarStyle=="Windows")return;
            Say(style.SetTaskbar(name,inkColor,o.TaskbarStrength));
        }
        void EndMaterial()
        {
            if(test || !TryingMaterial)return;
            materialEnd=DateTime.MinValue;
            requestedMaterial="";
            string result=style.SetTaskbar("Windows",null);
            Say(result);
            if(o.Enabled && o.Taskbar!="Windows")UpdateTaskbarMaterial(true);
            if(page==15)Navigate(15,true);
        }
        void MaterialTick()
        {
            if(!TryingMaterial)return;
            int left=(int)Math.Ceiling((materialEnd-DateTime.UtcNow).TotalSeconds);
            if(left<=0)EndMaterial();
            else if(releaseMaterial!=null && page==15)releaseMaterial.Content="End test   "+left+" s";
        }
        void PreviewMaterial()
        {
            if(test || TryingMaterial || draftMaterial=="Windows" || previewActive)return;
            string accent=draftInk=="Scene"?Tint:draftInk;
            string result=style.SetTaskbar(draftMaterial,accent,draftIntensity);
            if(style.LastMaterialApplied){
                materialEnd=DateTime.UtcNow.AddSeconds(20);
                Navigate(15,true);
            }
            Say(result);
        }
        void StoreMaterial()
        {
            if(test || previewActive)return;
            if(TryingMaterial)EndMaterial();
            o.Taskbar=draftMaterial;o.TaskbarStrength=draftIntensity;o.TaskbarTint=draftInk;
            requestedMaterial="";
            Save();
            if(o.Enabled){
                if(o.Taskbar=="Windows" && style.TaskbarStyle=="Windows")Say("Windows controls the taskbar.");
                UpdateTaskbarMaterial(true);
            }else Say("Saved. This material activates with Start desktop and releases on stop.");
            Navigate(15,true);
        }
        Button MaterialButton(string label,string name,bool chosen,Action change)
        {
            var b=Btn(label,()=>{change();Navigate(15,true);},false,chosen);
            b.Padding=new Thickness(11,7,11,7);
            b.IsEnabled=!TryingMaterial&&!previewActive;
            AutomationProperties.SetName(b,name);
            return Space(b,5);
        }
        void MaterialPanel()
        {
            if(draftMaterial==null){draftMaterial=o.Taskbar;draftInk=o.TaskbarTint;draftIntensity=o.TaskbarStrength;}
            var buttons=Row();
            foreach(string name in new[]{"Windows","Clear","Frost","Tint"}){
                buttons.Children.Add(MaterialButton(name,"Material "+name,name==draftMaterial,()=>{
                    draftMaterial=name;draftIntensity=-1;
                }));
            }
            var title=Stack(Text("Explorer taskbar material",16,ink,true),Space(Text("Applies to the real taskbar while VantaGlass runs.",13,mute),0,3));
            var panelBody=Stack(Pair(title,buttons));
            if(draftMaterial=="Tint"){
                var tints=Row();
                foreach(string label in new[]{"Scene","Crimson","Indigo","Ice","Jade"}){
                    string hex=label=="Scene"?"Scene":label=="Crimson"?"#F73151":label=="Indigo"?"#9676FF":label=="Ice"?"#5FD9FF":"#55EABA";
                    var tint=MaterialButton(label,"Material color "+label,draftInk==hex,()=>draftInk=hex);
                    if(hex!="Scene")tint.Foreground=Paint(hex);
                    tints.Children.Add(tint);
                }
                panelBody.Children.Add(Space(Pair(Text("Tint color",14,ink,true),tints),0,11));
            }
            if(draftMaterial=="Frost"||draftMaterial=="Tint"){
                int value=draftIntensity<0?(draftMaterial=="Tint"?80:52):draftIntensity;
                var number=Text(value+"%",14,"#FFC1D1",true);number.Width=48;
                var bar=new Slider{Width=350,Minimum=1,Maximum=100,Value=value,TickFrequency=1,IsSnapToTickEnabled=true,IsEnabled=!TryingMaterial && !previewActive};
                AutomationProperties.SetName(bar,"Material intensity");
                bar.ValueChanged+=delegate{draftIntensity=(int)bar.Value;number.Text=draftIntensity+"%";};
                panelBody.Children.Add(Space(Pair(Text("Tint intensity",14,ink,true),Row(bar,Space(number,14))),0,13));
            }
            releaseMaterial=TryingMaterial?Btn("End test",EndMaterial):Btn("Try 20 s",PreviewMaterial);
            releaseMaterial.IsEnabled=TryingMaterial || (!previewActive && draftMaterial!="Windows");
            var store=Btn("Save material",StoreMaterial);store.IsEnabled=!previewActive;
            var hint=Text("Separate from Windows layout changes. Windows 11 may ignore this material. Try Colors & glass for system transparency.",12,mute);
            hint.TextWrapping=TextWrapping.Wrap;
            panelBody.Children.Add(Space(Pair(Space(hint,0,0,18),Row(releaseMaterial,Space(store,8))),0,13));
            Body.Children.Add(Space(Box(panelBody),0,0,0,10));
        }
    }
}

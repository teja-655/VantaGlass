using System;
using System.Globalization;
using System.Linq;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public string ClockFace="Glass", NightFace="Cinema";
        public string ClockTint="Scene", NightTint="Scene";
        public string ClockFont="Segoe UI", ClockDate="Long", ClockCaption="", ClockZone="Off";
        public string ClockAnchor="Upper left", ClockCalendar="Click";
        public bool ClockOnly, ClockSeconds, ClockShortcuts=true, ClockLocked;
        public double ClockOpacity=1;

        internal static readonly string[] Faces={"Glass","Cinema","Analog","Flip","Stack","Outline"};
        internal static readonly string[] Fonts={"Segoe UI","Bahnschrift","Georgia","Consolas","Impact"};
        internal static readonly string[] Dates={"Long","Short","Weekday","Numeric","Off"};
        internal static readonly string[] Zones={"Off","UTC","London","New York","Delhi","Tokyo"};
        internal static readonly string[] Anchors={
            "Upper left","Upper center","Upper right","Middle left","Center","Middle right",
            "Lower left","Lower center","Lower right"
        };

        internal static bool ValidClockTint(string value)
        {
            uint rgb;
            return value=="Scene" || (value!=null && value.Length==7 && value[0]=='#' &&
                UInt32.TryParse(value.Substring(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb));
        }

        internal void ValidateClock()
        {
            if(!(Scale>=.45 && Scale<=2.75))Scale=1;
            if(!(ClockOpacity>=.35 && ClockOpacity<=1))ClockOpacity=1;
            if(!(X>=0 && X<=100000 && Y>=0 && Y<=100000))X=Y=-1;
            if(!Faces.Contains(ClockFace))ClockFace="Glass";
            if(!Faces.Contains(NightFace))NightFace="Cinema";
            if(!ValidClockTint(ClockTint))ClockTint="Scene";
            if(!ValidClockTint(NightTint))NightTint="Scene";
            if(!Fonts.Contains(ClockFont))ClockFont="Segoe UI";
            if(!Dates.Contains(ClockDate))ClockDate="Long";
            if(!Zones.Contains(ClockZone))ClockZone="Off";
            if(!Anchors.Contains(ClockAnchor))ClockAnchor="Upper left";
            if(ClockCalendar!="Click" && ClockCalendar!="Pinned" && ClockCalendar!="Off")ClockCalendar="Click";
            ClockCaption=(ClockCaption??"").Replace('\r',' ').Replace('\n',' ').Trim();
            if(ClockCaption.Length>64)
                ClockCaption=ClockCaption.Substring(0,Char.IsHighSurrogate(ClockCaption[63])?63:64);
        }

        // With the same wallpaper in both slots the clock still follows local time.
        internal bool NightClockAt(DateTime when)
        {
            if(ByTheme && (Override=="" || Until<=when.Ticks))return !Foreground.Light();
            if(Day!=Night && Until>when.Ticks && !String.IsNullOrEmpty(Override))
            {
                if(Override==Night)return true;
                if(Override==Day)return false;
            }
            return when<Boundary(when,true) || when>=Boundary(when,false);
        }

        internal string FaceTint(bool night,string sceneTint)
        {
            string value=night?NightTint:ClockTint;
            return value=="Scene"?sceneTint:value;
        }
    }
}

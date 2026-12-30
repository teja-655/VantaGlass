using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        const string OfficialRelease="https://github.com/HM-dev3/lite-wallpaper/releases/tag/v4.1.4";
        const string SetupUrl="https://github.com/HM-dev3/lite-wallpaper/releases/download/v4.1.4/LiteWallpaper-4.1.4-Setup.exe";
        internal const string OfficialDigest="06ace108dbb1a82ce285921605dd41bdf17a4b81648f035677c903bad9987b57";
        void OpenLiteRelease(){if(!test)Process.Start(new ProcessStartInfo(OfficialRelease){UseShellExecute=true});}
        void GetLite()
        {
            if(test || liteBusy)return;
            Process.Start(new ProcessStartInfo(SetupUrl){UseShellExecute=true});
            Say("Use your browser to save Lite Wallpaper 4.1.4. Click Check installer here before running it.");
        }
        internal static bool VerifySetup(string file)
        {
            using(var input=File.OpenRead(file))
            using(var sha=SHA256.Create()){
                if(input.Length!=17475072)return false;
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant()==OfficialDigest;
            }
        }
        async void CheckInstaller()
        {
            if(test || liteBusy)return;
            var choose=new Microsoft.Win32.OpenFileDialog{Title="Verify the original Lite Wallpaper 4.1.4 setup",Filter="Windows installer|*.exe"};
            if(choose.ShowDialog(win)!=true)return;
            string path=choose.FileName;
            liteBusy=true;
            try{
                liteMessage=await Task.Run(()=>VerifySetup(path))
                    ?"Checksum matches Lite Wallpaper 4.1.4. Run setup if you trust it, keep the default location, apply a scene, then refresh."
                    :"Checksum mismatch. Do not run this file. Download Lite Wallpaper 4.1.4 from the official release.";
            }catch(Exception){liteMessage="Could not read the file. Finish the download and try again.";}
            finally{
                liteBusy=false;
                if(!quitting && page==17){Navigate(17,true);Say(liteMessage);}
            }
        }
    }
}

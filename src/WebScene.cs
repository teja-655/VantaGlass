using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Rect = System.Drawing.Rectangle;

namespace VantaGlass
{
    // A saved page is a locally authorized choice. A dropped HTML file or a URL
    // in a shared look cannot add an executable or a web scene.
    internal static class WebScene
    {
        internal static readonly string[] Names={"Solar drift","Polar veil","Violet hour"};
        internal static readonly string[] Accents={"#FF734D","#65EBD8","#CE98FF"};
        internal static string Root {get{return Path.Combine(Store.Root,"WebScenes");}}
        internal static bool IsWeb(string path)
        {
            return path!=null && path.EndsWith(".vgweb",StringComparison.OrdinalIgnoreCase);
        }
        internal static bool ValidFile(string path)
        {
            if(!IsWeb(path) || path.Length>=256)return false;
            try{
                return Store.ValidId(Path.GetFileNameWithoutExtension(path)) &&
                    String.Equals(Path.Combine(Root,Path.GetFileName(path)),path,StringComparison.OrdinalIgnoreCase);
            }catch(ArgumentException){return false;}
        }
        internal static Uri Address(string text)
        {
            Uri uri;
            if(String.IsNullOrEmpty(text) || text.Length>2048 || text.IndexOf('\\')>=0 ||
                text.Any(c=>c<33 || c>126) || !Uri.TryCreate(text,UriKind.Absolute,out uri) ||
                uri.Scheme!=Uri.UriSchemeHttps || uri.Port!=443 || uri.UserInfo!="" || uri.IsLoopback ||
                uri.HostNameType!=UriHostNameType.Dns || !uri.IsWellFormedOriginalString())return null;
            // Reuse the desktop's host allowlist, excluding loopback and internal suffixes.
            string host=uri.IdnHost;
            if(DirectWallpaper.Parse("https://"+host+"/cover.png")==null)return null;
            return uri;
        }
        internal static bool SameSite(Uri site,string target)
        {
            var next=Address(target);
            return site!=null && next!=null && String.Equals(site.IdnHost,next.IdnHost,StringComparison.OrdinalIgnoreCase);
        }
        internal static string Read(string path)
        {
            if(!ValidFile(path) || !File.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 ||
                (File.GetAttributes(Root)&FileAttributes.ReparsePoint)!=0 || new FileInfo(path).Length>4096)
                throw new InvalidDataException("Open Web and add the scene again.");
            string value=File.ReadAllText(path,Encoding.UTF8);
            if(Array.IndexOf(Names,value)<0 && Address(value)==null)throw new InvalidDataException("Invalid saved page.");
            return value;
        }
        internal static Scene Save(string source,byte[] preview)
        {
            var site=Address(source);int index=Array.IndexOf(Names,source);
            if(index<0 && site==null)throw new InvalidDataException("Choose artwork or a public HTTPS page.");
            if(preview==null || preview.Length<32 || preview.Length>16*1024*1024 ||
                preview[0]!=137 || preview[1]!=80 || preview[2]!=78 || preview[3]!=71)
                throw new InvalidDataException("Wait until the preview is visible.");
            if((Directory.CreateDirectory(Root).Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Web scene storage must be a local folder.");
            string id=Guid.NewGuid().ToString("N"),stem=Path.Combine(Root,id);
            if(!ValidFile(stem+".vgweb"))throw new IOException("Web scene path is too long.");
            using(var file=new FileStream(stem+".png",FileMode.CreateNew,FileAccess.Write,FileShare.None))
                file.Write(preview,0,preview.Length);
            try{
                using(var file=new FileStream(stem+".vgweb",FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(file,new UTF8Encoding(false)))writer.Write(source);
            }catch{File.Delete(stem+".png");throw;}
            return new Scene{Id=id,FileName=stem+".vgweb",Cover=stem+".png",Name=site==null?source:site.IdnHost,
                Accent=site==null?Accents[index]:"#8FB8FF",Tag=site==null?"Offline canvas    /    Web":"Private browser    /    HTTPS"};
        }
    }

    internal interface IWebSurface:IDisposable
    {
        string Status{get;}
        bool Ready{get;}
        Task Open(IntPtr window,Rect area,string choice);
        Task<byte[]> Capture();
        void Update(Rect area,bool active,bool reduced);
    }

    // The browser SDK is embedded in both binaries. No app installation, system
    // directory writes or network download takes place here. Only web scenes
    // allocate a browser profile or start the Microsoft Edge WebView2 runtime.
    internal static class WebRuntime
    {
        const string Core="Microsoft.Web.WebView2.Core";
        const string Loader="WebView2Loader.dll";
        const string ManagedHash="E6C517412C245C0F0D65FC494D4F7BF883EBA3CFD7023C3F66CC1FE774EC0A22";
        const string NativeHash="2F965E10AED3B356A408978A0E6D74EB86E3E722DD008FA9AD39F68884479E85";
        static Assembly interop;
        static string Sdk { get{return Path.Combine(Store.Root,"WebSdk","1.0.3537.50");} }
        static string Hash(byte[] data)
        {
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");
        }
        static byte[] Resource(string name,string expected)
        {
            using(var source=typeof(WebRuntime).Assembly.GetManifestResourceStream("web."+name))
            using(var bytes=new MemoryStream()){
                if(source==null)throw new InvalidDataException("Web components are missing from this build.");
                source.CopyTo(bytes);
                byte[] result=bytes.ToArray();
                if(expected!=null && Hash(result)!=expected)throw new InvalidDataException("The browser component is damaged.");
                return result;
            }
        }
        internal static string License {get{return Encoding.UTF8.GetString(Resource("LICENSE.txt",null));}}
        internal static void VerifyResources()
        {
            Resource(Core+".dll",ManagedHash);Resource(Loader,NativeHash);
            if(!License.Contains("Microsoft Corporation"))throw new InvalidDataException("Missing WebView2 SDK terms.");
        }
        internal static IWebSurface Create()
        {
            if(interop==null){
                var loaded=Assembly.Load(Resource(Core+".dll",ManagedHash));
                AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){
                    return e.Name==loaded.FullName?loaded:null;
                };
                interop=loaded;
            }
            foreach(string d in new[]{Path.GetDirectoryName(Sdk),Sdk})
                if((Directory.CreateDirectory(d).Attributes&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("Invalid WebView2 cache directory.");
            string dll=Path.Combine(Sdk,Loader);
            if(!File.Exists(dll)){
                var bytes=Resource(Loader,NativeHash);
                using(var file=new FileStream(dll,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    file.Write(bytes,0,bytes.Length);
            }
            if((File.GetAttributes(dll)&FileAttributes.ReparsePoint)!=0 || new FileInfo(dll).Length!=159848 ||
               Hash(File.ReadAllBytes(dll))!=NativeHash)throw new IOException("Invalid WebView2 cache. Remove the VantaGlass WebSdk cache and try again.");
            return Start(Sdk);
        }
        // Keep references to the managed SDK behind the resolver.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static IWebSurface Start(string folder){return new WebViewSurface(folder);}
    }
}

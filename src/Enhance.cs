using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Duru;

static class Enhance
{
    public const string Url = "https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.5.0/realesrgan-ncnn-vulkan-20220424-windows.zip";
    public const string Photo = "realesrgan-x4plus", Art = "realesrgan-x4plus-anime";
    const string Exe = "realesrgan-ncnn-vulkan.exe";
    static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Duru","engine");
    static string? Locate(string folder, string model)
    {
        if (!Directory.Exists(folder)) return null;
        return Directory.GetFiles(folder, Exe, SearchOption.AllDirectories).Select(Path.GetDirectoryName)
            .FirstOrDefault(d => new[]{".param",".bin"}.All(ext=>File.Exists(Path.Combine(d!,"models",model+ext))));
    }
    public static string? Engine(string model) => Locate(Path.Combine(AppContext.BaseDirectory,"engine"),model) ?? Locate(Root,model);
    public static async Task Install(CancellationToken token)
    {
        Directory.CreateDirectory(Root);
        var dir = Path.Combine(Root,Guid.NewGuid().ToString("N"));
        var zip = dir + ".zip";
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            using (var stream = File.Create(zip))
                {
                    using var response = await http.GetAsync(Url,token);
                    response.EnsureSuccessStatusCode();
                    await response.Content.CopyToAsync(stream,token);
                }
            ZipFile.ExtractToDirectory(zip,dir);
            if(Locate(dir,Photo)==null || Locate(dir,Art)==null) throw new IOException("Paket içinde model dosyaları bulunamadı.");
        }
        catch { if(Directory.Exists(dir)) Directory.Delete(dir,true); throw; }
        finally { File.Delete(zip); }
    }

    public static BitmapSource Read(string path)
    {
        using var f = File.OpenRead(path);
        var frame = BitmapDecoder.Create(f, BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnDemand).Frames[0];
        if ((long)frame.PixelWidth*frame.PixelHeight>64000000) throw new IOException("Görüntü 64 megapiksel sınırını aşıyor.");
        int orientation=1;
        try { if(frame.Metadata is BitmapMetadata m) orientation = Convert.ToInt32(m.GetQuery("/app1/ifd/{ushort=274}") ?? m.GetQuery("/ifd/{ushort=274}") ?? 1); } catch(NotSupportedException) {}
        BitmapSource src = new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
        if(orientation is >=2 and <=8)
        {
            var t = new TransformGroup();
            if(orientation is 2 or 4 or 5 or 7) t.Children.Add(new ScaleTransform(-1,1));
            t.Children.Add(new RotateTransform(orientation switch {3 or 4=>180,6 or 7=>90,5 or 8=>270,_=>0}));
            src=new TransformedBitmap(src,t);
        }
        return Make(Bytes(src),src.PixelWidth,src.PixelHeight);
    }
    public static byte[] Bytes(BitmapSource src)
    {
        var data=new byte[src.PixelWidth*src.PixelHeight*4];
        src.CopyPixels(data,src.PixelWidth*4,0);
        return data;
    }
    public static BitmapSource Make(byte[] pixels,int w,int h)
    {
        var src=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        src.Freeze();
        return src;
    }
    public static BitmapSource Resize(BitmapSource src,double factor)
    {
        if(factor==1) return src;
        BitmapSource scaled=new TransformedBitmap(src,new ScaleTransform(factor,factor));
        if(scaled.Format!=PixelFormats.Bgra32) scaled=new FormatConvertedBitmap(scaled,PixelFormats.Bgra32,null,0);
        return Make(Bytes(scaled),scaled.PixelWidth,scaled.PixelHeight);
    }
    public static void Write(BitmapSource src,string path)
    {
        BitmapEncoder enc = Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg"
            ? new JpegBitmapEncoder{QualityLevel=96} : new PngBitmapEncoder();
        if(enc is JpegBitmapEncoder)
        {
            var data=Bytes(src);
            for(int i=0;i<data.Length;i+=4)
            {
                for(int j=0;j<3;j++) data[i+j]=(byte)(255-(255-data[i+j])*data[i+3]/255);
                data[i+3]=255;
            }
            src=Make(data,src.PixelWidth,src.PixelHeight);
        }
        enc.Frames.Add(BitmapFrame.Create(src));
        using var file=File.Create(path);
        enc.Save(file);
    }
    public static BitmapSource Blend(BitmapSource src,BitmapSource result,int scale,double strength)
    {
        var a=Bytes(Resize(src,scale));
        var b=Bytes(result);
        for(int i=0;i<a.Length;i+=4)
            for(int j=i;j<i+3;j++) a[j]=(byte)Math.Round(a[j]+(b[j]-a[j])*strength);
        return Make(a,result.PixelWidth,result.PixelHeight);
    }
    public static async Task<BitmapSource> ProcessImage(BitmapSource src,int scale,string model,CancellationToken token)
    {
        if(model=="local")
        {
            var enlarged=Adaptive.DoubleSize(src,token);
            return scale==4 ? Adaptive.DoubleSize(enlarged,token) : Resize(enlarged,scale/2.0);
        }
        var dir=Engine(model) ?? throw new IOException("Önce AI modellerini indirin.");
        var work=Directory.CreateTempSubdirectory("Duru-").FullName;
        try
        {
            var input=Path.Combine(work,"in.png");
            var output=Path.Combine(work,"out.png");
            Write(src,input);
            var info=new ProcessStartInfo(Path.Combine(dir,Exe)){WorkingDirectory=dir,CreateNoWindow=true,UseShellExecute=false,RedirectStandardError=true};
            foreach(var arg in new[]{"-i",input,"-o",output,"-n",model,"-s","4","-t","256","-m","models"}) info.ArgumentList.Add(arg);
            token.ThrowIfCancellationRequested();
            using var p=Process.Start(info)!;
            var logs=p.StandardError.ReadToEndAsync();
            using var reg=token.Register(()=>{try{p.Kill(true);}catch(InvalidOperationException){}});
            await p.WaitForExitAsync();
            await logs;
            token.ThrowIfCancellationRequested();
            if(p.ExitCode!=0 || !File.Exists(output)) throw new IOException("AI motoru çalışamadı. Vulkan sürücüsünü kontrol edin veya çevrimdışı modu seçin.");
            var result=Read(output);
            if(result.PixelWidth!=src.PixelWidth*4 || result.PixelHeight!=src.PixelHeight*4) throw new IOException("Beklenmeyen model çıktısı.");
            return Resize(result,scale/4.0);
        }
        finally { Directory.Delete(work,true); }
    }
}

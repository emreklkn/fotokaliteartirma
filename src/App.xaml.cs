using System.Windows;
using System.IO;
namespace Duru;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if(!e.Args.Contains("--test")){base.OnStartup(e);return;}
        ShutdownMode=ShutdownMode.OnExplicitShutdown;
        var folder=Directory.CreateTempSubdirectory("duru-test-").FullName;
        try
        {
            var data=new byte[101*87*4];
            for(int i=0;i<data.Length;i++)data[i]=i%4==3?(byte)255:(byte)(i%193);
            var src=Enhance.Make(data,101,87);
            var input=Path.Combine(folder,"test.png");
            Enhance.Write(src,input);
            var window=new Studio();
            window.Measure(new Size(1120,730));window.Arrange(new Rect(0,0,1120,730));
            var render=new System.Windows.Media.Imaging.RenderTargetBitmap(1120,730,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            var panel=(System.Windows.Controls.DockPanel)window.Content;
            window.Content=null;
            var backdrop=new System.Windows.Controls.Border{Background=window.Background,Child=panel, DataContext=window};
            backdrop.Resources=window.Resources;
            System.Windows.Documents.TextElement.SetForeground(backdrop,window.Foreground);
            System.Windows.Documents.TextElement.SetFontSize(backdrop,14);
            backdrop.Measure(new Size(1120,730));backdrop.Arrange(new Rect(0,0,1120,730));backdrop.UpdateLayout();
            render.Render(backdrop);
            Enhance.Write(render,"test-screen.png");
            window.LoadImage(input);
            window.Local.IsChecked=true;
            window.Measure(new Size(1120,730));window.Arrange(new Rect(0,0,1120,730));
            if(!window.Run.IsEnabled)throw new Exception(window.Status.Text);
            foreach(int scale in new[]{1,2,4})
            {
                var result=Enhance.ProcessImage(src,scale,"local",default).GetAwaiter().GetResult();
                if(Enhance.Bytes(result).SequenceEqual(Enhance.Bytes(Enhance.Resize(src,scale)))) throw new Exception("No change");
                foreach(string ext in new[]{".jpg",".png"})
                {
                    var output=Path.Combine(folder,"export"+ext);
                    Enhance.Write(Enhance.Blend(src,result,scale,.85),output);
                    var check=Enhance.Read(output);
                    if(check.PixelWidth!=101*scale || check.PixelHeight!=87*scale)throw new Exception("Size");
                }
            }
            File.WriteAllText("test.log","PASS: WPF layout, local model, 1x 2x 4x, JPG PNG");
            Shutdown(0);
        }
        catch(Exception ex){File.WriteAllText("test.log",ex.ToString());Shutdown(1);}
        finally{Directory.Delete(folder,true);}
    }
}

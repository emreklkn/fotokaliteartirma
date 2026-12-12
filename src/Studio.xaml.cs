using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Duru;
public partial class Studio : Window
{
    BitmapSource? source,result;
    string path="";
    CancellationTokenSource? cancel;
    int Scale=>One.IsChecked==true?1:Two.IsChecked==true?2:4;
    string Model=>Local.IsChecked==true?"local":Art.IsChecked==true?Enhance.Art:Enhance.Photo;
    public Studio(){InitializeComponent(); UpdateUi();}
    void UpdateUi()
    {
        bool busy=cancel!=null, local=Model=="local", ready=local || Enhance.Engine(Model)!=null;
        Install.Visibility=ready?Visibility.Collapsed:Visibility.Visible;
        Hint.Text=local?"Fotoğraftaki küçük örneklerden öğrenir. İşlemciyi kullanır.":ready?"Model hazır  •  Vulkan GPU":"İlk kurulumda GitHub’dan resmi Windows paketi indirilir.";
        Settings.IsEnabled=Pick.IsEnabled=Empty.IsEnabled=!busy;
        Save.IsEnabled=!busy && result!=null;
        Progress.IsIndeterminate=busy;
        Progress.Visibility=busy?Visibility.Visible:Visibility.Hidden;
        Run.Content=busy?"İptal et":"Kaliteyi artır";
        Compare.Visibility=Line.Visibility=result!=null?Visibility.Visible:Visibility.Hidden;
        Amount.Text=$"%{Strength.Value:0}";
        SizeInfo.Text="";
        bool fits=false;
        if(source!=null)
        {
            int w=source.PixelWidth,h=source.PixelHeight;
            int internalScale=local?Math.Max(2,Scale):4;
            fits=(long)w*h*internalScale*internalScale<=64000000;
            SizeInfo.Text=fits?$"{w*Scale} × {h*Scale} piksel":local?"İşlem 64 MP sınırını aşıyor. Daha küçük bir girdi deneyin.":"AI için en fazla 4 MP girdi seçin veya çevrimdışı modu deneyin.";
        }
        Run.IsEnabled=busy || (fits && ready);
        Cut(this,new RoutedEventArgs());
    }
    void Changed(object sender,RoutedEventArgs e)
    {
        if(!IsInitialized)return;
        result=null; After.Source=null;
        Status.Text="Fotoğraflarınız bu bilgisayarda işlenir.";
        UpdateUi();
    }
    void Cut(object sender,RoutedEventArgs e)
    {
        if(After==null || Split==null || Line==null)return;
        double w=CanvasArea.ActualWidth,x=w*Split.Value;
        Overlay.Clip=new RectangleGeometry(new Rect(x,0,Math.Max(0,w-x),CanvasArea.ActualHeight));
        Line.Margin=new Thickness(x,0,0,0);
    }
    void Mix(object sender,RoutedEventArgs e)
    {
        if(After==null || Strength==null)return;
        Amount.Text=$"%{Strength.Value:0}";
        After.Opacity=Strength.Value/100;
    }
    void Open(object sender,RoutedEventArgs e)
    {
        var dlg=new OpenFileDialog{Filter="Fotoğraf|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff"};
        if(dlg.ShowDialog()==true) LoadImage(dlg.FileName);
    }
    void OnFile(object sender,DragEventArgs e)
    {
        if(cancel==null && e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length>0) LoadImage(files[0]);
    }
    internal void LoadImage(string file)
    {
        try
        {
            source=Enhance.Read(file);
            path=file; Before.Source=source;
            Empty.Visibility=Visibility.Collapsed;
            NameInfo.Text=$"{Path.GetFileName(path)}    •    {source.PixelWidth} × {source.PixelHeight}";
            Changed(this,new RoutedEventArgs());
        }
        catch(Exception ex){Status.Text="Görüntü açılamadı. "+ex.Message;}
    }
    async Task Work(string label,Func<CancellationToken,Task> action)
    {
        if(cancel!=null){cancel.Cancel();return;}
        cancel=new();
        UpdateUi();Status.Text=label;
        try{await action(cancel.Token);}
        catch(OperationCanceledException){Status.Text="İptal edildi.";}
        catch(Exception ex){Status.Text=ex.Message;}
        finally{cancel.Dispose();cancel=null;UpdateUi();}
    }
    async void Download(object sender,RoutedEventArgs e)=>await Work("AI paketi indiriliyor…",async token=>{
        await Task.Run(()=>Enhance.Install(token),token);
        Status.Text="Modeller kuruldu. Artık çevrimdışı kullanabilirsiniz.";
    });
    async void Start(object sender,RoutedEventArgs e)=>await Work("Fotoğraf işleniyor…",async token=>{
        int scale=Scale; string model=Model;
        var output=await Task.Run(()=>Enhance.ProcessImage(source!,scale,model,token),token);
        token.ThrowIfCancellationRequested();
        After.Source=result=output;
        Status.Text="Hazır. Karşılaştırmak için alttaki sürgüyü hareket ettirin.";
    });
    void Export(object sender,RoutedEventArgs e)
    {
        var dlg=new SaveFileDialog{Filter="PNG|*.png|JPEG|*.jpg",FileName=Path.GetFileNameWithoutExtension(path)+$"-duru-{Scale}x"};
        if(dlg.ShowDialog()!=true)return;
        if(string.Equals(path,dlg.FileName,StringComparison.OrdinalIgnoreCase)){Status.Text="Orijinali korumak için farklı bir ad seçin.";return;}
        try
        {
            Enhance.Write(Enhance.Blend(source!,result!,Scale,Strength.Value/100),dlg.FileName);
            Status.Text="Kaydedildi • "+dlg.FileName;
        }
        catch(Exception ex){Status.Text=ex.Message;}
    }
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if(cancel!=null){cancel.Cancel();e.Cancel=true;Status.Text="İşlem durduruluyor. Ardından pencereyi kapatabilirsiniz.";}
        base.OnClosing(e);
    }
}

using System.Windows.Media.Imaging;
namespace Duru;

// Learn four subpixel luminance residuals from the image's own 2:1 pyramid.
static class Adaptive
{
    static double[] Luma(BitmapSource src)
    {
        var p=Enhance.Bytes(src);
        var y=new double[p.Length/4];
        for(int i=0;i<y.Length;i++) y[i]=.114*p[i*4]+.587*p[i*4+1]+.299*p[i*4+2];
        return y;
    }
    static void Patch(double[] y,int i,int w,Span<double> v)
    {
        int k=0;
        for(int r=-1;r<=1;r++)
            for(int c=-1;c<=1;c++)
                if(r!=0 || c!=0) v[k++]=y[i+r*w+c]-y[i];
    }
    public static BitmapSource DoubleSize(BitmapSource src,CancellationToken token)
    {
        int w=src.PixelWidth,h=src.PixelHeight,d=w/2;
        var baseline=Enhance.Resize(src,2);
        if(w<12 || h<12) return baseline;
        var y=Luma(src);
        var low=new double[d*(h/2)];
        for(int r=0;r<h/2;r++)
            for(int c=0;c<d;c++)
            {
                int i=2*(r*w+c);
                low[r*d+c]=(y[i]+y[i+1]+y[i+w]+y[i+w+1])*.25;
            }
        var m=new double[8,12];
        Span<double> v=stackalloc double[8];
        int step=Math.Max(1,(int)Math.Sqrt(low.Length/80000.0)), count=0;
        for(int r=1;r<h/2-1;r+=step)
        {
            token.ThrowIfCancellationRequested();
            for(int c=1;c<d-1;c+=step)
            {
                int i=r*d+c;
                Patch(low,i,d,v);
                count++;
                for(int a=0;a<8;a++)
                {
                    for(int b=0;b<8;b++) m[a,b]+=v[a]*v[b];
                    for(int q=0;q<4;q++) m[a,8+q]+=v[a]*(y[(2*r+q/2)*w+2*c+q%2]-low[i]);
                }
            }
        }
        // Ridge regularization keeps flat areas and noisy samples stable.
        for(int a=0;a<8;a++) m[a,a]+=count*8;
        for(int a=0;a<8;a++)
        {
            double pivot=m[a,a];
            for(int j=a;j<12;j++) m[a,j]/=pivot;
            for(int b=0;b<8;b++) if(b!=a)
            {
                double f=m[b,a];
                for(int j=a;j<12;j++) m[b,j]-=f*m[a,j];
            }
        }
        var p=Enhance.Bytes(baseline);
        Parallel.For(1,h-1,new ParallelOptions{CancellationToken=token},r=>{
            Span<double> x=stackalloc double[8];
            for(int c=1;c<w-1;c++)
            {
                int i=r*w+c;
                Patch(y,i,w,x);
                for(int q=0;q<4;q++)
                {
                    int k=((2*r+q/2)*2*w+2*c+q%2)*4;
                    double pred=y[i];
                    for(int a=0;a<8;a++) pred+=x[a]*m[a,q+8];
                    double delta=Math.Clamp(pred-(.114*p[k]+.587*p[k+1]+.299*p[k+2]),-28,28)*.8;
                    for(int j=k;j<k+3;j++) p[j]=(byte)Math.Clamp(Math.Round(p[j]+delta),0,255);
                }
            }
        });
        return Enhance.Make(p,w*2,h*2);
    }
}

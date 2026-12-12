using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AutoDiag.Core;
namespace AutoDiag.Desktop;
public sealed class TelemetryChart:Control
{
    public static readonly StyledProperty<IReadOnlyList<TelemetryFrame>?> FramesProperty=AvaloniaProperty.Register<TelemetryChart,IReadOnlyList<TelemetryFrame>?>(nameof(Frames));
    public static readonly StyledProperty<string> MetricProperty=AvaloniaProperty.Register<TelemetryChart,string>(nameof(Metric),"coolant");
    public IReadOnlyList<TelemetryFrame>? Frames{get=>GetValue(FramesProperty);set=>SetValue(FramesProperty,value);}
    public string Metric{get=>GetValue(MetricProperty);set=>SetValue(MetricProperty,value);}
    static TelemetryChart()=>AffectsRender<TelemetryChart>(FramesProperty,MetricProperty);
    public override void Render(DrawingContext context)
    {
        base.Render(context);if(Bounds.Width<=24||Bounds.Height<=24)return;
        var plot=new Rect(12,12,Bounds.Width-24,Bounds.Height-24);
        var grid=new Pen(Brush.Parse("#536274"),1);var line=new Pen(Brush.Parse("#3289DC"),2.5);
        for(int i=0;i<=4;i++){var y=plot.Y+i*plot.Height/4;context.DrawLine(grid,new Point(plot.X,y),new Point(plot.Right,y));}
        var frames=Frames;if(frames is null||frames.Count==0)return;
        var samples=frames.Select(f=>(Time:f.CapturedAt,Value:f.Values.FirstOrDefault(v=>v.Id==Metric)?.Value)).ToArray();
        var valid=samples.Where(s=>s.Value.HasValue).Select(s=>s.Value!.Value).ToArray();if(valid.Length==0)return;
        double min=valid.Min(),max=valid.Max();if(max-min<0.00001){min-=0.5;max+=0.5;}
        double span=Math.Max(1,(samples[^1].Time-samples[0].Time).TotalSeconds);Point? prior=null;
        foreach(var s in samples){if(s.Value is not double v){prior=null;continue;}var p=new Point(plot.X+(s.Time-samples[0].Time).TotalSeconds/span*plot.Width,plot.Bottom-(v-min)/(max-min)*plot.Height);if(prior is Point last)context.DrawLine(line,last,p);else context.DrawEllipse(Brush.Parse("#3289DC"),null,p,3,3);prior=p;}
    }
}
